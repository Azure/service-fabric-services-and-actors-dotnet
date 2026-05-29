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
using ClientVersion = Microsoft.ServiceFabric.Services.Remoting.RemotingClientVersion;
using ListenerVersion = Microsoft.ServiceFabric.Services.Remoting.RemotingListenerVersion;

namespace Microsoft.ServiceFabric.Actors.Remoting.FabricTransport;

public abstract class FabricTransportActorRemotingProviderAttributeTest
{
    readonly FabricTransportActorRemotingProviderAttribute sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class ConnectTimeoutInMilliseconds : FabricTransportActorRemotingProviderAttributeTest
    {
        [Fact]
        public void SetsValue()
        {
            long expected = fuzzy.Int64();
            sut.ConnectTimeoutInMilliseconds = expected;
            Assert.Equal(expected, sut.ConnectTimeoutInMilliseconds);
        }
    }

    public sealed class Constructor : FabricTransportActorRemotingProviderAttributeTest
    {
        [Fact]
        public void InitializesRemotingVersionsToV2()
        {
            Assert.Equal(ClientVersion.V2, sut.RemotingClientVersion);
            Assert.Equal(ListenerVersion.V2, sut.RemotingListenerVersion);
        }
    }

    public sealed class CreateServiceRemotingClientFactory : FabricTransportActorRemotingProviderAttributeTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor of FabricTransportActorRemotingClientFactory opens Fabric transport.
        public void CreatesFabricTransportActorRemotingClientFactory() =>
            throw new NotImplementedException();
    }

    public sealed class CreateServiceRemotingListeners : FabricTransportActorRemotingProviderAttributeTest
    {
        [Fact]
        public void ReturnsDictionaryWithDefaultV2ListenerWhenRemotingListenerVersionIsV2()
        {
            // sut.RemotingListenerVersion is V2 by default
            Dictionary<string, Func<ActorService, IServiceRemotingListener>> actual = sut.CreateServiceRemotingListeners();

            string key = Assert.Single(actual.Keys);
            Assert.Equal(ServiceRemotingProviderAttribute.DefaultV2listenerName, key);
        }

        [Fact]
        public void ReturnsDictionaryWithDefaultWrappedMessageStackListenerWhenRemotingListenerVersionIsV2_1()
        {
            sut.RemotingListenerVersion = ListenerVersion.V2_1;

            Dictionary<string, Func<ActorService, IServiceRemotingListener>> actual = sut.CreateServiceRemotingListeners();

            string key = Assert.Single(actual.Keys);
            Assert.Equal(ServiceRemotingProviderAttribute.DefaultWrappedMessageStackListenerName, key);
        }

        [Fact]
        public void ReturnsEmptyDictionaryWhenRemotingListenerVersionHasNoFlags()
        {
            sut.RemotingListenerVersion = default;

            Dictionary<string, Func<ActorService, IServiceRemotingListener>> actual = sut.CreateServiceRemotingListeners();

            Assert.Empty(actual);
        }

        [Fact]
        public void ReturnsDictionaryWithBothListenersWhenRemotingListenerVersionHasBothFlags()
        {
            sut.RemotingListenerVersion = ListenerVersion.V2 | ListenerVersion.V2_1;

            Dictionary<string, Func<ActorService, IServiceRemotingListener>> actual = sut.CreateServiceRemotingListeners();

            Assert.Equal(2, actual.Count);
            Assert.Contains(ServiceRemotingProviderAttribute.DefaultV2listenerName, actual.Keys);
            Assert.Contains(ServiceRemotingProviderAttribute.DefaultWrappedMessageStackListenerName, actual.Keys);
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Listener factory constructs FabricTransportActorServiceRemotingListener that opens Fabric transport.
        public void DefaultV2ListenerFactoryCreatesFabricTransportActorServiceRemotingListener() =>
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Listener factory constructs FabricTransportActorServiceRemotingListener that opens Fabric transport.
        public void DefaultWrappedMessageStackListenerFactoryCreatesFabricTransportActorServiceRemotingListenerWithWrappedMessage() =>
            throw new NotImplementedException();
    }

    public sealed class KeepAliveTimeoutInSeconds : FabricTransportActorRemotingProviderAttributeTest
    {
        [Fact]
        public void SetsValue()
        {
            long expected = fuzzy.Int64();
            sut.KeepAliveTimeoutInSeconds = expected;
            Assert.Equal(expected, sut.KeepAliveTimeoutInSeconds);
        }
    }

    public sealed class MaxMessageSize : FabricTransportActorRemotingProviderAttributeTest
    {
        [Fact]
        public void SetsValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxMessageSize = expected;
            Assert.Equal(expected, sut.MaxMessageSize);
        }
    }

    public sealed class OperationTimeoutInSeconds : FabricTransportActorRemotingProviderAttributeTest
    {
        [Fact]
        public void SetsValue()
        {
            long expected = fuzzy.Int64();
            sut.OperationTimeoutInSeconds = expected;
            Assert.Equal(expected, sut.OperationTimeoutInSeconds);
        }
    }
}
