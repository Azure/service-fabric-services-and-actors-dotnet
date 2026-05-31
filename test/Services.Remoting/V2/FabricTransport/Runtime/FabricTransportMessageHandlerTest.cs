// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Xml;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Diagnostics;
using Microsoft.ServiceFabric.Diagnostics.Metrics;
using Microsoft.ServiceFabric.FabricTransport;
using Microsoft.ServiceFabric.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Diagnostic;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Runtime;

public abstract class FabricTransportMessageHandlerTest
{
    readonly FabricTransportMessageHandler sut;

    // Constructor parameters
    readonly Mock<IServiceRemotingMessageHandler> serviceRemotingMessageHandler = new() { DefaultValue = DefaultValue.Mock };
    readonly IServiceRemotingMessageSerializersManager serializersManager = new Mock<IServiceRemotingMessageSerializersManager>() { DefaultValue = DefaultValue.Mock }.Object;
    readonly ExceptionSerializer exceptionSerializer = new([new DefaultExceptionConvertor()], new FabricTransportRemotingListenerSettings { RemotingExceptionDepth = 2 });
    readonly Guid partitionId = Guid.NewGuid();
    readonly long replicaOrInstanceId = fuzzy.Int64();
    readonly IMeterProvider<TimeSpan> meterProvider = new Mock<IMeterProvider<TimeSpan>>() { DefaultValue = DefaultValue.Mock }.Object;

