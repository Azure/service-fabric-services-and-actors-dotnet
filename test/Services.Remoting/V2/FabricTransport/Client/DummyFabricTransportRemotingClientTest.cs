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

    DummyFabricTransportRemotingClientTest() =>
        sut = new(serializersManager, fabricTransportClient);

    public sealed class RequestResponseAsync : DummyFabricTransportRemotingClientTest
    {
        readonly IServiceRemotingRequestMessage requestRequestMessage = Mock.Of<IServiceRemotingRequestMessage>(); // SUT parameter name

        [Fact]
        public async Task ThrowsArgumentException()
        {
            var actual = await Assert.ThrowsAsync<ArgumentException>(() => sut.RequestResponseAsync(requestRequestMessage));
            Assert.Equal(SR.Error_InvalidOperation, actual.Message);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. new-hiding RequestResponseAsync is unreachable via the base type consumers use.
        public async Task ThrowsArgumentExceptionWhenCalledViaBaseType()
        {
            // FabricTransportRemotingClientEventHandler stores the client as FabricTransportServiceRemotingClient,
            // so consumer calls bind to the base RequestResponseAsync (which performs real serialization/transport),
            // not the dummy's ArgumentException-throwing override. The `new` keyword should be `override`, but the
            // base method isn't virtual — so the dummy's hidden member is dead code from a consumer's perspective.
            FabricTransportServiceRemotingClient baseSut = sut;
            var actual = await Assert.ThrowsAsync<ArgumentException>(() => baseSut.RequestResponseAsync(requestRequestMessage));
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

        [Fact(Explicit = true)] // TODO: SUT bug. new-hiding SendOneWay is unreachable via the base type consumers use.
        public void ThrowsArgumentExceptionWhenCalledViaBaseType()
        {
            // FabricTransportRemotingClientEventHandler stores the client as FabricTransportServiceRemotingClient,
            // so consumer calls bind to the base SendOneWay (throw new NotImplementedException), not the dummy's
            // ArgumentException-throwing override. The `new` keyword should be `override`, but the base method isn't
            // virtual — so the dummy's hidden member is dead code from a consumer's perspective.
            FabricTransportServiceRemotingClient baseSut = sut;
            var actual = Assert.Throws<ArgumentException>(() => baseSut.SendOneWay(requestMessage));
            Assert.Equal(SR.Error_InvalidOperation, actual.Message);
        }
    }
}
