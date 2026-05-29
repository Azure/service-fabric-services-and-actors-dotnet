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
    readonly ActorCodeBuilderNames sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class Constructor : ActorCodeBuilderNamesTest
    {
        [Fact]
        public void InitializesBaseWithActorNamePrefix()
        {
            Type interfaceType = fuzzy.Type();
            Assert.Equal($"{interfaceType.FullName}_.actor.mt", sut.GetMethodBodyTypesAssemblyName(interfaceType));
        }
    }

    public sealed class Constructor_String : ActorCodeBuilderNamesTest
    {
        readonly string prefix = fuzzy.String();
        new readonly ActorCodeBuilderNames sut;

        public Constructor_String() =>
            sut = new ActorCodeBuilderNames(prefix);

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
