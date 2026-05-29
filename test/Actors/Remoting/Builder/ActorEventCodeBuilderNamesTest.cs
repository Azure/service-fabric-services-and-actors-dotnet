// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Builder;

public abstract class ActorEventCodeBuilderNamesTest
{
    readonly ActorEventCodeBuilderNames sut;

    // Constructor parameters
    readonly string prefix = fuzzy.String();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorEventCodeBuilderNamesTest() =>
        sut = new ActorEventCodeBuilderNames(prefix);

    public sealed class Constructor : ActorEventCodeBuilderNamesTest
    {
        new readonly ActorEventCodeBuilderNames sut = new();

        [Fact]
        public void PassesActorEventAsNamePrefixToBase()
        {
            Type interfaceType = fuzzy.Type();
            Assert.Equal($"{interfaceType.FullName}_.actorEvent.mt", sut.GetMethodBodyTypesAssemblyName(interfaceType));
        }
    }

    public sealed class Constructor_String : ActorEventCodeBuilderNamesTest
    {
        [Fact]
        public void InitializesBaseWithActorEventPrependedToPrefix()
        {
            Type interfaceType = fuzzy.Type();
            Assert.Equal($"{interfaceType.FullName}_.actorEvent{prefix}.mt", sut.GetMethodBodyTypesAssemblyName(interfaceType));
        }
    }

    public sealed class GetDataContractNamespace : ActorEventCodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsActorsUrn() =>
            Assert.Equal("urn:actors", sut.GetDataContractNamespace());
    }
}
