// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.IO;
using Fuzzy;
using Microsoft.ServiceFabric.FabricTransport;
using Microsoft.ServiceFabric.FabricTransport.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class FabricTransportRemotingCallbackMessageHandlerTest
{
    readonly IFabricTransportCallbackMessageHandler sut;

    // Constructor parameters
    readonly IServiceRemotingCallbackMessageHandler remotingCallbackClient = Mock.Of<IServiceRemotingCallbackMessageHandler>();
    readonly Mock<ServiceRemotingMessageSerializersManager> manager;

    readonly Mock<IServiceRemotingMessageHeaderSerializer> headerSerializer = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportRemotingCallbackMessageHandlerTest()
    {
        manager = new Mock<ServiceRemotingMessageSerializersManager>(null, headerSerializer.Object, false) { CallBase = true };
        sut = new FabricTransportRemotingCallbackMessageHandler(remotingCallbackClient, manager.Object);
    }

    public sealed class Constructor : FabricTransportRemotingCallbackMessageHandlerTest
    {
        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate remotingCallbackClient; null causes NullReferenceException in OneWayMessage.
        public void ThrowsArgumentNullExceptionWhenRemotingCallbackClientIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => new FabricTransportRemotingCallbackMessageHandler(null, manager.Object));
            Assert.Equal("remotingCallbackClient", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate manager; null causes NullReferenceException in OneWayMessage.
        public void ThrowsArgumentNullExceptionWhenManagerIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(
                () => new FabricTransportRemotingCallbackMessageHandler(remotingCallbackClient, null));
            Assert.Equal("manager", exception.ParamName);
        }
    }

    public sealed class OneWayMessage : FabricTransportRemotingCallbackMessageHandlerTest
    {
        // Method parameters
        readonly FabricTransportMessage message;

        readonly Stream header = Mock.Of<Stream>();
        readonly Stream body = Mock.Of<Stream>();
        readonly int interfaceId = fuzzy.Int32().Minimum(1); // Avoid colliding with default 0 from Mock.Of<IServiceRemotingRequestMessageHeader>(); not a SUT contract.
        readonly IServiceRemotingRequestMessageHeader requestHeader;
        readonly IServiceRemotingRequestMessageBody requestBody = Mock.Of<IServiceRemotingRequestMessageBody>();
        readonly Mock<IServiceRemotingRequestMessageBodySerializer> bodySerializer = new();

        public OneWayMessage()
        {
            requestHeader = Mock.Of<IServiceRemotingRequestMessageHeader>(h => h.InterfaceId == interfaceId);
            message = new FabricTransportMessage(new FabricTransportRequestHeader(header), new FabricTransportRequestBody(body));

            _ = headerSerializer
                .Setup(_ => _.DeserializeRequestHeaders(It.Is<IMessageHeader>(h => h.GetReceivedBuffer() == header)))
                .Returns(requestHeader);
            _ = manager
                .Setup(_ => _.CreateSerializers(interfaceId))
                .Returns(new CacheEntry(bodySerializer.Object, null));
            _ = bodySerializer
                .Setup(_ => _.Deserialize(It.Is<IIncomingMessageBody>(b => b.GetReceivedBuffer() == body)))
                .Returns(requestBody);
        }

        [Fact]
        public void DeserializesAndForwardsRequestToRemotingCallbackClient()
        {
            sut.OneWayMessage(message);

            Mock.Get(remotingCallbackClient).Verify(
                _ => _.HandleOneWayMessage(It.Is<IServiceRemotingRequestMessage>(m => m.GetHeader() == requestHeader && m.GetBody() == requestBody)),
                Times.Once);
            Mock.Get(remotingCallbackClient).Verify(
                _ => _.HandleOneWayMessage(It.IsAny<IServiceRemotingRequestMessage>()),
                Times.Once);
        }

        [Fact]
        public void PassesNullBodyToRemotingCallbackClientWhenMessageBodyIsNull()
        {
            var messageWithoutBody = new FabricTransportMessage(new FabricTransportRequestHeader(header), null);

            sut.OneWayMessage(messageWithoutBody);

            Mock.Get(remotingCallbackClient).Verify(
                _ => _.HandleOneWayMessage(It.Is<IServiceRemotingRequestMessage>(m => m.GetHeader() == requestHeader && m.GetBody() == null)),
                Times.Once);
            Mock.Get(remotingCallbackClient).Verify(
                _ => _.HandleOneWayMessage(It.IsAny<IServiceRemotingRequestMessage>()),
                Times.Once);
            bodySerializer.Verify(_ => _.Deserialize(It.IsAny<IIncomingMessageBody>()), Times.Never);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. message not validated; null dereference throws NullReferenceException.
        public void ThrowsArgumentNullExceptionWhenMessageIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => sut.OneWayMessage(null));
            Assert.Equal("message", exception.ParamName);
        }
    }
}
