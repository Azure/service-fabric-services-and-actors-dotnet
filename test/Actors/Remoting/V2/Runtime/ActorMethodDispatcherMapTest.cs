// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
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
        public void ThrowsKeyNotFoundExceptionWhenInterfaceIdIsNotRegistered()
        {
            int unknown = interfaceId + fuzzy.Int32().Between(1, int.MaxValue / 2);

            var actual = Assert.Throws<KeyNotFoundException>(() => sut.GetDispatcher(unknown, methodId));

            Assert.Contains(unknown.ToString(CultureInfo.CurrentCulture), actual.Message);
        }
    }
}
