// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Threading;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Client;

public abstract class ActorServicePartitionClientTest
{
    readonly ActorServicePartitionClient sut;

    // Constructor parameters
    readonly Mock<IServiceRemotingClientFactory> remotingClientFactory = new();
    readonly Uri serviceUri = fuzzy.Uri();
    readonly ActorId actorId = fuzzy.ActorId();
    readonly string listenerName = fuzzy.String();
    readonly OperationRetrySettings retrySettings = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorServicePartitionClientTest()
    {
        _ = remotingClientFactory.Setup(_ => _.GetRemotingMessageBodyFactory()).Returns(Mock.Of<IServiceRemotingMessageBodyFactory>());
        sut = new ActorServicePartitionClient(remotingClientFactory.Object, serviceUri, actorId, listenerName, retrySettings);
    }

    public sealed class Constructor : ActorServicePartitionClientTest
    {
        [Fact]
        public void StoresActorId() => Assert.Same(actorId, sut.ActorId);

        [Fact]
        public void PassesServiceUriToBase() => Assert.Same(serviceUri, sut.ServiceUri);

        [Fact]
        public void PassesRemotingClientFactoryToBase() => Assert.Same(remotingClientFactory.Object, sut.Factory);

        [Fact]
        public void PassesListenerNameToBase() => Assert.Same(listenerName, sut.ListenerName);

        [Fact]
        public void DerivesPartitionKeyFromActorId() => Assert.Equal(actorId.GetPartitionKey(), sut.PartitionKey.Value);

