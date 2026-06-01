// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using System.Linq;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.FabricTransport.Client;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class FabricTransportServiceRemotingClientTest
{
    readonly FabricTransportServiceRemotingClient sut;

    // Constructor parameters
    readonly ServiceRemotingMessageSerializersManager serializersManager = null;
    readonly FabricTransportClient fabricTransportClient = null;
    readonly FabricTransportRemotingClientEventHandler remotingHandler = new();
    readonly ExceptionDeserializer exceptionDeserializer = new(Enumerable.Empty<IExceptionConvertor>());

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportServiceRemotingClientTest() =>
        sut = new(serializersManager, fabricTransportClient, remotingHandler, exceptionDeserializer);

    public sealed class Abort : FabricTransportServiceRemotingClientTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportClient cannot be constructed in tests.
        public void SetsIsValidToFalseAndAbortsTransportClient()
        {
            // FabricTransportClient is internal and sealed with no virtual surface, so a test double cannot intercept
            // the Abort() call the SUT delegates to. Verifying IsValid transitions to false and the transport client
            // is aborted requires product testability changes (e.g. an interface seam or virtual members) that are
            // out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class ConnectionAddress : FabricTransportServiceRemotingClientTest
    {
        [Fact]
        public void ReturnsConnectionAddressOfTransportClient()
        {
            // FabricTransportClient has a protected default constructor and a private-set ConnectionAddress property.
            // Bypass the public constructor (which invokes native code) and set the backing field via Inspector.
            FabricTransportClient transportClient = Type<FabricTransportClient>.Uninitialized();
            string value = fuzzy.String();
            transportClient.Property<string>().Set(value);
            var sut = new FabricTransportServiceRemotingClient(serializersManager, transportClient, remotingHandler, exceptionDeserializer);

            Assert.Same(value, sut.ConnectionAddress);
        }
    }

    public sealed class Constructor : FabricTransportServiceRemotingClientTest
    {
        [Fact]
        public void InitializesIsValidToTrue() =>
            Assert.True(sut.IsValid);
    }

    public sealed class Endpoint : FabricTransportServiceRemotingClientTest
    {
        // System.Fabric.ResolvedServiceEndpoint is sealed with no public constructor; bypass initialization to obtain a unique instance.
        readonly ResolvedServiceEndpoint value = Type<ResolvedServiceEndpoint>.Uninitialized();

        [Fact]
        public void GetterReturnsValueSetBySetter()
        {
            sut.Endpoint = value;
            Assert.Same(value, sut.Endpoint);
        }

        [Fact]
        public void ForwardsValueToRemotingHandler()
        {
            sut.Endpoint = value;
            Assert.Same(value, RaiseOnConnected().Endpoint);
        }

        [Fact]
        public void DoesNotThrowWhenRemotingHandlerIsNull() =>
            new FabricTransportServiceRemotingClient(null, null, null, exceptionDeserializer).Endpoint = value;
    }

    public sealed class ListenerName : FabricTransportServiceRemotingClientTest
    {
        readonly string value = fuzzy.String();

        [Fact]
        public void GetterReturnsValueSetBySetter()
        {
            sut.ListenerName = value;
            Assert.Same(value, sut.ListenerName);
        }

        [Fact]
        public void ForwardsValueToRemotingHandler()
        {
            sut.ListenerName = value;
            Assert.Same(value, RaiseOnConnected().ListenerName);
        }

        [Fact]
        public void DoesNotThrowWhenRemotingHandlerIsNull() =>
            new FabricTransportServiceRemotingClient(null, null, null, exceptionDeserializer).ListenerName = value;
    }

    public sealed class OpenAsync : FabricTransportServiceRemotingClientTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportClient cannot be constructed in tests.
        public Task DelegatesToTransportClient()
        {
            // OpenAsync forwards directly to FabricTransportClient.OpenAsync, which is internal and sealed with no
            // virtual surface, so a test double cannot intercept the call. Exercising this delegation requires
            // product testability changes that are out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class RequestResponseAsync : FabricTransportServiceRemotingClientTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. ServiceRemotingMessageSerializersManager and FabricTransportClient cannot be mocked.
        public Task SendsSerializedRequestAndReturnsDeserializedResponse()
        {
            // The SUT calls non-virtual members on ServiceRemotingMessageSerializersManager to serialize the request
            // and on FabricTransportClient to send it; both types are internal with no virtual surface, so neither
            // can be replaced with a test double. Covering the serialize/send/deserialize path requires product
            // testability changes that are out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class ResolvedServicePartition : FabricTransportServiceRemotingClientTest
    {
        // System.Fabric.ResolvedServicePartition is sealed with no public constructor; bypass initialization to obtain a unique instance.
        readonly System.Fabric.ResolvedServicePartition value = Type<System.Fabric.ResolvedServicePartition>.Uninitialized();

        [Fact]
        public void GetterReturnsValueSetBySetter()
        {
            sut.ResolvedServicePartition = value;
            Assert.Same(value, sut.ResolvedServicePartition);
        }

        [Fact]
        public void ForwardsValueToRemotingHandler()
        {
            sut.ResolvedServicePartition = value;
            Assert.Same(value, RaiseOnConnected().ResolvedServicePartition);
        }

        [Fact]
        public void DoesNotThrowWhenRemotingHandlerIsNull() =>
            new FabricTransportServiceRemotingClient(null, null, null, exceptionDeserializer).ResolvedServicePartition = value;
    }

    public sealed class SendOneWay : FabricTransportServiceRemotingClientTest
    {
        readonly IServiceRemotingRequestMessage requestMessage = Mock.Of<IServiceRemotingRequestMessage>();

        [Fact]
        public void ThrowsNotImplementedException() =>
            _ = Assert.Throws<NotImplementedException>(() => sut.SendOneWay(requestMessage));
    }

    FabricTransportServiceRemotingClient RaiseOnConnected()
    {
        FabricTransportServiceRemotingClient client = null;
        remotingHandler.ClientConnected += (_, e) => client = e.Client;
        ((IFabricTransportClientEventHandler)remotingHandler).OnConnected();
        return client;
    }
}
