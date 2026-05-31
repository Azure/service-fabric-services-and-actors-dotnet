// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Remoting;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Wcf;

public abstract class WcfActorRemotingProviderAttributeTest
{
    readonly WcfActorRemotingProviderAttribute sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class CloseTimeoutInMilliSeconds : WcfActorRemotingProviderAttributeTest
    {
        [Fact]
        public void SetsValue()
        {
            long expected = fuzzy.Int64();
            sut.CloseTimeoutInMilliSeconds = expected;
            Assert.Equal(expected, sut.CloseTimeoutInMilliSeconds);
        }
    }

    public sealed class CreateServiceRemotingClientFactory : WcfActorRemotingProviderAttributeTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor of WcfActorRemotingClientFactory opens a WCF channel factory.
        public void CreatesWcfActorRemotingClientFactory() =>
            throw new NotImplementedException();
    }

    public sealed class CreateServiceRemotingListeners : WcfActorRemotingProviderAttributeTest
    {
        [Fact]
        public void ReturnsDictionaryWithDefaultV2Listener()
        {
            Dictionary<string, Func<ActorService, IServiceRemotingListener>> actual = sut.CreateServiceRemotingListeners();

            string key = Assert.Single(actual.Keys);
            Assert.Equal(ServiceRemotingProviderAttribute.DefaultV2listenerName, key);
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Listener factory constructs WcfActorServiceRemotingListener that opens WCF endpoints.
        public void DefaultV2ListenerFactoryCreatesWcfActorServiceRemotingListener() =>
            throw new NotImplementedException();
    }

    public sealed class MaxMessageSize : WcfActorRemotingProviderAttributeTest
    {
        [Fact]
        public void SetsValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxMessageSize = expected;
            Assert.Equal(expected, sut.MaxMessageSize);
        }
    }

    public sealed class OpenTimeoutInMilliSeconds : WcfActorRemotingProviderAttributeTest
    {
        [Fact]
        public void SetsValue()
        {
            long expected = fuzzy.Int64();
            sut.OpenTimeoutInMilliSeconds = expected;
            Assert.Equal(expected, sut.OpenTimeoutInMilliSeconds);
        }
    }
}
