// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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

    readonly IDiagnosticEvents diagnosticEvents = Mock.Of<IDiagnosticEvents>();
    readonly IServiceRemotingMessageHandler serviceRemotingMessageHandler = (IServiceRemotingMessageHandler)new Mock<IServiceRemotingMessageHandler>() { DefaultValue = DefaultValue.Mock }.As<IDisposable>().Object;
    readonly IServiceRemotingMessageSerializersManager serializersManager = new Mock<IServiceRemotingMessageSerializersManager>() { DefaultValue = DefaultValue.Mock }.Object;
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
            new ExceptionSerializer([new DefaultExceptionConvertor()], new FabricTransportRemotingListenerSettings { RemotingExceptionDepth = 2 }),
            Guid.NewGuid(),
            fuzzy.Int64(),
            new Mock<IMeterProvider<TimeSpan>>() { DefaultValue = DefaultValue.Mock }.Object);
    }

    public sealed class Constructor : FabricTransportMessageHandlerTest
    {
        [Fact]
        public void HasDiagnosticsEventsField()
        {
            var field = sut.Field<IDiagnosticEvents>();

            _ = Assert.IsType<AggregatedDiagnosticEvents>(field.Value);
        }

        [Fact]
        public void DiagnosticsEventsHasPerformanceCounterEventsRegistered()
        {
            var field = sut.Field<IDiagnosticEvents>().Value;
            var registeredDiagnosticEvents = field.Field<IEnumerable<IDiagnosticEvents>>().Value;

            Assert.Equal(2, registeredDiagnosticEvents.Count());
            _ = Assert.IsType<PerformanceCounterDiagnosticEvents>(registeredDiagnosticEvents.ToList()[0]);
            _ = Assert.IsType<TelemetryDiagnosticEvents>(registeredDiagnosticEvents.ToList()[1]);
        }

        [Fact]
        public void HasClockField()
        {
            var field = sut.Field<IClock>();

            _ = Assert.IsAssignableFrom<SystemClock>(field.Value);
        }

        [Fact]
        public void InitializesServiceRemotingPerformanceCounterProvider()
        {
            var field = sut.Field<ServiceRemotingPerformanceCounterProvider>();

            Assert.NotNull(field.Value);
        }
    }

    public sealed class RequestResponseAsync : FabricTransportMessageHandlerTest
    {

        readonly FabricTransportMessage fabricTransportMessage = new(new FabricTransportRequestHeader(Mock.Of<Stream>()), new FabricTransportRequestBody(Mock.Of<Stream>()));
        readonly FabricTransportRequestContext requestContext = new(null, null);

        public RequestResponseAsync()
        {
            // After creating SUT, we replace DiagnosticsSource with a mock
            sut.Field<IDiagnosticEvents>().Set(diagnosticEvents);
            sut.Field<IClock>().Set(clock);
        }

        [Fact]
        public async Task ShouldCallRequestResponseDiagnostics()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(diagnosticEvents).Verify(d => d.OnRequestResponseBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnRequestResponseEnd(currentTime), Times.Once);
        }

        [Fact]
        public async Task ShouldCallTransportMessageDiagnostics()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(diagnosticEvents).Verify(d => d.OnCreateTransportMessageBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnCreateTransportMessageEnd(currentTime), Times.Once);
        }

        [Fact]
        public async Task ShouldCallRemotingMessageDiagnostics()
        {
            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(diagnosticEvents).Verify(d => d.OnRemotingRequestBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnRemotingRequestEnd(currentTime), Times.Once);
        }

        [Fact]
        public async Task ShouldCallDiagnostics_InCorrectSequence()
        {
            var sequence = new MockSequence();
            var remotingMethodStartTime = currentTime.AddMinutes(1);
            var transportMethodStartTime = currentTime.AddMinutes(2);

            Action onSerializationBeginCallback = () => Mock.Get(clock).Setup(c => c.UtcNow).Returns(transportMethodStartTime);
            Action onRequestBeginCallback = () =>
            {
                _ = Mock.Get(clock).Setup(c => c.UtcNow).Returns(remotingMethodStartTime);
                _ = Mock.Get(diagnosticEvents).InSequence(sequence).Setup(d => d.OnRemotingRequestBegin()).Callback(onSerializationBeginCallback);
            };
            _ = Mock.Get(diagnosticEvents).InSequence(sequence).Setup(d => d.OnRequestResponseBegin()).Callback(onRequestBeginCallback);

            _ = await sut.RequestResponseAsync(requestContext, fabricTransportMessage);

            Mock.Get(diagnosticEvents).Verify(d => d.OnRequestResponseBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnRequestResponseEnd(currentTime), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnRemotingRequestBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnRemotingRequestEnd(remotingMethodStartTime), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnCreateTransportMessageBegin(), Times.Once);
            Mock.Get(diagnosticEvents).Verify(d => d.OnCreateTransportMessageEnd(transportMethodStartTime), Times.Once);

            // cleanup
            _ = Mock.Get(clock).Setup(c => c.UtcNow).Returns(currentTime);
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
                .Setup(_ => _.DeserializeRequestHeaders(It.IsAny<IMessageHeader>()))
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
                .Setup(_ => _.DeserializeRequestHeaders(It.IsAny<IMessageHeader>()))
                .Returns(requestHeader);
            _ = Mock.Get(serializersManager.GetRequestBodySerializer(0))
                .Setup(_ => _.Deserialize(It.IsAny<IIncomingMessageBody>()))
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
                .Setup(_ => _.DeserializeRequestHeaders(It.IsAny<IMessageHeader>()))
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
            Assert.Equal(default(ArraySegment<byte>), result.GetHeader().GetSendBuffer());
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
        public async Task DisposesInputMessageInFinally()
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
    }

    public sealed class HandleOneWay : FabricTransportMessageHandlerTest
    {
        // Method parameters
        readonly FabricTransportRequestContext requestContext = new(null, null);
        readonly FabricTransportMessage requestTransportMessage = new(new FabricTransportRequestHeader(Mock.Of<Stream>()), new FabricTransportRequestBody(Mock.Of<Stream>()));

        [Fact]
        public void ThrowsNotImplementedException() =>
            Assert.Throws<NotImplementedException>(() => sut.HandleOneWay(requestContext, requestTransportMessage));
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
        public void DoesNotThrowWhenServiceRemotingPerformanceCounterProviderIsNull()
        {
            sut.Field<ServiceRemotingPerformanceCounterProvider>().Set(null);

            sut.Dispose();
        }
    }
}
