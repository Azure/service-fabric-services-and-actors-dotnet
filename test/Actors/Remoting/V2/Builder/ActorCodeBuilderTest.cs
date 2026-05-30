// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Client;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Common;
using Microsoft.ServiceFabric.Services.Remoting.V2.Builder;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorCodeBuilderTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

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
            Assert.Equal(-532617487, details.Id); // CRC of "Microsoft.ServiceFabric.Actors.Remoting.V2.Builder.ActorCodeBuilderTest+GetOrCreateEventProxyGenerator+IEventProxyTestEvent"
            Assert.Contains(nameof(IEventProxyTestEvent.Notify), details.MethodNames.Keys);
            // Notify() is parameterless and void, so MethodBodyTypesBuilder creates no request/response bodies.
            Assert.Empty(details.RequestKnownTypes);
            Assert.Empty(details.ResponseKnownTypes);
            Assert.Empty(details.RequestWrappedKnownTypes);
            Assert.Empty(details.ResponseWrappedKnownTypes);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. GetOrCreateEventProxyGenerator doesn't validate actorEventInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorEventInterfaceTypeIsNull()
        {
            // The internal Dictionary<Type, ...> lookup throws ArgumentNullException with ParamName "key"
            // because the public method passes null through without a guard.
            var exception = Assert.Throws<ArgumentNullException>(() => ActorCodeBuilder.GetOrCreateEventProxyGenerator(null));
            Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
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
            Assert.Equal(1273345274, dispatcher.InterfaceId); // CRC of "Microsoft.ServiceFabric.Actors.Remoting.V2.Builder.ActorCodeBuilderTest+GetOrCreateMethodDispatcher+IDispatcherTestActor"
        }

        [Fact]
        public void ReturnsSameDispatcherWhenCalledTwiceForTheSameActorInterfaceType()
        {
            ActorMethodDispatcherBase first = ActorCodeBuilder.GetOrCreateMethodDispatcher(actorInterfaceType);
            ActorMethodDispatcherBase second = ActorCodeBuilder.GetOrCreateMethodDispatcher(actorInterfaceType);
            Assert.Same(first, second);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. GetOrCreateMethodDispatcher doesn't validate actorInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorInterfaceTypeIsNull()
        {
            // The internal Dictionary<Type, ...> lookup throws ArgumentNullException with ParamName "key"
            // because the public method passes null through without a guard.
            var exception = Assert.Throws<ArgumentNullException>(() => ActorCodeBuilder.GetOrCreateMethodDispatcher(null));
            Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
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
        public void ReturnsSameGeneratorWhenCalledTwiceForTheSameActorInterfaceType()
        {
            ActorProxyGenerator first = ActorCodeBuilder.GetOrCreateProxyGenerator(actorInterfaceType);
            ActorProxyGenerator second = ActorCodeBuilder.GetOrCreateProxyGenerator(actorInterfaceType);
            Assert.Same(first, second);
        }

        [Fact]
        public void RegistersKnownTypesForActorInterface()
        {
            _ = ActorCodeBuilder.GetOrCreateProxyGenerator(actorInterfaceType);

            Assert.True(ActorCodeBuilder.TryGetKnownTypes(actorInterfaceType.FullName, out InterfaceDetails details));
            Assert.Same(actorInterfaceType, details.ServiceInterfaceType);
        }

        [Fact]
        public void RegistersDerivedActorInterfaceAsKnownType()
        {
            _ = ActorCodeBuilder.GetOrCreateProxyGenerator(typeof(IDerivedProxyTestActor));

            Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(IDerivedProxyTestActor).FullName, out InterfaceDetails details));
            Assert.Same(typeof(IDerivedProxyTestActor), details.ServiceInterfaceType);
        }

        [Fact]
        public void RegistersBaseActorInterfaceAsKnownTypeForDerivedActorInterface()
        {
            _ = ActorCodeBuilder.GetOrCreateProxyGenerator(typeof(IDerivedProxyTestActor));

            Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(IBaseProxyTestActor).FullName, out InterfaceDetails baseDetails));
            Assert.Same(typeof(IBaseProxyTestActor), baseDetails.ServiceInterfaceType);
        }

        [Fact]
        public void RegistersEventDispatchersForActorEventsPublishedByActorInterface()
        {
            _ = ActorCodeBuilder.GetOrCreateProxyGenerator(typeof(IDerivedProxyTestActor));

            // RegisterSubscriber throws ArgumentException via GetAndEnsureEventId when the event dispatcher wasn't registered.
            // TryUnregisterSubscriber returns true only when it removes the subscription registered above.
            var actorId = fuzzy.ActorId();
            _ = ActorEventSubscriberManager.Instance.RegisterSubscriber(actorId, typeof(IProxyTestActorEvent), this);
            Assert.True(ActorEventSubscriberManager.Instance.TryUnregisterSubscriber(actorId, typeof(IProxyTestActorEvent), this, out _));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. GetOrCreateProxyGenerator doesn't validate actorInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorInterfaceTypeIsNull()
        {
            // The internal Dictionary<Type, ...> lookup throws ArgumentNullException with ParamName "key"
            // because the public method passes null through without a guard.
            var exception = Assert.Throws<ArgumentNullException>(() => ActorCodeBuilder.GetOrCreateProxyGenerator(null));
            Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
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
            bool found = ActorCodeBuilder.TryGetKnownTypes(fuzzy.Int32(), out InterfaceDetails interfaceDetails);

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
            Assert.Equal(interfaceId, interfaceDetails.Id);
            Assert.Contains(nameof(IKnownByIdActor.DoAsync), interfaceDetails.MethodNames.Keys);
            Assert.Contains(typeof(string), interfaceDetails.RequestKnownTypes);
            Assert.Contains(typeof(int), interfaceDetails.ResponseKnownTypes);
            Assert.NotEmpty(interfaceDetails.RequestWrappedKnownTypes);
            Assert.NotEmpty(interfaceDetails.ResponseWrappedKnownTypes);
        }

        public interface IKnownByIdActor : IActor
        {
            Task<int> DoAsync(string arg);
        }
    }

    public sealed class TryGetKnownTypes_String_InterfaceDetails : ActorCodeBuilderTest
    {
        [Fact]
        public void ReturnsFalseWhenInterfaceNameIsNotRegistered()
        {
            bool found = ActorCodeBuilder.TryGetKnownTypes(fuzzy.String(), out InterfaceDetails interfaceDetails);
            Assert.False(found);
            Assert.Null(interfaceDetails);
        }

        [Fact]
        public void ReturnsTrueWithDetailsForInterfaceNameRegisteredByGetOrCreateMethodDispatcher()
        {
            _ = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(IKnownByNameActor));
            string interfaceName = typeof(IKnownByNameActor).FullName;

            bool found = ActorCodeBuilder.TryGetKnownTypes(interfaceName, out InterfaceDetails interfaceDetails);

            Assert.True(found);
            Assert.Same(typeof(IKnownByNameActor), interfaceDetails.ServiceInterfaceType);
            Assert.Equal(-1985131835, interfaceDetails.Id); // CRC of "Microsoft.ServiceFabric.Actors.Remoting.V2.Builder.ActorCodeBuilderTest+TryGetKnownTypes_String_InterfaceDetails+IKnownByNameActor"
            Assert.Contains(nameof(IKnownByNameActor.DoAsync), interfaceDetails.MethodNames.Keys);
            Assert.Contains(typeof(string), interfaceDetails.RequestKnownTypes);
            Assert.Contains(typeof(int), interfaceDetails.ResponseKnownTypes);
            Assert.NotEmpty(interfaceDetails.RequestWrappedKnownTypes);
            Assert.NotEmpty(interfaceDetails.ResponseWrappedKnownTypes);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. TryGetKnownTypes doesn't validate interfaceName.
        public void ThrowsArgumentNullExceptionWhenInterfaceNameIsNull()
        {
            // The internal ConcurrentDictionary<string, int> lookup throws ArgumentNullException with ParamName "key"
            // because the internal method passes null through without a guard.
            string interfaceName = null;
            var exception = Assert.Throws<ArgumentNullException>(() => ActorCodeBuilder.TryGetKnownTypes(interfaceName, out _));
            Assert.Equal(nameof(interfaceName), exception.ParamName);
        }

        public interface IKnownByNameActor : IActor
        {
            Task<int> DoAsync(string arg);
        }
    }
}
