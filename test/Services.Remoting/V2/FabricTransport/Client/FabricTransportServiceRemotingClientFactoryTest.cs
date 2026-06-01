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
    readonly FabricTransportServiceRemotingClientFactory sut;

    // Constructor parameters
    readonly FabricTransportRemotingSettings remotingSettings;
    readonly IServiceRemotingCallbackMessageHandler remotingCallbackMessageHandler = Mock.Of<IServiceRemotingCallbackMessageHandler>();
    // ServicePartitionResolver.GetDefault() depends on the Service Fabric runtime; inject a mock so the base fixture
    // does not require the runtime to be available.
    readonly IServicePartitionResolver servicePartitionResolver = Mock.Of<IServicePartitionResolver>();
    readonly IEnumerable<IExceptionHandler> exceptionHandlers = new[] { Mock.Of<IExceptionHandler>() };
    readonly string traceId = fuzzy.String();
    readonly Mock<IServiceRemotingMessageSerializationProvider> serializationProvider = new();
    readonly IEnumerable<IExceptionConvertor> exceptionConvertors = new[] { Mock.Of<IExceptionConvertor>() };
    readonly IServiceRemotingMessageBodyFactory messageBodyFactory = Mock.Of<IServiceRemotingMessageBodyFactory>();

    // The SUT delegates the ClientConnected/ClientDisconnected events to an inner FabricTransportServiceRemotingClientFactoryImpl.
    // CommunicationClientFactoryBase exposes OnClientConnected/OnClientDisconnected as internal members to raise these
    // events; this test assembly has InternalsVisibleTo access and invokes them directly.
    readonly FabricTransportServiceRemotingClientFactoryImpl impl;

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
        impl = sut.Field<FabricTransportServiceRemotingClientFactoryImpl>().Value;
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

            impl.OnClientConnected(client);

            Assert.Same(sut, actualSender);
            Assert.NotNull(actualArgs);
            Assert.Same(client, actualArgs.Client);
        }

        [Fact]
        public void DoesNotThrowWhenItHasNoSubscribers() =>
            impl.OnClientConnected(Type<FabricTransportServiceRemotingClient>.Uninitialized());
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

            impl.OnClientDisconnected(client);

            Assert.Same(sut, actualSender);
            Assert.NotNull(actualArgs);
            Assert.Same(client, actualArgs.Client);
        }

        [Fact]
        public void DoesNotThrowWhenItHasNoSubscribers() =>
            impl.OnClientDisconnected(Type<FabricTransportServiceRemotingClient>.Uninitialized());
    }

    public sealed class Constructor : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact]
        public void StoresBodyFactoryProducedByConfiguredSerializationProvider() =>
            Assert.Same(messageBodyFactory, sut.GetRemotingMessageBodyFactory());

        [Fact]
        public void StoresBodyFactoryProducedByConfiguredSerializationProviderWhenRemotingSettingsIsNotNull()
        {
            var factory = new FabricTransportServiceRemotingClientFactory(
                new FabricTransportRemotingSettings(),
                remotingCallbackMessageHandler,
                servicePartitionResolver,
                exceptionHandlers,
                traceId,
                serializationProvider.Object,
                exceptionConvertors);

            Assert.Same(messageBodyFactory, factory.GetRemotingMessageBodyFactory());
        }
    }

    public sealed class Constructor_ServiceRemotingMessageSerializersManager : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact]
        public void StoresBodyFactoryProducedByConfiguredSerializersManager()
        {
            var serializersManager = new ServiceRemotingMessageSerializersManager(serializationProvider.Object, headerSerializer: null);
            var factory = new FabricTransportServiceRemotingClientFactory(serializersManager, servicePartitionResolver: servicePartitionResolver);

            Assert.Same(messageBodyFactory, factory.GetRemotingMessageBodyFactory());
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Missing serializersManager validation.
        public void ThrowsArgumentNullExceptionWhenSerializersManagerIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(
                () => new FabricTransportServiceRemotingClientFactory(serializersManager: null, servicePartitionResolver: servicePartitionResolver));

            Assert.Equal("serializersManager", thrown.ParamName);
        }
    }

    public sealed class Dispose : FabricTransportServiceRemotingClientFactoryTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Inner factory disposal is not observable.
        public void DisposesInnerClientFactory()
        {
            // The SUT delegates to FabricTransportServiceRemotingClientFactoryImpl.Dispose, inherited from
            // CommunicationClientFactoryBase, which disposes its internal CommunicationClientCache. Neither the
            // disposed state of the impl nor the cache is observable: CommunicationClientCache.Dispose(bool) is
            // idempotent and does not throw on repeated calls. Verifying the delegation requires product
            // testability changes (e.g. an interface seam or virtual member) that are out of scope.
            throw new NotImplementedException();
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
}
