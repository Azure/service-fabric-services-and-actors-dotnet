// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Builder;

public abstract class ActorCodeBuilderNamesTest
{
    readonly ActorCodeBuilderNames sut;

    // Constructor parameters
    readonly string prefix = fuzzy.String();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorCodeBuilderNamesTest() =>
        sut = new ActorCodeBuilderNames(prefix);

    public sealed class Constructor : ActorCodeBuilderNamesTest
    {
        new readonly ActorCodeBuilderNames sut = new();

        [Fact]
        public void PassesActorAsNamePrefixToBase()
        {
            Type interfaceType = fuzzy.Type();
            Assert.Equal($"{interfaceType.FullName}_.actor.mt", sut.GetMethodBodyTypesAssemblyName(interfaceType));
        }
    }

    public sealed class Constructor_String : ActorCodeBuilderNamesTest
    {
        [Fact]
        public void InitializesBaseWithActorPrependedToPrefix()
        {
            Type interfaceType = fuzzy.Type();
            Assert.Equal($"{interfaceType.FullName}_.actor{prefix}.mt", sut.GetMethodBodyTypesAssemblyName(interfaceType));
        }
    }

    public sealed class GetDataContractNamespace : ActorCodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsActorsUrn() =>
            Assert.Equal("urn:actors", sut.GetDataContractNamespace());
    }
}
