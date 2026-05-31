// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Xunit;

namespace Microsoft.ServiceFabric.Services
{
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
                Assert.IsType<NoneSecurityCredentials>(sut.SecurityCredentials);
                Assert.False(sut.UseWrappedMessage);
                Assert.Equal(ExceptionSerializer.DefaultRemotingExceptionDepth, sut.RemotingExceptionDepth);
            }

            [Fact]
            public void ImplementsIExceptionSerializerSettings() =>
                Assert.IsAssignableFrom<IExceptionSerializerSettings>(sut);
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
            [Fact]
            public void IsSetToGivenPositiveValue()
            {
                int expected = fuzzy.Int32().Minimum(1);
                sut.RemotingExceptionDepth = expected;
                Assert.Equal(expected, sut.RemotingExceptionDepth);
            }

            [Fact]
            public void IsSetToMaxValueWhenValueIsZero()
            {
                sut.RemotingExceptionDepth = 0;
                Assert.Equal(int.MaxValue, sut.RemotingExceptionDepth);
            }

            [Fact]
            public void IsSetToMaxValueWhenValueIsNegative()
            {
                sut.RemotingExceptionDepth = -fuzzy.Int32().Minimum(1);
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
}
