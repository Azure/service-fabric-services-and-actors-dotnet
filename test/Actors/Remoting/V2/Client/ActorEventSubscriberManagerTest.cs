// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Threading;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Common;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Client;

public abstract class ActorEventSubscriberManagerTest
{
    readonly ActorEventSubscriberManager sut =
        (ActorEventSubscriberManager)Activator.CreateInstance(typeof(ActorEventSubscriberManager), nonPublic: true);

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class HandleOneWayMessage : ActorEventSubscriberManagerTest
    {
        // Method parameters
        readonly Mock<IServiceRemotingRequestMessage> requestMessage = new();

        readonly FakeDispatcher dispatcher = NewDispatcher(typeof(IEventA));
        readonly Mock<IActorRemotingMessageHeaders> headers = new();
        readonly IServiceRemotingRequestMessageBody body = Mock.Of<IServiceRemotingRequestMessageBody>();
        readonly int methodId = fuzzy.Int32();
        readonly object instance = new();
        readonly SubscriptionInfo info;

        public HandleOneWayMessage()
        {
            sut.RegisterEventDispatchers(new[] { dispatcher });
            info = sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventA), instance);

            _ = headers.SetupProperty(_ => _.ActorId, new ActorId(info.Id));
            _ = headers.SetupProperty(_ => _.InterfaceId, IdUtil.ComputeIdWithCRC(typeof(IEventA)));
            _ = headers.SetupProperty(_ => _.MethodId, methodId);

            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(body);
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
            headers.Object.InterfaceId = IdUtil.ComputeIdWithCRC(typeof(IEventB));

            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(0, dispatcher.OnDispatchCount);
        }

        [Fact]
        public void DoesNothingWhenSubscriptionIdHasNoRegisteredSubscriber()
        {
            headers.Object.ActorId = new ActorId(Guid.NewGuid());

            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(0, dispatcher.OnDispatchCount);
        }

        [Fact]
        public void DoesNothingWhenSubscriberEventIdDiffersFromHeaderInterfaceId()
        {
            FakeDispatcher otherDispatcher = NewDispatcher(typeof(IEventB));
            sut.RegisterEventDispatchers(new[] { otherDispatcher });
            SubscriptionInfo otherInfo = sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventB), new object());

            // Route to the IEventB subscription via its id, but keep header InterfaceId == eventA.
            headers.Object.ActorId = new ActorId(otherInfo.Id);

            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(0, dispatcher.OnDispatchCount);
            Assert.Equal(0, otherDispatcher.OnDispatchCount);
        }

        [Fact]
        public void SwallowsExceptionsThrownByDispatcher()
        {
            dispatcher.ToThrow = new InvalidOperationException();

            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(1, dispatcher.OnDispatchCount);
        }
    }

    public sealed class Instance_ : ActorEventSubscriberManagerTest
    {
        [Fact]
        public void IsSingleton() =>
            Assert.Same(ActorEventSubscriberManager.Instance, ActorEventSubscriberManager.Instance);
    }

    public sealed class RegisterEventDispatchers : ActorEventSubscriberManagerTest
    {
        [Fact]
        public void DoesNothingWhenEventDispatchersIsNull() =>
            sut.RegisterEventDispatchers(null);

        [Fact]
        public void EnablesSubscriberRegistrationForRegisteredEventType()
        {
            FakeDispatcher dispatcher = NewDispatcher(typeof(IEventA));

            sut.RegisterEventDispatchers(new[] { dispatcher });

            SubscriptionInfo info = sut.RegisterSubscriber(fuzzy.ActorId(), typeof(IEventA), new object());
            Assert.NotNull(info);
        }
    }

    public sealed class RegisterSubscriber : ActorEventSubscriberManagerTest
    {
        // Method parameters
        readonly ActorId actorId = fuzzy.ActorId();
        readonly Type eventInterfaceType = typeof(IEventA);
        readonly object instance = new();

        public RegisterSubscriber() =>
            sut.RegisterEventDispatchers(new[] { NewDispatcher(typeof(IEventA)) });

        [Fact]
        public void ReturnsActiveSubscriptionInfoWithSubscriberMatchingArguments()
        {
            SubscriptionInfo info = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);

            Assert.True(info.IsActive);
            Assert.Equal(actorId, info.Subscriber.ActorId);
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
        public void ThrowsArgumentExceptionWhenEventInterfaceTypeHasNoRegisteredDispatcher() =>
            Assert.Throws<ArgumentException>(() => sut.RegisterSubscriber(actorId, typeof(IEventB), instance));
    }

    public sealed class TryUnregisterSubscriber : ActorEventSubscriberManagerTest
    {
        // Method parameters
        readonly ActorId actorId = fuzzy.ActorId();
        readonly Type eventInterfaceType = typeof(IEventA);
        readonly object instance = new();

        public TryUnregisterSubscriber() =>
            sut.RegisterEventDispatchers(new[] { NewDispatcher(typeof(IEventA)) });

        [Fact]
        public void ReturnsFalseAndOutputsNullWhenSubscriberIsNotRegistered()
        {
            bool result = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out SubscriptionInfo info);

            Assert.False(result);
            Assert.Null(info);
        }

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
            FakeDispatcher dispatcher = NewDispatcher(eventInterfaceType);
            sut.RegisterEventDispatchers(new[] { dispatcher });
            SubscriptionInfo info = sut.RegisterSubscriber(actorId, eventInterfaceType, instance);

            _ = sut.TryUnregisterSubscriber(actorId, eventInterfaceType, instance, out _);

            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, new ActorId(info.Id));
            _ = headers.SetupProperty(_ => _.InterfaceId, IdUtil.ComputeIdWithCRC(eventInterfaceType));
            _ = headers.SetupProperty(_ => _.MethodId, fuzzy.Int32());
            var requestMessage = new Mock<IServiceRemotingRequestMessage>();
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(Mock.Of<IServiceRemotingRequestMessageBody>());

            sut.HandleOneWayMessage(requestMessage.Object);

            Assert.Equal(0, dispatcher.OnDispatchCount);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenEventInterfaceTypeHasNoRegisteredDispatcher() =>
            Assert.Throws<ArgumentException>(() => sut.TryUnregisterSubscriber(actorId, typeof(IEventB), instance, out _));
    }

    static FakeDispatcher NewDispatcher(Type eventInterfaceType)
    {
        var dispatcher = new FakeDispatcher();
        dispatcher.SetInterfaceId(IdUtil.ComputeIdWithCRC(eventInterfaceType));
        return dispatcher;
    }

    public interface IEventA
    {
    }

    public interface IEventB
    {
    }

    sealed class FakeDispatcher : ActorMethodDispatcherBase
    {
        public int OnDispatchCount;
        public object LastRemotedObject;
        public int LastMethodId;
        public IServiceRemotingRequestMessageBody LastRequestBody;
        public Exception ToThrow;

        protected override void OnDispatch(int methodId, object remotedObject, IServiceRemotingRequestMessageBody requestBody)
        {
            this.OnDispatchCount++;
            this.LastMethodId = methodId;
            this.LastRemotedObject = remotedObject;
            this.LastRequestBody = requestBody;
            if (this.ToThrow != null)
            {
                throw this.ToThrow;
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
