// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Common;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Client;

public abstract class ActorEventSubscriberManagerTest
{
    readonly ActorEventSubscriberManager sut = Type<ActorEventSubscriberManager>.New();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class HandleOneWayMessage : ActorEventSubscriberManagerTest
    {
        new readonly IServiceRemotingCallbackMessageHandler sut;

        // Method parameters
        readonly Mock<IServiceRemotingRequestMessage> requestMessage;

        readonly FakeDispatcher dispatcher = NewDispatcher(typeof(IEventA));
        readonly object instance = new();
        readonly SubscriptionInfo info;
        readonly int methodId;
        readonly IServiceRemotingRequestMessageBody body;

        public HandleOneWayMessage()
        {
            sut = base.sut;
            base.sut.RegisterEventDispatchers([dispatcher]);
            info = base.sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventA), instance);
            requestMessage = NewRequestMessage(info, typeof(IEventA), out methodId, out body);
        }

        [Fact]
        public void DispatchesMessageToSubscriberInstance()
        {
            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(1, dispatcher.OnDispatchCount);
            Assert.Same(instance, dispatcher.LastRemotedObject);
            Assert.Equal(methodId, dispatcher.LastMethodId);
            Assert.Same(body, dispatcher.LastRequestBody);
        }

        [Fact]
        public void DoesNothingWhenInterfaceIdHasNoRegisteredDispatcher()
        {
            // Arrange
            // RegisterSubscriber rejects event types with no registered dispatcher, so inject the subscription
            // directly to arrange a state where the later guards (subscription lookup, EventId vs InterfaceId)
            // would not stop dispatch — leaving the dispatcher-lookup early-return as the sole protection.
            int eventBId = IdUtil.ComputeIdWithCRC(typeof(IEventB));
            SubscriptionInfo eventBInfo = new(new Subscriber(fuzzy.ActorId(), eventBId, new object()));
            base.sut.Field<ConcurrentDictionary<Guid, SubscriptionInfo>>().Value[eventBInfo.Id] = eventBInfo;

            var headers = (IActorRemotingMessageHeaders)requestMessage.Object.GetHeader();
            headers.ActorId = new ActorId(eventBInfo.Id);
            headers.InterfaceId = eventBId;

            // Act
            sut.HandleOneWayMessage(requestMessage.Object);

            // Assert
            Assert.Equal(0, dispatcher.OnDispatchCount);
            requestMessage.Verify(_ => _.GetBody(), Times.Never);
        }

        [Fact]
        public void DoesNothingWhenSubscriptionIdHasNoRegisteredSubscriber()
        {
            byte[] bytes = info.Id.ToByteArray();
            bytes[0] ^= 0xFF;
            ((IActorRemotingMessageHeaders)requestMessage.Object.GetHeader()).ActorId = new ActorId(new Guid(bytes));

            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(0, dispatcher.OnDispatchCount);
            requestMessage.Verify(_ => _.GetBody(), Times.Never);
        }

        [Fact]
        public void DoesNothingWhenSubscriberEventIdDiffersFromHeaderInterfaceId()
        {
            // Arrange
            base.sut.RegisterEventDispatchers([NewDispatcher(typeof(IEventB))]);
            SubscriptionInfo otherInfo = base.sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventB), new object());

            // Route to the IEventB subscription via its id, but keep header InterfaceId == eventA.
            ((IActorRemotingMessageHeaders)requestMessage.Object.GetHeader()).ActorId = new ActorId(otherInfo.Id);

            // Act
            sut.HandleOneWayMessage(requestMessage.Object);

            // Assert
            Assert.Equal(0, dispatcher.OnDispatchCount);
            requestMessage.Verify(_ => _.GetBody(), Times.Never);
        }

        [Fact]
        public void SwallowsExceptionsThrownByDispatcher()
        {
            dispatcher.ToThrow = new InvalidOperationException();

            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(1, dispatcher.OnDispatchCount);
        }
    }

    public sealed class Instance : ActorEventSubscriberManagerTest
    {
        [Fact]
        public void IsNotNull() =>
            Assert.NotNull(ActorEventSubscriberManager.Instance);
    }

    public sealed class RegisterEventDispatchers : ActorEventSubscriberManagerTest
    {
        readonly IEnumerable<ActorMethodDispatcherBase> eventDispatchers = [NewDispatcher(typeof(IEventA)), NewDispatcher(typeof(IEventB))];

        [Fact]
        public void EnablesSubscriberRegistrationForAllDispatchersInEnumerable()
        {
            sut.RegisterEventDispatchers(eventDispatchers);

            _ = sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventA), new object());
            _ = sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventB), new object());
        }

        [Fact]
        public void IsNoOpWhenEventDispatchersIsNull()
        {
            sut.RegisterEventDispatchers(null);
            _ = Assert.Throws<ArgumentException>(() => sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventA), new object()));
        }

        [Fact]
        public void DoesNotReplaceExistingDispatcherWhenSameInterfaceIdRegisteredTwice()
        {
            // Arrange
            FakeDispatcher first = NewDispatcher(typeof(IEventA));
            FakeDispatcher second = NewDispatcher(typeof(IEventA));

            sut.RegisterEventDispatchers([first]);
            sut.RegisterEventDispatchers([second]);

            SubscriptionInfo info = sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventA), new object());
            Mock<IServiceRemotingRequestMessage> requestMessage = NewRequestMessage(info, typeof(IEventA), out _, out _);

            // Act
            sut.HandleOneWayMessage(requestMessage.Object);

            // Assert
            Assert.Equal(1, first.OnDispatchCount);
            Assert.Equal(0, second.OnDispatchCount);
        }
    }

    public sealed class RegisterSubscriber : ActorEventSubscriberManagerTest
    {
        readonly ActorId actorId = fuzzy.ActorId();
        readonly Type eventInterfaceType = typeof(IEventA);
        readonly object instance = new();

        public RegisterSubscriber() =>
            sut.RegisterEventDispatchers([NewDispatcher(typeof(IEventA))]);

        [Fact]
        public void ReturnsActiveSubscriptionInfoWithSubscriberMatchingArguments()
        {
            SubscriptionInfo info = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);

            Assert.True(info.IsActive);
            Assert.Same(actorId, info.Subscriber.ActorId);
            Assert.Equal(IdUtil.ComputeIdWithCRC(eventInterfaceType), info.Subscriber.EventId);
            Assert.Same(instance, info.Subscriber.Instance);
        }

        [Fact]
        public void ReturnsExistingSubscriptionInfoWhenCalledWithSameArguments()
        {
            SubscriptionInfo first = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);
            SubscriptionInfo second = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);
            Assert.Same(first, second);
        }

        [Fact]
        public void ReturnsDistinctSubscriptionInfoWhenCalledWithDifferentInstance()
        {
            SubscriptionInfo first = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);
            SubscriptionInfo second = sut.RegisterSubscriber(actorId, eventInterfaceType, new object());
            Assert.NotSame(first, second);
        }

        [Fact]
        public void ReturnsDistinctSubscriptionInfoWhenCalledWithDifferentActorId()
        {
            SubscriptionInfo first = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);
            SubscriptionInfo second = sut.RegisterSubscriber(new ActorId(actorId.ToString() + fuzzy.String()), eventInterfaceType, instance);
            Assert.NotSame(first, second);
        }

        [Fact]
        public void ReturnsDistinctSubscriptionInfoWhenCalledWithDifferentEventInterfaceType()
        {
            sut.RegisterEventDispatchers([NewDispatcher(typeof(IEventB))]);

            SubscriptionInfo first = sut.RegisterSubscriber(actorId, typeof(IEventA), instance);
            SubscriptionInfo second = sut.RegisterSubscriber(actorId, typeof(IEventB), instance);

            Assert.NotSame(first, second);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenEventInterfaceTypeHasNoRegisteredDispatcher() =>
            _ = Assert.Throws<ArgumentException>(() => sut.RegisterSubscriber(actorId, typeof(IEventB), instance));
    }

    public sealed class TryUnregisterSubscriber : ActorEventSubscriberManagerTest
    {
        // Method parameters
        readonly ActorId actorId = fuzzy.ActorId();
        readonly Type eventInterfaceType = typeof(IEventA);
        readonly object instance = new();

        readonly FakeDispatcher dispatcher = NewDispatcher(typeof(IEventA));

        public TryUnregisterSubscriber() =>
            sut.RegisterEventDispatchers([dispatcher]);

        [Fact]
        public void ReturnsTrueAndOutputsRegisteredInfoMarkedInactive()
        {
            SubscriptionInfo expected = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);

            bool result = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out SubscriptionInfo info);

            Assert.True(result);
            Assert.Same(expected, info);
            Assert.False(info.IsActive);
        }

        [Fact]
        public void ReturnsFalseAndOutputsNullWhenSubscriberIsNotRegistered()
        {
            bool result = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out SubscriptionInfo info);

            Assert.False(result);
            Assert.Null(info);
        }

        [Fact]
        public void ReturnsFalseAndLeavesOriginalRegistrationIntactWhenInstanceDiffers()
        {
            // Arrange
            SubscriptionInfo expected = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);

            // Act
            bool result = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, new object(), out SubscriptionInfo info);

            // Assert
            Assert.False(result);
            Assert.Null(info);
            Assert.True(expected.IsActive);

            Assert.True(sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out SubscriptionInfo removed));
            Assert.Same(expected, removed);
        }

        [Fact]
        public void ReturnsFalseAndLeavesOriginalRegistrationIntactWhenActorIdDiffers()
        {
            // Arrange
            SubscriptionInfo expected = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);

            var otherActorId = new ActorId(actorId.ToString() + fuzzy.String());

            // Act
            bool result = sut.TryUnregisterSubscriber(otherActorId, eventInterfaceType, instance, out SubscriptionInfo info);

            // Assert
            Assert.False(result);
            Assert.Null(info);
            Assert.True(expected.IsActive);

            Assert.True(sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out SubscriptionInfo removed));
            Assert.Same(expected, removed);
        }

        [Fact]
        public void ReturnsFalseAndLeavesOriginalRegistrationIntactWhenEventInterfaceTypeDiffers()
        {
            // Arrange
            sut.RegisterEventDispatchers([NewDispatcher(typeof(IEventB))]);
            SubscriptionInfo expected = sut.RegisterSubscriber(actorId, typeof(IEventA), instance);

            // Act
            bool result = sut.TryUnregisterSubscriber(actorId, typeof(IEventB), instance, out SubscriptionInfo info);

            // Assert
            Assert.False(result);
            Assert.Null(info);
            Assert.True(expected.IsActive);

            Assert.True(sut.TryUnregisterSubscriber(actorId, typeof(IEventA), instance, out SubscriptionInfo removed));
            Assert.Same(expected, removed);
        }

        [Fact]
        public void RemovesSubscriberSoSecondCallReturnsFalse()
        {
            _ = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);
            _ = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out _);

            bool result = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out _);

            Assert.False(result);
        }

        [Fact]
        public void RemovesSubscriberSoHandleOneWayMessageNoLongerDispatches()
        {
            // Arrange
            SubscriptionInfo info = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);

            _ = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out _);

            Mock<IServiceRemotingRequestMessage> requestMessage = NewRequestMessage(info, eventInterfaceType, out _, out _);

            // Act
            sut.HandleOneWayMessage(requestMessage.Object);

            // Assert
            Assert.Equal(0, dispatcher.OnDispatchCount);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenEventInterfaceTypeHasNoRegisteredDispatcher() =>
            _ = Assert.Throws<ArgumentException>(() => sut.TryUnregisterSubscriber(actorId, typeof(IEventB), instance, out _));
    }

    static FakeDispatcher NewDispatcher(Type eventInterfaceType)
    {
        var dispatcher = new FakeDispatcher();
        dispatcher.SetInterfaceId(IdUtil.ComputeIdWithCRC(eventInterfaceType));
        return dispatcher;
    }

    static Mock<IServiceRemotingRequestMessage> NewRequestMessage(
        SubscriptionInfo info,
        Type eventInterfaceType,
        out int methodId,
        out IServiceRemotingRequestMessageBody body)
    {
        methodId = fuzzy.Int32();
        body = Mock.Of<IServiceRemotingRequestMessageBody>();
        var headers = new Mock<IActorRemotingMessageHeaders>();
        _ = headers.SetupProperty(_ => _.ActorId, new ActorId(info.Id));
        _ = headers.SetupProperty(_ => _.InterfaceId, IdUtil.ComputeIdWithCRC(eventInterfaceType));
        _ = headers.SetupProperty(_ => _.MethodId, methodId);
        var requestMessage = new Mock<IServiceRemotingRequestMessage>();
        _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
        _ = requestMessage.Setup(_ => _.GetBody()).Returns(body);
        return requestMessage;
    }

    interface IEventA
    {
    }

    interface IEventB
    {
    }

    sealed class FakeDispatcher : ActorMethodDispatcherBase
    {
        internal int OnDispatchCount;
        internal object LastRemotedObject;
        internal int LastMethodId;
        internal IServiceRemotingRequestMessageBody LastRequestBody;
        internal Exception ToThrow;

        protected override void OnDispatch(int methodId, object remotedObject, IServiceRemotingRequestMessageBody requestBody)
        {
            OnDispatchCount++;
            LastMethodId = methodId;
            LastRemotedObject = remotedObject;
            LastRequestBody = requestBody;
            if (ToThrow != null)
            {
                throw ToThrow;
            }
        }

        protected override Task<IServiceRemotingResponseMessageBody> OnDispatchAsync(
            int methodId,
            object remotedObject,
            IServiceRemotingRequestMessageBody requestBody,
            IServiceRemotingMessageBodyFactory remotingMessageBodyFactory,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        protected override object CreateWrappedResponseBody(int methodId, object retVal) =>
            throw new NotImplementedException();
    }
}
