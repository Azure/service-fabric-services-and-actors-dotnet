// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2;

public abstract class ActorRemotingDispatchHeadersTest
{
    readonly ActorRemotingDispatchHeaders sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class ActorId : ActorRemotingDispatchHeadersTest
    {
        [Fact]
        public void IsInitiallyNull() =>
            Assert.Null(sut.ActorId);

        [Fact]
        public void GetReturnsValueAssigned()
        {
            Actors.ActorId value = fuzzy.ActorId();
            sut.ActorId = value;
            Assert.Same(value, sut.ActorId);
        }
    }

    public sealed class ActorInterfaceName : ActorRemotingDispatchHeadersTest
    {
        [Fact]
        public void IsInitiallyNull() =>
            Assert.Null(sut.ActorInterfaceName);

        [Fact]
        public void GetReturnsValueAssigned()
        {
            string value = fuzzy.String();
            sut.ActorInterfaceName = value;
            Assert.Same(value, sut.ActorInterfaceName);
        }
    }

    public sealed class CallContext : ActorRemotingDispatchHeadersTest
    {
        [Fact]
        public void IsInitiallyNull() =>
            Assert.Null(sut.CallContext);

        [Fact]
        public void GetReturnsValueAssigned()
        {
            string value = fuzzy.String();
            sut.CallContext = value;
            Assert.Same(value, sut.CallContext);
        }
    }

    public sealed class Constructor : ActorRemotingDispatchHeadersTest
    {
        [Fact]
        public void DerivesFromServiceRemotingDispatchHeaders() =>
            Assert.IsAssignableFrom<ServiceRemotingDispatchHeaders>(sut);
    }

    public sealed class MethodName : ActorRemotingDispatchHeadersTest
    {
        [Fact]
        public void IsInitiallyNull() =>
            Assert.Null(sut.MethodName);

        [Fact]
        public void GetReturnsValueAssigned()
        {
            string value = fuzzy.String();
            sut.MethodName = value;
            Assert.Same(value, sut.MethodName);
        }
    }

    public sealed class ServiceInterfaceName : ActorRemotingDispatchHeadersTest
    {
        [Fact]
        public void IsInitiallyNull() =>
            Assert.Null(sut.ServiceInterfaceName);

        [Fact]
        public void GetReturnsValueAssigned()
        {
            string value = fuzzy.String();
            sut.ServiceInterfaceName = value;
            Assert.Same(value, sut.ServiceInterfaceName);
        }
    }
}
