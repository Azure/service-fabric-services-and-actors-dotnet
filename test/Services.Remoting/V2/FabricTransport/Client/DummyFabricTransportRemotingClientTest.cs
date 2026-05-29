// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Threading.Tasks;
using Microsoft.ServiceFabric.FabricTransport.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class DummyFabricTransportRemotingClientTest
{
    readonly DummyFabricTransportRemotingClient sut;
    readonly ServiceRemotingMessageSerializersManager serializersManager = null;
    readonly FabricTransportClient fabricTransportClient = null;

    protected DummyFabricTransportRemotingClientTest() =>
        sut = new(serializersManager, fabricTransportClient);

    public sealed class RequestResponseAsync : DummyFabricTransportRemotingClientTest
    {
        readonly IServiceRemotingRequestMessage requestRequestMessage = Mock.Of<IServiceRemotingRequestMessage>();

        [Fact]
        public async Task ThrowsArgumentException()
        {
            var actual = await Assert.ThrowsAsync<ArgumentException>(() => sut.RequestResponseAsync(requestRequestMessage));
            Assert.Equal(SR.Error_InvalidOperation, actual.Message);
        }
    }

    public sealed class SendOneWay : DummyFabricTransportRemotingClientTest
    {
        readonly IServiceRemotingRequestMessage requestMessage = Mock.Of<IServiceRemotingRequestMessage>();

        [Fact]
        public void ThrowsArgumentException()
        {
            var actual = Assert.Throws<ArgumentException>(() => sut.SendOneWay(requestMessage));
            Assert.Equal(SR.Error_InvalidOperation, actual.Message);
        }
    }
}
