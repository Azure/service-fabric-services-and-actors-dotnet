// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;

public abstract class FabricTransportRemotingListenerSettingsTest
{
    readonly FabricTransportRemotingListenerSettings sut = new FabricTransportRemotingListenerSettings();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class Constructor : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void InitializesProperties()
        {
            Assert.Equal("ServiceEndpoint", sut.EndpointResourceName);
            Assert.Equal(TimeSpan.FromMinutes(5), sut.OperationTimeout);
            Assert.Equal(TimeSpan.Zero, sut.KeepAliveTimeout);
            Assert.Equal(4 * 1024 * 1024, sut.MaxMessageSize);
            Assert.Equal(10000, sut.MaxQueueSize);
            Assert.Equal(0, sut.MaxConcurrentCalls);
            Assert.Equal(1024, sut.HeaderBufferSize);
            Assert.Equal(1000, sut.HeaderMaxBufferCount);
            Assert.Equal(CredentialType.None, sut.SecurityCredentials.CredentialType);
            Assert.False(sut.UseWrappedMessage);
            Assert.Equal(ExceptionSerializer.DefaultRemotingExceptionDepth, sut.RemotingExceptionDepth);
        }
    }

    public sealed class DefaultEndpointResourceName : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsValueExposedByFabricTransportListenerSettings() =>
            Assert.Equal(
                FabricTransportListenerSettings.DefaultEndpointResourceName,
                FabricTransportRemotingListenerSettings.DefaultEndpointResourceName);
    }

    public sealed class EndpointResourceName : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            string expected = fuzzy.String();
            sut.EndpointResourceName = expected;
            Assert.Equal(expected, sut.EndpointResourceName);
        }
    }

    public sealed class GetDefault : FabricTransportRemotingListenerSettingsTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to FabricTransportListenerSettings.GetDefault, which reads a config package via the Service Fabric runtime.
        public void IsTestabilityLimitedByFabricTransportRuntimeDependency() => throw new NotImplementedException();
    }

    public sealed class GetInternalSettings : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void ReturnsListenerSettingsCarryingDelegatedProperties()
        {
            string endpointResourceName = fuzzy.String();
            TimeSpan operationTimeout = fuzzy.TimeSpan();
            TimeSpan keepAliveTimeout = fuzzy.TimeSpan();
            long maxMessageSize = fuzzy.Int64();
            long maxQueueSize = fuzzy.Int64();
            long maxConcurrentCalls = fuzzy.Int64();
            var securityCredentials = new WindowsCredentials();
            sut.EndpointResourceName = endpointResourceName;
            sut.OperationTimeout = operationTimeout;
            sut.KeepAliveTimeout = keepAliveTimeout;
            sut.MaxMessageSize = maxMessageSize;
            sut.MaxQueueSize = maxQueueSize;
            sut.MaxConcurrentCalls = maxConcurrentCalls;
            sut.SecurityCredentials = securityCredentials;

            FabricTransportListenerSettings actual = sut.GetInternalSettings();

            Assert.Equal(endpointResourceName, actual.EndpointResourceName);
            Assert.Equal(operationTimeout, actual.OperationTimeout);
            Assert.Equal(keepAliveTimeout, actual.KeepAliveTimeout);
            Assert.Equal(maxMessageSize, actual.MaxMessageSize);
            Assert.Equal(maxQueueSize, actual.MaxQueueSize);
            Assert.Equal(maxConcurrentCalls, actual.MaxConcurrentCalls);
            Assert.Same(securityCredentials, actual.SecurityCredentials);
        }
    }

    public sealed class HeaderBufferSize : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            int expected = fuzzy.Int32();
            sut.HeaderBufferSize = expected;
            Assert.Equal(expected, sut.HeaderBufferSize);
        }
    }

    public sealed class HeaderMaxBufferCount : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            int expected = fuzzy.Int32();
            sut.HeaderMaxBufferCount = expected;
            Assert.Equal(expected, sut.HeaderMaxBufferCount);
        }
    }

    public sealed class KeepAliveTimeout : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            sut.KeepAliveTimeout = expected;
            Assert.Equal(expected, sut.KeepAliveTimeout);
        }
    }

    public sealed class LoadFrom : FabricTransportRemotingListenerSettingsTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to FabricTransportListenerSettings.LoadFrom, which reads a config package via the Service Fabric runtime.
        public void IsTestabilityLimitedByFabricTransportRuntimeDependency() => throw new NotImplementedException();
    }

    public sealed class MaxConcurrentCalls : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxConcurrentCalls = expected;
            Assert.Equal(expected, sut.MaxConcurrentCalls);
        }
    }

    public sealed class MaxMessageSize : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxMessageSize = expected;
            Assert.Equal(expected, sut.MaxMessageSize);
        }
    }

    public sealed class MaxQueueSize : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            long expected = fuzzy.Int64();
            sut.MaxQueueSize = expected;
            Assert.Equal(expected, sut.MaxQueueSize);
        }
    }

    public sealed class OperationTimeout : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            TimeSpan expected = fuzzy.TimeSpan();
            sut.OperationTimeout = expected;
            Assert.Equal(expected, sut.OperationTimeout);
        }
    }

    public sealed class RemotingExceptionDepth : FabricTransportRemotingListenerSettingsTest
    {
        new readonly IExceptionSerializerSettings sut;

        public RemotingExceptionDepth() => sut = base.sut;

        [Fact]
        public void IsSetToGivenPositiveValue()
        {
            int expected = fuzzy.Int32().Minimum(1);
            base.sut.RemotingExceptionDepth = expected;
            Assert.Equal(expected, sut.RemotingExceptionDepth);
        }

        [Fact]
        public void IsSetToMaxValueWhenValueIsZero()
        {
            base.sut.RemotingExceptionDepth = 0;
            Assert.Equal(int.MaxValue, sut.RemotingExceptionDepth);
        }

        [Fact]
        public void IsSetToMaxValueWhenValueIsNegative()
        {
            base.sut.RemotingExceptionDepth = -fuzzy.Int32().Minimum(1);
            Assert.Equal(int.MaxValue, sut.RemotingExceptionDepth);
        }
    }

    public sealed class SecurityCredentials : FabricTransportRemotingListenerSettingsTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            var expected = new WindowsCredentials();
            sut.SecurityCredentials = expected;
            Assert.Same(expected, sut.SecurityCredentials);
        }
    }

    public sealed class TryLoadFrom : FabricTransportRemotingListenerSettingsTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to FabricTransportListenerSettings.TryLoadFrom, which reads a config package via the Service Fabric runtime.
        public void IsTestabilityLimitedByFabricTransportRuntimeDependency() => throw new NotImplementedException();
    }

    public sealed class UseWrappedMessage : FabricTransportRemotingListenerSettingsTest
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
