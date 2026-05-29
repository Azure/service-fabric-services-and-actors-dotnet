// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Client;
using Microsoft.ServiceFabric.Services.Common;
using Microsoft.ServiceFabric.Services.Remoting.V2.Builder;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorCodeBuilderTest
{
    public sealed class GetOrCreateEventProxyGenerator : ActorCodeBuilderTest
    {
        readonly Type actorEventInterfaceType = typeof(IEventProxyTestEvent);

        [Fact]
        public void ReturnsGeneratorForGivenActorEventInterfaceType()
        {
            ActorEventProxyGenerator generator = ActorCodeBuilder.GetOrCreateEventProxyGenerator(actorEventInterfaceType);
            Assert.Same(actorEventInterfaceType, generator.ProxyInterfaceType);
        }

        [Fact]
        public void ReturnsSameGeneratorWhenCalledTwiceForTheSameActorEventInterfaceType()
        {
            ActorEventProxyGenerator first = ActorCodeBuilder.GetOrCreateEventProxyGenerator(actorEventInterfaceType);
            ActorEventProxyGenerator second = ActorCodeBuilder.GetOrCreateEventProxyGenerator(actorEventInterfaceType);
            Assert.Same(first, second);
        }

        [Fact]
        public void RegistersKnownTypesForActorEventInterface()
        {
            _ = ActorCodeBuilder.GetOrCreateEventProxyGenerator(actorEventInterfaceType);

            Assert.True(ActorCodeBuilder.TryGetKnownTypes(actorEventInterfaceType.FullName, out InterfaceDetails details));
            Assert.Same(actorEventInterfaceType, details.ServiceInterfaceType);
        }

        public interface IEventProxyTestEvent : IActorEvents
        {
            void Notify();
        }
    }

    public sealed class GetOrCreateMethodDispatcher : ActorCodeBuilderTest
    {
        readonly Type actorInterfaceType = typeof(IDispatcherTestActor);

        [Fact]
        public void ReturnsDispatcherWithInterfaceIdComputedWithCRC()
        {
            ActorMethodDispatcherBase dispatcher = ActorCodeBuilder.GetOrCreateMethodDispatcher(actorInterfaceType);
            Assert.Equal(1273345274, dispatcher.InterfaceId);
        }

        [Fact]
        public void ReturnsSameDispatcherWhenCalledTwiceForTheSameActorInterfaceType()
        {
            ActorMethodDispatcherBase first = ActorCodeBuilder.GetOrCreateMethodDispatcher(actorInterfaceType);
            ActorMethodDispatcherBase second = ActorCodeBuilder.GetOrCreateMethodDispatcher(actorInterfaceType);
            Assert.Same(first, second);
        }

        public interface IDispatcherTestActor : IActor { }
    }

    public sealed class GetOrCreateProxyGenerator : ActorCodeBuilderTest
    {
        readonly Type actorInterfaceType = typeof(IProxyTestActor);

        [Fact]
        public void ReturnsGeneratorForGivenActorInterfaceType()
        {
            ActorProxyGenerator generator = ActorCodeBuilder.GetOrCreateProxyGenerator(actorInterfaceType);
            Assert.Same(actorInterfaceType, generator.ProxyInterfaceType);
        }

        [Fact]
        public void RegistersKnownTypesForActorInterface()
        {
            _ = ActorCodeBuilder.GetOrCreateProxyGenerator(actorInterfaceType);

            Assert.True(ActorCodeBuilder.TryGetKnownTypes(actorInterfaceType.FullName, out InterfaceDetails details));
            Assert.Same(actorInterfaceType, details.ServiceInterfaceType);
        }

        [Fact]
        public void ReturnsSameGeneratorWhenCalledTwiceForTheSameActorInterfaceType()
        {
            ActorProxyGenerator first = ActorCodeBuilder.GetOrCreateProxyGenerator(actorInterfaceType);
            ActorProxyGenerator second = ActorCodeBuilder.GetOrCreateProxyGenerator(actorInterfaceType);
            Assert.Same(first, second);
        }

        [Fact]
        public void ReturnsGeneratorForActorInterfaceThatPublishesEventsAndDerivesFromBaseActorInterface()
        {
            ActorProxyGenerator generator = ActorCodeBuilder.GetOrCreateProxyGenerator(typeof(IDerivedProxyTestActor));
            Assert.Same(typeof(IDerivedProxyTestActor), generator.ProxyInterfaceType);

            // The inherited actor interface was registered as a known type while building the proxy.
            Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(IBaseProxyTestActor).FullName, out InterfaceDetails baseDetails));
            Assert.Same(typeof(IBaseProxyTestActor), baseDetails.ServiceInterfaceType);

            // The event interface dispatcher was registered with ActorEventSubscriberManager;
            // RegisterSubscriber throws ArgumentException via GetAndEnsureEventId when it wasn't.
            SubscriptionInfo info = ActorEventSubscriberManager.Instance.RegisterSubscriber(
                new ActorId(Guid.NewGuid()), typeof(IProxyTestActorEvent), this);
            Assert.NotNull(info);
        }

        public interface IProxyTestActor : IActor { }

        public interface IBaseProxyTestActor : IActor { }

        public interface IProxyTestActorEvent : IActorEvents
        {
            void Notify();
        }

        public interface IDerivedProxyTestActor : IBaseProxyTestActor, IActorEventPublisher<IProxyTestActorEvent> { }
    }

    public sealed class TryGetKnownTypes_Int32_InterfaceDetails : ActorCodeBuilderTest
    {
        [Fact]
        public void ReturnsFalseWhenInterfaceIdIsNotRegistered()
        {
            int interfaceId = IdUtil.ComputeIdWithCRC(typeof(IUnregisteredByIdActor));

            bool found = ActorCodeBuilder.TryGetKnownTypes(interfaceId, out InterfaceDetails interfaceDetails);

            Assert.False(found);
            Assert.Null(interfaceDetails);
        }

        [Fact]
        public void ReturnsTrueWithDetailsForInterfaceIdRegisteredByGetOrCreateMethodDispatcher()
        {
            _ = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(IKnownByIdActor));
            int interfaceId = IdUtil.ComputeIdWithCRC(typeof(IKnownByIdActor));

            bool found = ActorCodeBuilder.TryGetKnownTypes(interfaceId, out InterfaceDetails interfaceDetails);

            Assert.True(found);
            Assert.Same(typeof(IKnownByIdActor), interfaceDetails.ServiceInterfaceType);
        }

        public interface IKnownByIdActor : IActor { }

        public interface IUnregisteredByIdActor : IActor { }
    }

    public sealed class TryGetKnownTypes_String_InterfaceDetails : ActorCodeBuilderTest
    {
        [Fact]
        public void ReturnsFalseWhenInterfaceNameIsNotRegistered()
        {
            bool found = ActorCodeBuilder.TryGetKnownTypes(typeof(IUnregisteredByNameActor).FullName, out InterfaceDetails interfaceDetails);
            Assert.False(found);
            Assert.Null(interfaceDetails);
        }

        [Fact]
        public void ReturnsTrueWithDetailsForInterfaceNameRegisteredByGetOrCreateMethodDispatcher()
        {
            _ = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(IKnownByNameActor));

            bool found = ActorCodeBuilder.TryGetKnownTypes(typeof(IKnownByNameActor).FullName, out InterfaceDetails interfaceDetails);

            Assert.True(found);
            Assert.Same(typeof(IKnownByNameActor), interfaceDetails.ServiceInterfaceType);
        }

        public interface IKnownByNameActor : IActor { }

        public interface IUnregisteredByNameActor : IActor { }
    }
}
