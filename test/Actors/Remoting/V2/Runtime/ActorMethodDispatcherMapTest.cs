// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;
using Microsoft.ServiceFabric.Actors.Runtime;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;

public abstract class ActorMethodDispatcherMapTest
{
    readonly ActorMethodDispatcherMap sut;

    // Constructor parameters
    readonly ActorTypeInformation actorTypeInformation = ActorTypeInformation.Get(typeof(TestActor));

    readonly ActorMethodDispatcherBase dispatcher = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(ITestActor));

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorMethodDispatcherMapTest() =>
        sut = new ActorMethodDispatcherMap(actorTypeInformation);

    public sealed class Constructor : ActorMethodDispatcherMapTest
    {
        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate actorTypeInformation.
        public void ThrowsArgumentNullExceptionWhenActorTypeInformationIsNull()
        {
            // The constructor dereferences actorTypeInformation.InterfaceTypes without a null guard,
            // surfacing the defect as a NullReferenceException instead of ArgumentNullException.
            var exception = Assert.Throws<ArgumentNullException>(() => new ActorMethodDispatcherMap(null));
            Assert.Equal(nameof(actorTypeInformation), exception.ParamName);
        }
    }

    public sealed class GetDispatcher : ActorMethodDispatcherMapTest
    {
        // Method parameters
        readonly int interfaceId;
        readonly int methodId = fuzzy.Int32();

        public GetDispatcher() =>
            interfaceId = dispatcher.InterfaceId;

        [Fact]
        public void ReturnsDispatcherRegisteredForGivenInterfaceId() =>
            Assert.Same(dispatcher, sut.GetDispatcher(interfaceId, methodId));

        [Fact]
        public void ReturnsDispatcherForEachInterfaceImplementedByActor()
        {
            var multiSut = new ActorMethodDispatcherMap(ActorTypeInformation.Get(typeof(MultiInterfaceActor)));
            ActorMethodDispatcherBase first = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(ITestActorFirst));
            ActorMethodDispatcherBase second = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(ITestActorSecond));

            Assert.Same(first, multiSut.GetDispatcher(first.InterfaceId, methodId));
            Assert.Same(second, multiSut.GetDispatcher(second.InterfaceId, methodId));
        }

        [Fact]
        public void ThrowsKeyNotFoundExceptionWhenInterfaceIdIsNotRegistered()
        {
            int unknown = interfaceId + fuzzy.SByte().Between(1, 5);

            var actual = Assert.Throws<KeyNotFoundException>(() => sut.GetDispatcher(unknown, methodId));

            Assert.Contains(unknown.ToString(CultureInfo.CurrentCulture), actual.Message);
        }

        interface ITestActorFirst : IActor
        {
            Task FirstMethod();
        }

        interface ITestActorSecond : IActor
        {
            Task SecondMethod();
        }

        [ActorService(Name = nameof(MultiInterfaceActor))]
        sealed class MultiInterfaceActor(ActorService actorService, ActorId actorId)
            : Actor(actorService, actorId), ITestActorFirst, ITestActorSecond
        {
            Task ITestActorFirst.FirstMethod() => throw new NotImplementedException();

            Task ITestActorSecond.SecondMethod() => throw new NotImplementedException();
        }
    }
}
