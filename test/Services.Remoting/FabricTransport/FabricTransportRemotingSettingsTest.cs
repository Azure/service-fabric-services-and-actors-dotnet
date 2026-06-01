// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.FabricTransport;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.FabricTransport;

public abstract class FabricTransportRemotingSettingsTest
{
    readonly FabricTransportRemotingSettings sut;

    // Constructor parameters
    readonly FabricTransportSettings transportSettings = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportRemotingSettingsTest() => sut = new FabricTransportRemotingSettings(transportSettings);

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

        [Fact]
        public void ReadsValueFromInnerSettings()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            transportSettings.ConnectTimeout = expected;
            Assert.Equal(expected, sut.ConnectTimeout);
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

        [Fact]
        public void InitializesFabricTransportSettings() => Assert.NotNull(sut.GetInternalSettings());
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

        [Fact]
        public void ReadsValueFromInnerSettings()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            transportSettings.KeepAliveTimeout = expected;
            Assert.Equal(expected, sut.KeepAliveTimeout);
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

        [Fact]
        public void ReadsValueFromInnerSettings()
        {
            long expected = fuzzy.Int64();
            transportSettings.MaxConcurrentCalls = expected;
            Assert.Equal(expected, sut.MaxConcurrentCalls);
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

        [Fact]
        public void ReadsValueFromInnerSettings()
        {
            long expected = fuzzy.Int64();
            transportSettings.MaxMessageSize = expected;
            Assert.Equal(expected, sut.MaxMessageSize);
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

        [Fact]
        public void ReadsValueFromInnerSettings()
        {
            long expected = fuzzy.Int64();
            transportSettings.MaxQueueSize = expected;
            Assert.Equal(expected, sut.MaxQueueSize);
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

        [Fact]
        public void ReadsValueFromInnerSettings()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            transportSettings.OperationTimeout = expected;
            Assert.Equal(expected, sut.OperationTimeout);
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

        [Fact]
        public void ReadsValueFromInnerSettings()
        {
            var expected = new WindowsCredentials();
            transportSettings.SecurityCredentials = expected;
            Assert.Same(expected, sut.SecurityCredentials);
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
