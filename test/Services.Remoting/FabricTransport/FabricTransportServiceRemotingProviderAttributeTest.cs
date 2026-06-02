// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.FabricTransport;

public abstract class FabricTransportServiceRemotingProviderAttributeTest
{
    readonly FabricTransportServiceRemotingProviderAttribute sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class ConnectTimeoutInMilliseconds : FabricTransportServiceRemotingProviderAttributeTest
    {
        [Fact]
        public void IsZeroByDefault() => Assert.Equal(0, sut.ConnectTimeoutInMilliseconds);

        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.ConnectTimeoutInMilliseconds = expected;
            Assert.Equal(expected, sut.ConnectTimeoutInMilliseconds);
        }
    }

    public sealed class CreateServiceRemotingClientFactoryV2 : FabricTransportServiceRemotingProviderAttributeTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to FabricTransportRemotingSettings.GetDefault, which reads a config package via the Service Fabric runtime.
        public void IsTestabilityLimitedByFabricTransportRuntimeDependency() =>
            // CreateServiceRemotingClientFactoryV2 begins by calling FabricTransportRemotingSettings.GetDefault, which
            // loads a native config package through the Service Fabric runtime. The runtime is not available in the unit
            // test process, so this method cannot be exercised without SUT changes that make the underlying configuration
            // source substitutable.
            throw new NotImplementedException();
    }

    public sealed class CreateServiceRemotingListeners : FabricTransportServiceRemotingProviderAttributeTest
    {
        [Fact]
        public void ReturnsWrappedMessageListenerByDefault()
        {
            Dictionary<string, Func<ServiceContext, IService, IServiceRemotingListener>> listeners = sut.CreateServiceRemotingListeners();

            Assert.Single(listeners);
            Assert.Contains(ServiceRemotingProviderAttribute.DefaultWrappedMessageStackListenerName, listeners);
        }

        [Fact]
        public void ReturnsV2ListenerWhenRemotingListenerVersionIsV2()
        {
            sut.RemotingListenerVersion = RemotingListenerVersion.V2;

            Dictionary<string, Func<ServiceContext, IService, IServiceRemotingListener>> listeners = sut.CreateServiceRemotingListeners();

            Assert.Single(listeners);
            Assert.Contains(ServiceRemotingProviderAttribute.DefaultV2listenerName, listeners);
        }

        [Fact]
        public void ReturnsBothListenersWhenRemotingListenerVersionHasBothFlags()
        {
            sut.RemotingListenerVersion = RemotingListenerVersion.V2 | RemotingListenerVersion.V2_1;

            Dictionary<string, Func<ServiceContext, IService, IServiceRemotingListener>> listeners = sut.CreateServiceRemotingListeners();

            Assert.Equal(
                new[] { ServiceRemotingProviderAttribute.DefaultV2listenerName, ServiceRemotingProviderAttribute.DefaultWrappedMessageStackListenerName },
                listeners.Keys);
        }

        [Fact]
        public void ReturnsEmptyDictionaryWhenRemotingListenerVersionHasNeitherFlag()
        {
            sut.RemotingListenerVersion = 0;

            Dictionary<string, Func<ServiceContext, IService, IServiceRemotingListener>> listeners = sut.CreateServiceRemotingListeners();

            Assert.Empty(listeners);
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Listener factories delegate to FabricTransportRemotingListenerSettings.GetDefault, which reads a config package via the Service Fabric runtime.
        public void ListenerFactoriesAreTestabilityLimitedByFabricTransportRuntimeDependency() =>
            // The listener factory delegates invoke GetListenerSettings, which calls
            // FabricTransportRemotingListenerSettings.GetDefault and loads a native config package through the Service
            // Fabric runtime. The runtime is not available in the unit test process, so the factory delegates cannot be
            // exercised without SUT changes that make the underlying configuration source substitutable.
            throw new NotImplementedException();
    }

    public sealed class KeepAliveTimeoutInSeconds : FabricTransportServiceRemotingProviderAttributeTest
    {
        [Fact]
        public void IsZeroByDefault() => Assert.Equal(0, sut.KeepAliveTimeoutInSeconds);

        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.KeepAliveTimeoutInSeconds = expected;
            Assert.Equal(expected, sut.KeepAliveTimeoutInSeconds);
        }
    }

    public sealed class MaxMessageSize : FabricTransportServiceRemotingProviderAttributeTest
    {
        [Fact]
        public void IsZeroByDefault() => Assert.Equal(0, sut.MaxMessageSize);

        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxMessageSize = expected;
            Assert.Equal(expected, sut.MaxMessageSize);
        }
    }

    public sealed class OperationTimeoutInSeconds : FabricTransportServiceRemotingProviderAttributeTest
    {
        [Fact]
        public void IsZeroByDefault() => Assert.Equal(0, sut.OperationTimeoutInSeconds);

        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.OperationTimeoutInSeconds = expected;
            Assert.Equal(expected, sut.OperationTimeoutInSeconds);
        }
    }
}