    readonly Mock<IDiagnosticEvents> diagnosticEvents = new();
    readonly Mock<IServiceRemotingMessageHeaderSerializer> headerSerializer;
    readonly DateTime requestResponseStartTime = fuzzy.DateTime();
    readonly DateTime remotingRequestStartTime = fuzzy.DateTime();
    readonly DateTime createTransportMessageStartTime = fuzzy.DateTime();
    readonly IClock clock = Mock.Of<IClock>();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportMessageHandlerTest()
    {
        headerSerializer = Mock.Get(serializersManager.GetHeaderSerializer());

        _ = serviceRemotingMessageHandler.As<IDisposable>();

        // Distinct values per read so tests verify the captured begin time, not a re-read clock.
        // Order matches clock.UtcNow reads in RequestResponseAsync: outer scope, CreateRemotingRequestMessage, CreateFabricTransportMessage.
        _ = Mock.Get(clock).SetupSequence(_ => _.UtcNow)
            .Returns(requestResponseStartTime)
            .Returns(remotingRequestStartTime)
            .Returns(createTransportMessageStartTime);

        sut = new FabricTransportMessageHandler(
            serviceRemotingMessageHandler.Object,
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
                serviceRemotingMessageHandler.Object, null, exceptionSerializer, partitionId, replicaOrInstanceId, meterProvider));
            Assert.Equal("serializersManager", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate exceptionConvertorHandler; null causes NullReferenceException when an exception is serialized.
        public void ThrowsArgumentNullExceptionWhenExceptionConvertorHandlerIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportMessageHandler(
                serviceRemotingMessageHandler.Object, serializersManager, null, partitionId, replicaOrInstanceId, meterProvider));
            Assert.Equal("exceptionConvertorHandler", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate meterProvider; null causes NullReferenceException in TelemetryDiagnosticEvents.
        public void ThrowsArgumentNullExceptionWhenMeterProviderIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportMessageHandler(
                serviceRemotingMessageHandler.Object, serializersManager, exceptionSerializer, partitionId, replicaOrInstanceId, null));
            Assert.Equal("meterProvider", exception.ParamName);
        }
    }

    public sealed class Dispose : FabricTransportMessageHandlerTest
    {
        public Dispose() => sut.Field<IDiagnosticEvents>().Set(diagnosticEvents.Object);

        [Fact]
        public void DisposesAllDisposables()
        {
            sut.Dispose();

            diagnosticEvents.Verify(_ => _.Dispose(), Times.Once);
            serviceRemotingMessageHandler.As<IDisposable>().Verify(_ => _.Dispose(), Times.Once);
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
        readonly FabricTransportMessage requesTransportMessage = new(new FabricTransportRequestHeader(Mock.Of<Stream>()), new FabricTransportRequestBody(Mock.Of<Stream>())); // matches typo in IFabricTransportMessageHandler.HandleOneWay

        [Fact]
        public void ThrowsNotImplementedException() =>
            _ = Assert.Throws<NotImplementedException>(() => sut.HandleOneWay(requestContext, requesTransportMessage));
    }

    public sealed class RequestResponseAsync : FabricTransportMessageHandlerTest
    {
        // Method parameters
        readonly FabricTransportRequestContext requestContext = new(null, null);
        readonly FabricTransportMessage fabricTransportMessage;

        readonly Stream headerStream = Mock.Of<Stream>();
        readonly Stream bodyStream = Mock.Of<Stream>();
        readonly IServiceRemotingRequestMessageHeader requestHeader = Mock.Of<IServiceRemotingRequestMessageHeader>();
        readonly IServiceRemotingRequestMessageBody requestBody = Mock.Of<IServiceRemotingRequestMessageBody>();

        public RequestResponseAsync()
        {
            fabricTransportMessage = new FabricTransportMessage(new FabricTransportRequestHeader(headerStream), new FabricTransportRequestBody(bodyStream));

            // After creating SUT, we replace DiagnosticsSource with a mock
            sut.Field<IDiagnosticEvents>().Set(diagnosticEvents.Object);
            sut.Field<IClock>().Set(clock);

            _ = headerSerializer
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Returns(requestHeader);
            _ = Mock.Get(serializersManager.GetRequestBodySerializer(0))
                .Setup(_ => _.Deserialize(It.Is<IIncomingMessageBody>(b => b.GetReceivedBuffer() == bodyStream)))
                .Returns(requestBody);
        }

        Expression<Func<IServiceRemotingRequestContext, bool>> ExpectedRequestContext =>
            c => c is FabricTransportServiceRemotingRequestContext
                && c.Field<FabricTransportRequestContext>().Value == requestContext
                && c.Field<IServiceRemotingMessageSerializersManager>().Value == serializersManager;

        Expression<Func<IServiceRemotingRequestMessage, bool>> ExpectedRequestMessage =>
            m => m.GetHeader() == requestHeader && m.GetBody() == requestBody;

        [Fact]
        public async Task EmitsRequestResponseDiagnosticEvents()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            diagnosticEvents.Verify(_ => _.OnRequestResponseBegin(), Times.Once);
            diagnosticEvents.Verify(_ => _.OnRequestResponseEnd(requestResponseStartTime), Times.Once);
            diagnosticEvents.Verify(_ => _.OnRequestResponseEnd(It.IsAny<DateTime>()), Times.Once);
        }

        [Fact]
        public async Task EmitsCreateTransportMessageDiagnosticEvents()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            diagnosticEvents.Verify(_ => _.OnCreateTransportMessageBegin(), Times.Once);
            diagnosticEvents.Verify(_ => _.OnCreateTransportMessageEnd(createTransportMessageStartTime), Times.Once);
            diagnosticEvents.Verify(_ => _.OnCreateTransportMessageEnd(It.IsAny<DateTime>()), Times.Once);
        }

        [Fact]
        public async Task EmitsRemotingRequestDiagnosticEvents()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            diagnosticEvents.Verify(_ => _.OnRemotingRequestBegin(), Times.Once);
            diagnosticEvents.Verify(_ => _.OnRemotingRequestEnd(remotingRequestStartTime), Times.Once);
            diagnosticEvents.Verify(_ => _.OnRemotingRequestEnd(It.IsAny<DateTime>()), Times.Once);
        }

        [Fact]
        public async Task DeserializesRequestHeaderUsingHeaderSerializer()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            headerSerializer.Verify(_ => _.DeserializeRequestHeaders(It.IsAny<IMessageHeader>()), Times.Once);
        }

        [Fact]
        public async Task DeserializesRequestBodyUsingRequestBodySerializerForInterfaceId()
        {
            int interfaceId = fuzzy.Int32();
            var requestHeaderWithInterfaceId = Mock.Of<IServiceRemotingRequestMessageHeader>(h => h.InterfaceId == interfaceId);
            _ = headerSerializer
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Returns(requestHeaderWithInterfaceId);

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

            serviceRemotingMessageHandler.Verify(
                _ => _.HandleRequestResponseAsync(
                    It.IsAny<IServiceRemotingRequestContext>(),
                    It.Is<IServiceRemotingRequestMessage>(m => m.GetBody() == null)),
                Times.Once);
            serviceRemotingMessageHandler.Verify(
                _ => _.HandleRequestResponseAsync(
                    It.IsAny<IServiceRemotingRequestContext>(),
                    It.IsAny<IServiceRemotingRequestMessage>()),
                Times.Once);
        }

        [Fact]
        public async Task ForwardsDeserializedRequestMessageToRemotingMessageHandler()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            serviceRemotingMessageHandler.Verify(
                _ => _.HandleRequestResponseAsync(
                    It.Is(ExpectedRequestContext),
                    It.Is(ExpectedRequestMessage)),
                Times.Once);
            serviceRemotingMessageHandler.Verify(
                _ => _.HandleRequestResponseAsync(
                    It.IsAny<IServiceRemotingRequestContext>(),
                    It.IsAny<IServiceRemotingRequestMessage>()),
                Times.Once);
        }

        [Fact]
        public async Task SerializesResponseHeaderUsingHeaderSerializer()
        {
            var responseHeader = Mock.Of<IServiceRemotingResponseMessageHeader>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r => r.GetHeader() == responseHeader);
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ReturnsAsync(responseMessage);

            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            headerSerializer.Verify(_ => _.SerializeResponseHeader(responseHeader), Times.Once);
            headerSerializer.Verify(_ => _.SerializeResponseHeader(It.IsAny<IServiceRemotingResponseMessageHeader>()), Times.Once);
        }

        [Fact]
        public async Task SerializesResponseBodyUsingResponseBodySerializerForInterfaceId()
        {
            int interfaceId = fuzzy.Int32();
            var requestHeaderWithInterfaceId = Mock.Of<IServiceRemotingRequestMessageHeader>(h => h.InterfaceId == interfaceId);
            _ = headerSerializer
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Returns(requestHeaderWithInterfaceId);
            var responseBody = Mock.Of<IServiceRemotingResponseMessageBody>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r => r.GetBody() == responseBody);
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(
                    It.Is(ExpectedRequestContext),
                    It.Is<IServiceRemotingRequestMessage>(m => m.GetHeader() == requestHeaderWithInterfaceId)))
                .ReturnsAsync(responseMessage);

            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(serializersManager.GetResponseBodySerializer(interfaceId))
                .Verify(_ => _.Serialize(responseBody), Times.Once);
            Mock.Get(serializersManager.GetResponseBodySerializer(interfaceId))
                .Verify(_ => _.Serialize(It.IsAny<IServiceRemotingResponseMessageBody>()), Times.Once);
        }

        [Fact]
        public async Task ReturnsEmptyMessageWhenResponseIsNull()
        {
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ReturnsAsync((IServiceRemotingResponseMessage)null);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.Null(result.GetHeader());
            Assert.Null(result.GetBody());
        }

        [Fact]
        public async Task ReturnsMessageWithEmptyBodyWhenResponseBodySerializerReturnsNull()
        {
            var responseBody = Mock.Of<IServiceRemotingResponseMessageBody>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r => r.GetBody() == responseBody);
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ReturnsAsync(responseMessage);
            _ = Mock.Get(serializersManager.GetResponseBodySerializer(0))
                .Setup(_ => _.Serialize(responseBody))
                .Returns((IOutgoingMessageBody)null);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.NotNull(result.GetBody());
            Assert.Empty(result.GetBody().GetBodyBuffers());
        }

        [Fact]
        public async Task ReturnsMessageWithDefaultHeaderBufferWhenResponseHeaderSerializerReturnsNull()
        {
            var responseHeader = Mock.Of<IServiceRemotingResponseMessageHeader>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r => r.GetHeader() == responseHeader);
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ReturnsAsync(responseMessage);
            _ = headerSerializer
                .Setup(_ => _.SerializeResponseHeader(responseHeader))
                .Returns((IMessageHeader)null);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.NotNull(result.GetHeader());
            ArraySegment<byte> buffer = result.GetHeader().GetSendBuffer();
            Assert.Null(buffer.Array);
            Assert.Equal(0, buffer.Offset);
            Assert.Equal(0, buffer.Count);
        }

        [Fact]
        public async Task ReturnsMessageWithSerializedHeaderAndBodyBuffers()
        {
            var responseHeader = Mock.Of<IServiceRemotingResponseMessageHeader>();
            var responseBody = Mock.Of<IServiceRemotingResponseMessageBody>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r =>
                r.GetHeader() == responseHeader && r.GetBody() == responseBody);
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ReturnsAsync(responseMessage);
            var serializedHeaderBuffer = new ArraySegment<byte>([1, 2, 3]);
            _ = headerSerializer
                .Setup(_ => _.SerializeResponseHeader(responseHeader))
                .Returns(Mock.Of<IMessageHeader>(h => h.GetSendBuffer() == serializedHeaderBuffer));
            IEnumerable<ArraySegment<byte>> serializedBodyBuffers = [new ArraySegment<byte>([4, 5, 6])];
            _ = Mock.Get(serializersManager.GetResponseBodySerializer(0))
                .Setup(_ => _.Serialize(responseBody))
                .Returns(Mock.Of<IOutgoingMessageBody>(b => b.GetSendBuffers() == serializedBodyBuffers));

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.Equal(serializedHeaderBuffer, result.GetHeader().GetSendBuffer());
            Assert.Same(serializedBodyBuffers, result.GetBody().GetBodyBuffers());
        }

        [Fact]
        public async Task DisposingResultDisposesSerializedHeaderAndBody()
        {
            var responseHeader = Mock.Of<IServiceRemotingResponseMessageHeader>();
            var responseBody = Mock.Of<IServiceRemotingResponseMessageBody>();
            var responseMessage = Mock.Of<IServiceRemotingResponseMessage>(r =>
                r.GetHeader() == responseHeader && r.GetBody() == responseBody);
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ReturnsAsync(responseMessage);
            var serializedHeader = new Mock<IMessageHeader>();
            _ = headerSerializer
                .Setup(_ => _.SerializeResponseHeader(responseHeader))
                .Returns(serializedHeader.Object);
            var serializedBody = new Mock<IOutgoingMessageBody>();
            _ = Mock.Get(serializersManager.GetResponseBodySerializer(0))
                .Setup(_ => _.Serialize(responseBody))
                .Returns(serializedBody.Object);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);
            result.Dispose();

            serializedHeader.Verify(_ => _.Dispose(), Times.Once);
            serializedBody.Verify(_ => _.Dispose(), Times.Once);
        }

        [Fact]
        public async Task ReturnsMessageWithHasRemoteExceptionHeaderWhenRemotingMessageHandlerThrows()
        {
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ThrowsAsync(new InvalidOperationException(fuzzy.String()));
            ServiceRemotingResponseMessageHeader actualHeader = null;
            _ = headerSerializer
                .Setup(_ => _.SerializeResponseHeader(It.Is<IServiceRemotingResponseMessageHeader>(h => h is ServiceRemotingResponseMessageHeader)))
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
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ThrowsAsync(thrown);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            ArraySegment<byte> buffer = result.GetBody().GetBodyBuffers().Single();
            using var reader = XmlDictionaryReader.CreateBinaryReader(buffer.Array, buffer.Offset, buffer.Count, XmlDictionaryReaderQuotas.Max);
            var deserialized = (RemoteException2)new DataContractSerializer(typeof(RemoteException2)).ReadObject(reader);
            Assert.Equal(thrown.GetType().FullName, deserialized.Type);
            Assert.Equal(thrown.Message, deserialized.Message);
        }

        [Fact]
        public async Task DisposingResultDisposesSerializedHeaderWhenRemotingMessageHandlerThrows()
        {
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.Is(ExpectedRequestMessage)))
                .ThrowsAsync(new InvalidOperationException(fuzzy.String()));
            var serializedHeader = new Mock<IMessageHeader>();
            _ = headerSerializer
                .Setup(_ => _.SerializeResponseHeader(It.Is<IServiceRemotingResponseMessageHeader>(h => h is ServiceRemotingResponseMessageHeader)))
                .Returns(serializedHeader.Object);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);
            result.Dispose();

            serializedHeader.Verify(_ => _.Dispose(), Times.Once);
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
            _ = serviceRemotingMessageHandler
                .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.IsAny<IServiceRemotingRequestMessage>()))
                .ThrowsAsync(new InvalidOperationException(fuzzy.String()));

            _ = await sut.RequestResponseAsync(requestContext, inputMessage);

            Assert.True(headerDisposed);
            Assert.True(bodyDisposed);
        }

        [Fact]
        public async Task ReturnsMessageWithHasRemoteExceptionHeaderWhenRequestMessageCreationThrows()
        {
            _ = headerSerializer
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Throws(new InvalidOperationException(fuzzy.String()));
            ServiceRemotingResponseMessageHeader actualHeader = null;
            _ = headerSerializer
                .Setup(_ => _.SerializeResponseHeader(It.Is<IServiceRemotingResponseMessageHeader>(h => h is ServiceRemotingResponseMessageHeader)))
                .Callback<IServiceRemotingResponseMessageHeader>(h => actualHeader = (ServiceRemotingResponseMessageHeader)h)
                .Returns(Mock.Of<IMessageHeader>());

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Assert.NotNull(result);
            Assert.NotNull(actualHeader);
            Assert.True(actualHeader.TryGetHeaderValue("HasRemoteException", out _));
        }

        [Fact]
        public async Task ReturnsMessageWithSerializedExceptionBodyWhenRequestMessageCreationThrows()
        {
            var thrown = new InvalidOperationException(fuzzy.String());
            _ = headerSerializer
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                .Throws(thrown);

            var result = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            ArraySegment<byte> buffer = result.GetBody().GetBodyBuffers().Single();
            using var reader = XmlDictionaryReader.CreateBinaryReader(buffer.Array, buffer.Offset, buffer.Count, XmlDictionaryReaderQuotas.Max);
            var deserialized = (RemoteException2)new DataContractSerializer(typeof(RemoteException2)).ReadObject(reader);
            Assert.Equal(thrown.GetType().FullName, deserialized.Type);
            Assert.Equal(thrown.Message, deserialized.Message);
        }

        [Fact]
        public async Task DisposesInputMessageWhenRequestMessageCreationThrows()
        {
            bool headerDisposed = false;
            bool bodyDisposed = false;
            var inputMessage = new FabricTransportMessage(
                new FabricTransportRequestHeader(default, () => headerDisposed = true),
                new FabricTransportRequestBody([], () => bodyDisposed = true));
            _ = headerSerializer
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == null)))
                .Throws(new InvalidOperationException(fuzzy.String()));

            _ = await sut.RequestResponseAsync(requestContext, inputMessage);

            Assert.True(headerDisposed);
            Assert.True(bodyDisposed);
        }

        [Fact]
        public async Task SetsLogContextRequestIdFromRequestHeaderBeforeDispatchingToRemotingMessageHandler()
        {
            LogContext.Clear();
            try
            {
                var requestId = Guid.NewGuid();
                var headerWithRequestId = Mock.Of<IServiceRemotingRequestMessageHeader>(h => h.RequestId == requestId);
                _ = headerSerializer
                    .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == headerStream)))
                    .Returns(headerWithRequestId);
                var capturedRequestId = Guid.Empty;
                _ = serviceRemotingMessageHandler
                    .Setup(_ => _.HandleRequestResponseAsync(It.Is(ExpectedRequestContext), It.IsAny<IServiceRemotingRequestMessage>()))
                    .Callback(() => capturedRequestId = LogContext.GetRequestIdOrDefault())
                    .ReturnsAsync(Mock.Of<IServiceRemotingResponseMessage>());

                _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

                Assert.Equal(requestId, capturedRequestId);
            }
            finally
            {
                LogContext.Clear();
            }
        }

        [Fact(Explicit = true)] // TODO: SUT bug. fabricTransportMessage not validated; null dereference throws NullReferenceException.
        public async Task ThrowsArgumentNullExceptionWhenFabricTransportMessageIsNull()
        {
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => sut.RequestResponseAsync(requestContext, null));
            Assert.Equal("fabricTransportMessage", exception.ParamName);
        }
    }
}
