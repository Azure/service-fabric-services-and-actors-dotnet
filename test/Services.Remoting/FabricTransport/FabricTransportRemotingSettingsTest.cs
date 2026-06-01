// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.FabricTransport;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.FabricTransport;

public abstract class FabricTransportRemotingSettingsTest
{
    readonly FabricTransportSettings transportSettings = new();
    readonly FabricTransportRemotingSettings sut;

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    protected FabricTransportRemotingSettingsTest() => sut = new FabricTransportRemotingSettings(transportSettings);

    public sealed class ConnectTimeout : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            sut.ConnectTimeout = expected;
            Assert.Equal(expected, sut.ConnectTimeout);
            Assert.Equal(expected, transportSettings.ConnectTimeout);
        }
    }

    public sealed class Constructor : FabricTransportRemotingSettingsTest
    {
        new readonly FabricTransportRemotingSettings sut = new();

        [Fact]
        public void InitializesProperties()
        {
            Assert.Equal(V2.Constants.DefaultHeaderBufferSize, sut.HeaderBufferSize);
            Assert.Equal(V2.Constants.DefaultHeaderMaxBufferCount, sut.HeaderMaxBufferCount);
            Assert.False(sut.UseWrappedMessage);
        }
    }

    public sealed class Constructor_FabricTransportSettings : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void InitializesProperties()
        {
            Assert.Equal(V2.Constants.DefaultHeaderBufferSize, sut.HeaderBufferSize);
            Assert.Equal(V2.Constants.DefaultHeaderMaxBufferCount, sut.HeaderMaxBufferCount);
            Assert.False(sut.UseWrappedMessage);
        }

        [Fact]
        public void StoresGivenFabricTransportSettings() => Assert.Same(transportSettings, sut.GetInternalSettings());
    }

    public sealed class GetDefault : FabricTransportRemotingSettingsTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to FabricTransportSettings.GetDefault, which reads a config package via the Service Fabric runtime.
        public void IsTestabilityLimitedByFabricTransportRuntimeDependency() =>
            // GetDefault delegates to FabricTransportSettings.GetDefault, which loads a native config package through the
            // Service Fabric runtime. The runtime is not available in the unit test process, so this branch cannot be
            // exercised without SUT changes that make the underlying configuration source substitutable.
            throw new NotImplementedException();
    }

    public sealed class GetInternalSettings : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void ReturnsTransportSettingsCarryingDelegatedProperties()
        {
            TimeSpan operationTimeout = fuzzy.TimeSpan();
            TimeSpan keepAliveTimeout = fuzzy.TimeSpan();
            TimeSpan connectTimeout = fuzzy.TimeSpan();
            long maxMessageSize = fuzzy.Int64();
            long maxQueueSize = fuzzy.Int64();
            long maxConcurrentCalls = fuzzy.Int64();
            var securityCredentials = new WindowsCredentials();
            sut.OperationTimeout = operationTimeout;
            sut.KeepAliveTimeout = keepAliveTimeout;
            sut.ConnectTimeout = connectTimeout;
            sut.MaxMessageSize = maxMessageSize;
            sut.MaxQueueSize = maxQueueSize;
            sut.MaxConcurrentCalls = maxConcurrentCalls;
            sut.SecurityCredentials = securityCredentials;

            FabricTransportSettings actual = sut.GetInternalSettings();

            Assert.Equal(operationTimeout, actual.OperationTimeout);
            Assert.Equal(keepAliveTimeout, actual.KeepAliveTimeout);
            Assert.Equal(connectTimeout, actual.ConnectTimeout);
            Assert.Equal(maxMessageSize, actual.MaxMessageSize);
            Assert.Equal(maxQueueSize, actual.MaxQueueSize);
            Assert.Equal(maxConcurrentCalls, actual.MaxConcurrentCalls);
            Assert.Same(securityCredentials, actual.SecurityCredentials);
        }
    }

    public sealed class HeaderBufferSize : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            int expected = fuzzy.Int32();
            sut.HeaderBufferSize = expected;
            Assert.Equal(expected, sut.HeaderBufferSize);
        }
    }

    public sealed class HeaderMaxBufferCount : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            int expected = fuzzy.Int32();
            sut.HeaderMaxBufferCount = expected;
            Assert.Equal(expected, sut.HeaderMaxBufferCount);
        }
    }

    public sealed class KeepAliveTimeout : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            sut.KeepAliveTimeout = expected;
            Assert.Equal(expected, sut.KeepAliveTimeout);
            Assert.Equal(expected, transportSettings.KeepAliveTimeout);
        }
    }

    public sealed class LoadFrom : FabricTransportRemotingSettingsTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to FabricTransportSettings.LoadFrom, which reads a config package via the Service Fabric runtime.
        public void IsTestabilityLimitedByFabricTransportRuntimeDependency() =>
            // LoadFrom delegates to FabricTransportSettings.LoadFrom, which resolves a named config package through the
            // Service Fabric runtime. The runtime is not available in the unit test process, so this branch cannot be
            // exercised without SUT changes that make the underlying configuration source substitutable.
            throw new NotImplementedException();
    }

    public sealed class MaxConcurrentCalls : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxConcurrentCalls = expected;
            Assert.Equal(expected, sut.MaxConcurrentCalls);
            Assert.Equal(expected, transportSettings.MaxConcurrentCalls);
        }
    }

    public sealed class MaxMessageSize : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxMessageSize = expected;
            Assert.Equal(expected, sut.MaxMessageSize);
            Assert.Equal(expected, transportSettings.MaxMessageSize);
        }
    }

    public sealed class MaxQueueSize : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxQueueSize = expected;
            Assert.Equal(expected, sut.MaxQueueSize);
            Assert.Equal(expected, transportSettings.MaxQueueSize);
        }
    }

    public sealed class OperationTimeout : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            sut.OperationTimeout = expected;
            Assert.Equal(expected, sut.OperationTimeout);
            Assert.Equal(expected, transportSettings.OperationTimeout);
        }
    }

    public sealed class SecurityCredentials : FabricTransportRemotingSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            var expected = new WindowsCredentials();
            sut.SecurityCredentials = expected;
            Assert.Same(expected, sut.SecurityCredentials);
            Assert.Same(expected, transportSettings.SecurityCredentials);
        }
    }

    public sealed class TryLoadFrom : FabricTransportRemotingSettingsTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to FabricTransportSettings.TryLoadFrom, which reads a config package via the Service Fabric runtime.
        public void IsTestabilityLimitedByFabricTransportRuntimeDependency() =>
            // TryLoadFrom delegates to FabricTransportSettings.TryLoadFrom, which resolves a named config package through
            // the Service Fabric runtime. The runtime is not available in the unit test process, so this branch cannot
            // be exercised without SUT changes that make the underlying configuration source substitutable.
            throw new NotImplementedException();
    }

    public sealed class UseWrappedMessage : FabricTransportRemotingSettingsTest
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void IsSetToGivenValue(bool expected)
        {
            sut.UseWrappedMessage = expected;
            Assert.Equal(expected, sut.UseWrappedMessage);
        }
    }
}