        [Fact]
        public void UsesDefaultTargetReplicaSelector() => Assert.Equal(TargetReplicaSelector.Default, sut.TargetReplicaSelector);

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate remotingClientFactory.
        public void ThrowsArgumentNullExceptionWhenRemotingClientFactoryIsNull()
        {
            // The constructor dereferences remotingClientFactory.GetRemotingMessageBodyFactory() without
            // validation. The defect surfaces as a NullReferenceException.
            var exception = Assert.Throws<ArgumentNullException>(
                () => new ActorServicePartitionClient(null, serviceUri, actorId, listenerName, retrySettings));
            Assert.Equal("remotingClientFactory", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate actorId.
        public void ThrowsArgumentNullExceptionWhenActorIdIsNull()
        {
            // The base initializer dereferences actorId.GetPartitionKey() without validation. The defect
            // surfaces as a NullReferenceException.
            var exception = Assert.Throws<ArgumentNullException>(
                () => new ActorServicePartitionClient(remotingClientFactory.Object, serviceUri, null, listenerName, retrySettings));
            Assert.Equal(nameof(actorId), exception.ParamName);
        }
    }

    public abstract class SendsRequestThroughCommunicationClient : ActorServicePartitionClientTest
    {
        // Method parameters
        protected readonly int eventInterfaceId = fuzzy.Int32();
        protected readonly Guid subscriberId = Guid.NewGuid();

        protected readonly Mock<IServiceRemotingClient> client = new();

        protected IServiceRemotingRequestMessage actualMessage;

        protected SendsRequestThroughCommunicationClient()
        {
            _ = remotingClientFactory
                .Setup(_ => _.GetClientAsync(
                    serviceUri,
                    It.Is<ServicePartitionKey>(key => key.Kind == sut.PartitionKey.Kind && Equals(key.Value, sut.PartitionKey.Value)),
                    TargetReplicaSelector.Default,
                    listenerName,
                    retrySettings,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(client.Object);

            _ = client
                .Setup(_ => _.RequestResponseAsync(It.IsAny<IServiceRemotingRequestMessage>()))
                .Callback<IServiceRemotingRequestMessage>(message => actualMessage = message)
                .ReturnsAsync(Mock.Of<IServiceRemotingResponseMessage>());
        }

        protected void VerifySentExactlyOneRequest()
        {
            remotingClientFactory.Verify(
                _ => _.GetClientAsync(
                    It.IsAny<Uri>(),
                    It.IsAny<ServicePartitionKey>(),
                    It.IsAny<TargetReplicaSelector>(),
                    It.IsAny<string>(),
                    It.IsAny<OperationRetrySettings>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            client.Verify(_ => _.RequestResponseAsync(It.IsAny<IServiceRemotingRequestMessage>()), Times.Once);
        }
    }

    public sealed class SubscribeAsync : SendsRequestThroughCommunicationClient
    {
        [Fact]
        public async Task SendsRequestWithActorEventSubscriptionHeaders()
        {
            await sut.SubscribeAsync(eventInterfaceId, subscriberId);

            var headers = (ActorRemotingMessageHeaders)actualMessage.GetHeader();
            Assert.Same(actorId, headers.ActorId);
            Assert.Equal(ActorEventSubscription.InterfaceId, headers.InterfaceId);
            Assert.Equal(ActorEventSubscription.SubscribeMethodId, headers.MethodId);
            Assert.Equal(ActorEventSubscription.SubscribeMethodName, headers.MethodName);
            VerifySentExactlyOneRequest();
        }

        [Fact]
        public async Task SendsRequestWithEventSubscriptionRequestBody()
        {
            await sut.SubscribeAsync(eventInterfaceId, subscriberId);

            var body = (EventSubscriptionRequestBody)actualMessage.GetBody().GetParameter(0, "Value", typeof(EventSubscriptionRequestBody));
            Assert.Equal(eventInterfaceId, body.EventInterfaceId);
            Assert.Equal(subscriberId, body.SubscriptionId);
            VerifySentExactlyOneRequest();
        }

        [Fact]
        public async Task PublishesRequestIdToLogContext()
        {
            await sut.SubscribeAsync(eventInterfaceId, subscriberId);

            var headers = (ActorRemotingMessageHeaders)actualMessage.GetHeader();
            Assert.True(LogContext.TryGet(out var context));
            Assert.Equal(headers.RequestId, context.RequestId);
        }

        [Fact]
        public async Task GeneratesUniqueRequestIdPerCall()
        {
            await sut.SubscribeAsync(eventInterfaceId, subscriberId);
            var first = ((ActorRemotingMessageHeaders)actualMessage.GetHeader()).RequestId;

            await sut.SubscribeAsync(eventInterfaceId, subscriberId);
            var second = ((ActorRemotingMessageHeaders)actualMessage.GetHeader()).RequestId;

            Assert.NotEqual(Guid.Empty, first);
            Assert.NotEqual(first, second);
        }
    }

    public sealed class UnsubscribeAsync : SendsRequestThroughCommunicationClient
    {
        [Fact]
        public async Task SendsRequestWithActorEventUnsubscriptionHeaders()
        {
            await sut.UnsubscribeAsync(eventInterfaceId, subscriberId);

            var headers = (ActorRemotingMessageHeaders)actualMessage.GetHeader();
            Assert.Same(actorId, headers.ActorId);
            Assert.Equal(ActorEventSubscription.InterfaceId, headers.InterfaceId);
            Assert.Equal(ActorEventSubscription.UnSubscribeMethodId, headers.MethodId);
            Assert.Equal(ActorEventSubscription.UnSubscribeMethodName, headers.MethodName);
            VerifySentExactlyOneRequest();
        }

        [Fact]
        public async Task SendsRequestWithEventSubscriptionRequestBody()
        {
            await sut.UnsubscribeAsync(eventInterfaceId, subscriberId);

            var body = (EventSubscriptionRequestBody)actualMessage.GetBody().GetParameter(0, "Value", typeof(EventSubscriptionRequestBody));
            Assert.Equal(eventInterfaceId, body.EventInterfaceId);
            Assert.Equal(subscriberId, body.SubscriptionId);
            VerifySentExactlyOneRequest();
        }

        [Fact]
        public async Task PublishesRequestIdToLogContext()
        {
            await sut.UnsubscribeAsync(eventInterfaceId, subscriberId);

            var headers = (ActorRemotingMessageHeaders)actualMessage.GetHeader();
            Assert.True(LogContext.TryGet(out var context));
            Assert.Equal(headers.RequestId, context.RequestId);
        }

        [Fact]
        public async Task GeneratesUniqueRequestIdPerCall()
        {
            await sut.UnsubscribeAsync(eventInterfaceId, subscriberId);
            var first = ((ActorRemotingMessageHeaders)actualMessage.GetHeader()).RequestId;

            await sut.UnsubscribeAsync(eventInterfaceId, subscriberId);
            var second = ((ActorRemotingMessageHeaders)actualMessage.GetHeader()).RequestId;

            Assert.NotEqual(Guid.Empty, first);
            Assert.NotEqual(first, second);
        }
    }
}
