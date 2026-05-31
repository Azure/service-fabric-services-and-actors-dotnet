// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Xml;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Diagnostics;
using Microsoft.ServiceFabric.Diagnostics.Metrics;
using Microsoft.ServiceFabric.FabricTransport;
using Microsoft.ServiceFabric.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Diagnostic;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Runtime;

public abstract class FabricTransportMessageHandlerTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    readonly FabricTransportMessageHandler sut;

    // Constructor parameters
    readonly IServiceRemotingMessageHandler serviceRemotingMessageHandler = (IServiceRemotingMessageHandler)new Mock<IServiceRemotingMessageHandler>() { DefaultValue = DefaultValue.Mock }.As<IDisposable>().Object;
    readonly IServiceRemotingMessageSerializersManager serializersManager = new Mock<IServiceRemotingMessageSerializersManager>() { DefaultValue = DefaultValue.Mock }.Object;
    readonly ExceptionSerializer exceptionSerializer = new([new DefaultExceptionConvertor()], new FabricTransportRemotingListenerSettings { RemotingExceptionDepth = 2 });
    readonly Guid partitionId = Guid.NewGuid();
    readonly long replicaOrInstanceId = fuzzy.Int64();
    readonly IMeterProvider<TimeSpan> meterProvider = new Mock<IMeterProvider<TimeSpan>>() { DefaultValue = DefaultValue.Mock }.Object;

    readonly IDiagnosticEvents diagnosticEvents = Mock.Of<IDiagnosticEvents>();
    readonly IServiceRemotingMessageHeaderSerializer headerSerializer;
    readonly DateTime currentTime = fuzzy.DateTime();
    readonly IClock clock = Mock.Of<IClock>();

    FabricTransportMessageHandlerTest()
    {
        headerSerializer = serializersManager.GetHeaderSerializer();

        _ = Mock.Get(clock).Setup(c => c.UtcNow)
            .Returns(currentTime);

        sut = new FabricTransportMessageHandler(
            serviceRemotingMessageHandler,
            serializersManager,
            exceptionSerializer,
            partitionId,
            replicaOrInstanceId,
            meterProvider);
    }

    public sealed class Constructor : FabricTransportMessageHandlerTest
    {
        [Fact]
        public void AggregatesPerformanceCounterAndTelemetryDiagnosticEvents()
        {
            var aggregated = (AggregatedDiagnosticEvents)sut.Field<IDiagnosticEvents>().Value;
            var registered = aggregated.Field<IEnumerable<IDiagnosticEvents>>().Value;

            Assert.Contains(registered, e => e is PerformanceCounterDiagnosticEvents);
            Assert.Contains(registered, e => e is TelemetryDiagnosticEvents);
        }

        [Fact]
        public void InitializesClockToSystemClock()
        {
            var field = sut.Field<IClock>();

            Assert.NotNull(field.Value);
            _ = (SystemClock)field.Value;
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate remotingMessageHandler; null causes NullReferenceException in RequestResponseAsync.
        public void ThrowsArgumentNullExceptionWhenRemotingMessageHandlerIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportMessageHandler(
                null, serializersManager, exceptionSerializer, partitionId, replicaOrInstanceId, meterProvider));
            Assert.Equal("remotingMessageHandler", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate serializersManager; null causes NullReferenceException when GetHeaderSerializer is called.
        public void ThrowsArgumentNullExceptionWhenSerializersManagerIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportMessageHandler(
                serviceRemotingMessageHandler, null, exceptionSerializer, partitionId, replicaOrInstanceId, meterProvider));
            Assert.Equal("serializersManager", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate exceptionConvertorHandler; null causes NullReferenceException when an exception is serialized.
        public void ThrowsArgumentNullExceptionWhenExceptionConvertorHandlerIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportMessageHandler(
                serviceRemotingMessageHandler, serializersManager, null, partitionId, replicaOrInstanceId, meterProvider));
            Assert.Equal("exceptionConvertorHandler", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate meterProvider; null causes NullReferenceException in TelemetryDiagnosticEvents.
        public void ThrowsArgumentNullExceptionWhenMeterProviderIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportMessageHandler(
                serviceRemotingMessageHandler, serializersManager, exceptionSerializer, partitionId, replicaOrInstanceId, null));
            Assert.Equal("meterProvider", exception.ParamName);
        }
    }

    public sealed class Dispose : FabricTransportMessageHandlerTest
    {
        public Dispose() => sut.Field<IDiagnosticEvents>().Set(diagnosticEvents);

        [Fact]
        public void DisposesAllDisposables()
        {
            sut.Dispose();

            Mock.Get(diagnosticEvents).Verify(d => d.Dispose(), Times.Once);
            Mock.Get(serviceRemotingMessageHandler).As<IDisposable>().Verify(d => d.Dispose(), Times.Once);
        }

        [Fact]
        public void DoesNotThrowWhenRemotingMessageHandlerIsNotDisposable()
        {
            var nonDisposableHandler = Mock.Of<IServiceRemotingMessageHandler>();
            var sutWithNonDisposableHandler = new FabricTransportMessageHandler(
                nonDisposableHandler,
                serializersManager,
                exceptionSerializer,
                partitionId,
                replicaOrInstanceId,
                meterProvider);

            sutWithNonDisposableHandler.Dispose(); // does not throw
        }
    }

    public sealed class HandleOneWay : FabricTransportMessageHandlerTest
    {
        // Method parameters
        readonly FabricTransportRequestContext requestContext = new(null, null);
        readonly FabricTransportMessage requestTransportMessage = new(new FabricTransportRequestHeader(Mock.Of<Stream>()), new FabricTransportRequestBody(Mock.Of<Stream>()));

        [Fact]
        public void ThrowsNotImplementedException() =>
            _ = Assert.Throws<NotImplementedException>(() => sut.HandleOneWay(requestContext, requestTransportMessage));
    }

    public sealed class RequestResponseAsync : FabricTransportMessageHandlerTest
    {
        readonly Stream headerStream = Mock.Of<Stream>();
        readonly Stream bodyStream = Mock.Of<Stream>();
        readonly FabricTransportMessage fabricTransportMessage;
        readonly FabricTransportRequestContext requestContext = new(null, null);

        public RequestResponseAsync()
        {
            fabricTransportMessage = new FabricTransportMessage(new FabricTransportRequestHeader(headerStream), new FabricTransportRequestBody(bodyStream));

            // After creating SUT, we replace DiagnosticsSource with a mock
            sut.Field<IDiagnosticEvents>().Set(diagnosticEvents);
            sut.Field<IClock>().Set(clock);
        }

        [Fact]
        public async Task EmitsRequestResponseDiagnosticEvents()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(diagnosticEvents).Verify(d => d.OnRequestResponseBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnRequestResponseEnd(currentTime), Times.Once);
        }

        [Fact]
        public async Task EmitsCreateTransportMessageDiagnosticEvents()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(diagnosticEvents).Verify(d => d.OnCreateTransportMessageBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnCreateTransportMessageEnd(currentTime), Times.Once);
        }

        [Fact]
        public async Task EmitsRemotingRequestDiagnosticEvents()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(diagnosticEvents).Verify(d => d.OnRemotingRequestBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnRemotingRequestEnd(currentTime), Times.Once);
        }

        [Fact]
        public async Task DeserializesRequestHeaderUsingHeaderSerializer()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(headerSerializer).Verify(_ => _.DeserializeRequestHeaders(It.IsAny<IMessageHeader>()), Times.Once);
        }

        [Fact]
        public async Task DeserializesRequestBodyUsingRequestBodySerializerForInterfaceId()
        {
            int interfaceId = fuzzy.Int32();
            var requestHeader = Mock.Of<IServiceRemotingRequestMessageHeader>(h => h.InterfaceId == interfaceId);
            _ = Mock.Get(headerSerializer)
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Returns(requestHeader);

            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(serializersManager).Verify(_ => _.GetRequestBodySerializer(interfaceId), Times.Once);
            Mock.Get(serializersManager.GetRequestBodySerializer(interfaceId))
                .Verify(_ => _.Deserialize(It.IsAny<IIncomingMessageBody>()), Times.Once);
        }

        [Fact]
        public async Task LeavesRequestBodyNullWhenInputBodyIsNull()
        {
            var inputMessage = new FabricTransportMessage(new FabricTransportRequestHeader(Mock.Of<Stream>()), null);

            _ = await sut.RequestResponseAsync(requestContext, inputMessage);

            Mock.Get(serviceRemotingMessageHandler).Verify(
                _ => _.HandleRequestResponseAsync(
                    It.IsAny<IServiceRemotingRequestContext>(),
                    It.Is<IServiceRemotingRequestMessage>(m => m.GetBody() == null)),
                Times.Once);
        }

        [Fact]
        public async Task ForwardsDeserializedRequestMessageToRemotingMessageHandler()
        {
            var requestHeader = Mock.Of<IServiceRemotingRequestMessageHeader>();
            var requestBody = Mock.Of<IServiceRemotingRequestMessageBody>();
            _ = Mock.Get(headerSerializer)
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Returns(requestHeader);
            _ = Mock.Get(serializersManager.GetRequestBodySerializer(0))
                .Setup(_ => _.Deserialize(It.Is<IIncomingMessageBody>(b => b.GetReceivedBuffer() == bodyStream)))
                .Returns(requestBody);

            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(serviceRemotingMessageHandler).Verify(
                _ => _.HandleRequestResponseAsync(
                    It.Is<IServiceRemotingRequestContext>(c => c is FabricTransportServiceRemotingRequestContext),
                    It.Is<IServiceRemotingRequestMessage>(m => m.GetHeader() == requestHeader && m.GetBody() == requestBody)),
                Times.Once);
        }

        [Fact]
        public async Task SerializesResponseHeaderUsingHeaderSerializer()
        {
            var responseHeader = Mock.Of<IServiceRemotingResponseMessageHeader>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r => r.GetHeader() == responseHeader);
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ReturnsAsync(responseMessage);

            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(headerSerializer).Verify(_ => _.SerializeResponseHeader(responseHeader), Times.Once);
        }

        [Fact]
        public async Task SerializesResponseBodyUsingResponseBodySerializerForInterfaceId()
        {
            int interfaceId = fuzzy.Int32();
            var requestHeader = Mock.Of<IServiceRemotingRequestMessageHeader>(h => h.InterfaceId == interfaceId);
            _ = Mock.Get(headerSerializer)
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Returns(requestHeader);
            var responseBody = Mock.Of<IServiceRemotingResponseMessageBody>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r => r.GetBody() == responseBody);
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ReturnsAsync(responseMessage);

            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(serializersManager.GetResponseBodySerializer(interfaceId))
                .Verify(_ => _.Serialize(responseBody), Times.Once);
        }

        [Fact]
        public async Task ReturnsEmptyMessageWhenResponseIsNull()
        {
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ReturnsAsync((IServiceRemotingResponseMessage)null);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.Null(result.GetHeader());
            Assert.Null(result.GetBody());
        }

        [Fact]
        public async Task ReturnsMessageWithEmptyBodyWhenResponseBodySerializerReturnsNull()
        {
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r => r.GetBody() == Mock.Of<IServiceRemotingResponseMessageBody>());
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ReturnsAsync(responseMessage);
            _ = Mock.Get(serializersManager.GetResponseBodySerializer(0))
                .Setup(_ => _.Serialize(It.IsAny<IServiceRemotingResponseMessageBody>()))
                .Returns((IOutgoingMessageBody)null);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.NotNull(result.GetBody());
            Assert.Empty(result.GetBody().GetBodyBuffers());
        }

        [Fact]
        public async Task ReturnsMessageWithDefaultHeaderBufferWhenResponseHeaderSerializerReturnsNull()
        {
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>();
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ReturnsAsync(responseMessage);
            _ = Mock.Get(headerSerializer)
                .Setup(_ => _.SerializeResponseHeader(It.IsAny<IServiceRemotingResponseMessageHeader>()))
                .Returns((IMessageHeader)null);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.NotNull(result.GetHeader());
            ArraySegment<byte> buffer = result.GetHeader().GetSendBuffer();
            Assert.Null(buffer.Array);
            Assert.Equal(0, buffer.Offset);
            Assert.Equal(0, buffer.Count);
        }

        [Fact]
        public async Task ReturnsMessageWithHasRemoteExceptionHeaderWhenRemotingMessageHandlerThrows()
        {
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ThrowsAsync(new InvalidOperationException(fuzzy.String()));
            ServiceRemotingResponseMessageHeader actualHeader = null;
            _ = Mock.Get(headerSerializer)
                .Setup(_ => _.SerializeResponseHeader(It.IsAny<IServiceRemotingResponseMessageHeader>()))
                .Callback<IServiceRemotingResponseMessageHeader>(h => actualHeader = (ServiceRemotingResponseMessageHeader)h)
                .Returns(Mock.Of<IMessageHeader>());

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.NotNull(result);
            Assert.NotNull(actualHeader);
            Assert.True(actualHeader.TryGetHeaderValue("HasRemoteException", out _));
        }

        [Fact]
        public async Task ReturnsMessageWithSerializedExceptionBodyWhenRemotingMessageHandlerThrows()
        {
            var thrown = new InvalidOperationException(fuzzy.String());
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ThrowsAsync(thrown);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            ArraySegment<byte> buffer = result.GetBody().GetBodyBuffers().Single();
            using var reader = XmlDictionaryReader.CreateBinaryReader(buffer.Array, buffer.Offset, buffer.Count, XmlDictionaryReaderQuotas.Max);
            var deserialized = (RemoteException2)new DataContractSerializer(typeof(RemoteException2)).ReadObject(reader);
            Assert.Equal(thrown.GetType().FullName, deserialized.Type);
            Assert.Equal(thrown.Message, deserialized.Message);
        }

        [Fact]
        public async Task DisposesInputMessageOnSuccess()
        {
            bool headerDisposed = false;
            bool bodyDisposed = false;
            var inputMessage = new FabricTransportMessage(
                new FabricTransportRequestHeader(default, () => headerDisposed = true),
                new FabricTransportRequestBody([], () => bodyDisposed = true));

            _ = await sut.RequestResponseAsync(requestContext, inputMessage);

            Assert.True(headerDisposed);
            Assert.True(bodyDisposed);
        }

        [Fact]
        public async Task DisposesInputMessageWhenRemotingMessageHandlerThrows()
        {
            bool headerDisposed = false;
            bool bodyDisposed = false;
            var inputMessage = new FabricTransportMessage(
                new FabricTransportRequestHeader(default, () => headerDisposed = true),
                new FabricTransportRequestBody([], () => bodyDisposed = true));
            _ = Mock.Get(serviceRemotingMessageHandler)
                .Setup(_ => _.HandleRequestResponseAsync(It.IsAny<IServiceRemotingRequestContext>(), It.IsAny<IServiceRemotingRequestMessage>()))
                .ThrowsAsync(new InvalidOperationException(fuzzy.String()));

            _ = await sut.RequestResponseAsync(requestContext, inputMessage);

            Assert.True(headerDisposed);
            Assert.True(bodyDisposed);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. fabricTransportMessage not validated; null dereference throws NullReferenceException.
        public async Task ThrowsArgumentNullExceptionWhenFabricTransportMessageIsNull()
        {
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => sut.RequestResponseAsync(requestContext, null));
            Assert.Equal("fabricTransportMessage", exception.ParamName);
        }
    }
}
