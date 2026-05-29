// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Threading.Tasks;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class DummyFabricTransportRemotingClientTest
{
    readonly DummyFabricTransportRemotingClient sut = new(null, null);

    public sealed class RequestResponseAsync : DummyFabricTransportRemotingClientTest
    {
        readonly IServiceRemotingRequestMessage requestRequestMessage = Mock.Of<IServiceRemotingRequestMessage>();

        [Fact]
        public async Task ThrowsArgumentExceptionWithInvalidClientMessage()
        {
            var actual = await Assert.ThrowsAsync<ArgumentException>(() => sut.RequestResponseAsync(requestRequestMessage));
            Assert.Equal(SR.Error_InvalidOperation, actual.Message);
        }
    }

    public sealed class SendOneWay : DummyFabricTransportRemotingClientTest
    {
        readonly IServiceRemotingRequestMessage requestMessage = Mock.Of<IServiceRemotingRequestMessage>();

        [Fact]
        public void ThrowsArgumentExceptionWithInvalidClientMessage()
        {
            var actual = Assert.Throws<ArgumentException>(() => sut.SendOneWay(requestMessage));
            Assert.Equal(SR.Error_InvalidOperation, actual.Message);
        }
    }
}
