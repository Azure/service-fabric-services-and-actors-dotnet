// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Microsoft.ServiceFabric.Services.Remoting.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;
using FabricTransportRemotingSettings = Microsoft.ServiceFabric.Services.Remoting.FabricTransport.FabricTransportRemotingSettings;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class FabricTransportServiceRemotingClientFactoryTest
{
    readonly IServiceRemotingClientFactory sut;

    // Constructor parameters
    readonly FabricTransportRemotingSettings remotingSettings = null;
    readonly IServiceRemotingCallbackMessageHandler remotingCallbackMessageHandler = Mock.Of<IServiceRemotingCallbackMessageHandler>();
    // ServicePartitionResolver.GetDefault() depends on the Service Fabric runtime; inject a mock so the base fixture
    // does not require the runtime to be available.
    readonly IServicePartitionResolver servicePartitionResolver = Mock.Of<IServicePartitionResolver>();
    readonly IEnumerable<IExceptionHandler> exceptionHandlers = new[] { Mock.Of<IExceptionHandler>() };
    readonly string traceId = fuzzy.String();
    readonly Mock<IServiceRemotingMessageSerializationProvider> serializationProvider = new();
    readonly IEnumerable<IExceptionConvertor> exceptionConvertors = new[] { Mock.Of<IExceptionConvertor>() };

    // Body factory produced by the serialization provider; pinned so tests can assert the SUT exposes it.
    readonly IServiceRemotingMessageBodyFactory messageBodyFactory = Mock.Of<IServiceRemotingMessageBodyFactory>();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportServiceRemotingClientFactoryTest()
    {
        _ = serializationProvider.Setup(_ => _.CreateMessageBodyFactory()).Returns(messageBodyFactory);
        sut = new FabricTransportServiceRemotingClientFactory(
            remotingSettings,
            remotingCallbackMessageHandler,
            servicePartitionResolver,
            exceptionHandlers,
            traceId,
            serializationProvider.Object,
            exceptionConvertors);
    }

    public sealed class ClientConnected : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact]
        public void IsRaisedWithSelfAsSenderAndForwardedClientWhenInnerFactoryRaisesClientConnected()
        {
            var client = Type<FabricTransportServiceRemotingClient>.Uninitialized();
            object actualSender = null;
            CommunicationClientEventArgs<IServiceRemotingClient> actualArgs = null;
            sut.ClientConnected += (s, e) => { actualSender = s; actualArgs = e; };

            RaiseInnerEvent(nameof(ClientConnected), client);

            Assert.Same(sut, actualSender);
            Assert.NotNull(actualArgs);
            Assert.Same(client, actualArgs.Client);
        }

        [Fact]
        public void IsNotRaisedWhenItHasNoSubscribers() =>
            RaiseInnerEvent(nameof(ClientConnected), Type<FabricTransportServiceRemotingClient>.Uninitialized());
    }

    public sealed class ClientDisconnected : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact]
        public void IsRaisedWithSelfAsSenderAndForwardedClientWhenInnerFactoryRaisesClientDisconnected()
        {
            var client = Type<FabricTransportServiceRemotingClient>.Uninitialized();
            object actualSender = null;
            CommunicationClientEventArgs<IServiceRemotingClient> actualArgs = null;
            sut.ClientDisconnected += (s, e) => { actualSender = s; actualArgs = e; };

            RaiseInnerEvent(nameof(ClientDisconnected), client);

            Assert.Same(sut, actualSender);
            Assert.NotNull(actualArgs);
            Assert.Same(client, actualArgs.Client);
        }

        [Fact]
        public void IsNotRaisedWhenItHasNoSubscribers() =>
            RaiseInnerEvent(nameof(ClientDisconnected), Type<FabricTransportServiceRemotingClient>.Uninitialized());
    }

    public sealed class Dispose : FabricTransportServiceRemotingClientFactoryTest
    {
        new readonly FabricTransportServiceRemotingClientFactory sut = (FabricTransportServiceRemotingClientFactory)base.sut;

        [Fact]
        public void DisposesInnerClientFactory()
        {
            sut.Dispose();
            // CommunicationClientFactoryBase.Dispose() disposes the internal client cache; the disposed flag is not
            // observable. A second dispose call is expected to throw ObjectDisposedException on the cache.
            _ = Assert.Throws<ObjectDisposedException>(() => sut.Dispose());
        }
    }

    public sealed class GetClientAsync_ResolvedServicePartition_TargetReplicaSelector_String_OperationRetrySettings_CancellationToken
        : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to non-virtual internal impl that depends on native fabric transport code.
        public void ReturnsClientFromInnerFactory()
        {
            // The SUT delegates to FabricTransportServiceRemotingClientFactoryImpl.GetClientAsync, which is inherited
            // from CommunicationClientFactoryBase and resolves the service partition through Service Fabric native
            // APIs. A test double cannot intercept the call, and exercising the real path requires a running cluster.
            // Verifying the delegation requires product testability changes (e.g. an interface seam or virtual member)
            // that are out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class GetClientAsync_Uri_ServicePartitionKey_TargetReplicaSelector_String_OperationRetrySettings_CancellationToken
        : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to non-virtual internal impl that depends on native fabric transport code.
        public void ReturnsClientFromInnerFactory()
        {
            // The SUT delegates to FabricTransportServiceRemotingClientFactoryImpl.GetClientAsync, which is inherited
            // from CommunicationClientFactoryBase and resolves the service partition through Service Fabric native
            // APIs. A test double cannot intercept the call, and exercising the real path requires a running cluster.
            // Verifying the delegation requires product testability changes (e.g. an interface seam or virtual member)
            // that are out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class GetRemotingMessageBodyFactory : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact]
        public void ReturnsBodyFactoryProducedByConfiguredSerializationProvider() =>
            Assert.Same(messageBodyFactory, sut.GetRemotingMessageBodyFactory());

        [Fact]
        public void ReturnsNonNullBodyFactoryWhenSerializationProviderIsNotConfigured()
        {
            var factory = new FabricTransportServiceRemotingClientFactory(
                servicePartitionResolver: servicePartitionResolver);

            Assert.NotNull(factory.GetRemotingMessageBodyFactory());
        }
    }

    public sealed class ReportOperationExceptionAsync : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Delegates to non-virtual internal impl that depends on native fabric transport code.
        public void ReportsExceptionToInnerFactory()
        {
            // The SUT delegates to FabricTransportServiceRemotingClientFactoryImpl.ReportOperationExceptionAsync, which
            // is inherited from CommunicationClientFactoryBase and routes the exception through the internal cache and
            // configured exception handlers. A test double cannot intercept the call, and the cast of the client
            // argument to FabricTransportServiceRemotingClient prevents using a mocked IServiceRemotingClient.
            // Verifying the delegation requires product testability changes (e.g. an interface seam or virtual member)
            // that are out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    // The SUT subscribes private OnClientConnected/OnClientDisconnected to the inner impl's auto-events; their backing
    // delegate fields share the event names. Raise the inner event by invoking the delegate directly.
    void RaiseInnerEvent(string name, FabricTransportServiceRemotingClient client)
    {
        var impl = sut.Field<FabricTransportServiceRemotingClientFactoryImpl>().Value;
        var handler = impl.Field<EventHandler<CommunicationClientEventArgs<FabricTransportServiceRemotingClient>>>(name).Value;
        handler?.Invoke(impl, new CommunicationClientEventArgs<FabricTransportServiceRemotingClient> { Client = client });
    }
}
