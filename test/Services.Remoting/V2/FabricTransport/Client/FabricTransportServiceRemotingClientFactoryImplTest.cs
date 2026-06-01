// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.Linq;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.FabricTransport;
using Microsoft.ServiceFabric.FabricTransport.Client;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Microsoft.ServiceFabric.Services.Remoting.Client;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;
using ExceptionHandler = Microsoft.ServiceFabric.Services.Remoting.FabricTransport.ExceptionHandler;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class FabricTransportServiceRemotingClientFactoryImplTest
{
    readonly FabricTransportServiceRemotingClientFactoryImpl sut;

    // Constructor parameters
    // ServiceRemotingMessageSerializersManager's constructor allocates non-trivial collaborators; bypass it because the
    // SUT only stores the reference and forwards it to FabricTransportRemotingCallbackMessageHandler.
    readonly ServiceRemotingMessageSerializersManager serializersManager = Type<ServiceRemotingMessageSerializersManager>.Uninitialized();
    readonly FabricTransportRemotingSettings remotingSettings = new();
    readonly IServiceRemotingCallbackMessageHandler remotingCallbackMessageHandler = Mock.Of<IServiceRemotingCallbackMessageHandler>();
    // ServicePartitionResolver.GetDefault() depends on the Service Fabric runtime; inject a mock so the base fixture
    // does not require the runtime to be available.
    readonly IServicePartitionResolver servicePartitionResolver = Mock.Of<IServicePartitionResolver>();
    readonly IEnumerable<IExceptionHandler> exceptionHandlers = new[] { Mock.Of<IExceptionHandler>() };
    readonly IEnumerable<IExceptionConvertor> exceptionConvertors = new[] { Mock.Of<IExceptionConvertor>() };
    readonly string traceId = fuzzy.String();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportServiceRemotingClientFactoryImplTest() =>
        sut = new FabricTransportServiceRemotingClientFactoryImpl(
            serializersManager,
            remotingSettings,
            remotingCallbackMessageHandler,
            servicePartitionResolver,
            exceptionHandlers,
            exceptionConvertors,
            traceId);

    public sealed class AbortClient : FabricTransportServiceRemotingClientFactoryImplTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportServiceRemotingClient.Abort cannot be intercepted in tests.
        public void AbortsClient()
        {
            // The SUT delegates to FabricTransportServiceRemotingClient.Abort, which dereferences the private
            // nativeClient field initialized only by the public constructor's native COM call. A test double cannot
            // intercept the call, and an instance bypassing that constructor would throw on Abort(). Verifying the
            // delegation requires product testability changes (e.g. an interface seam or virtual member) that are out
            // of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class Constructor : FabricTransportServiceRemotingClientFactoryImplTest
    {
        [Fact]
        public void InitializesFieldsFromParameters()
        {
            Assert.Same(servicePartitionResolver, sut.ServiceResolver);
            Assert.Equal(traceId, sut.Protected().Property<string>().Value);
            Assert.Same(serializersManager, sut.Field<ServiceRemotingMessageSerializersManager>().Value);
            Assert.Same(remotingSettings, sut.Field<FabricTransportRemotingSettings>().Value);
            Assert.NotNull(sut.Field<NativeFabricTransportMessageDisposer>().Value);
            var handler = (FabricTransportRemotingCallbackMessageHandler)sut.Field<IFabricTransportCallbackMessageHandler>().Value;
            Assert.Same(remotingCallbackMessageHandler, handler.Field<IServiceRemotingCallbackMessageHandler>().Value);
            Assert.Same(serializersManager, handler.Field<ServiceRemotingMessageSerializersManager>().Value);
            var deserializer = sut.Field<ExceptionDeserializer>().Value;
            Assert.Contains(exceptionConvertors.Single(), deserializer.Field<IEnumerable<IExceptionConvertor>>().Value);
        }

        [Fact]
        public void AppendsFabricTransportAndRemotingExceptionHandlersAfterCallerSuppliedHandlers() =>
            Assert.Collection(
                sut.ExceptionHandlers,
                h => Assert.Same(exceptionHandlers.Single(), h),
                h => Assert.Equal(typeof(ExceptionHandler), h.GetType()),
                h => Assert.Equal(typeof(ServiceRemotingExceptionHandler), h.GetType()));

        [Fact]
        public void AppendsFabricTransportAndRemotingExceptionHandlersWhenCallerSuppliedHandlersIsNull()
        {
            FabricTransportServiceRemotingClientFactoryImpl factory = new(
                serializersManager,
                remotingSettings,
                remotingCallbackMessageHandler,
                servicePartitionResolver,
                exceptionHandlers: null,
                exceptionConvertors,
                traceId);

            Assert.Collection(
                factory.ExceptionHandlers,
                h => Assert.Equal(typeof(ExceptionHandler), h.GetType()),
                h => Assert.Equal(typeof(ServiceRemotingExceptionHandler), h.GetType()));
        }

        [Fact]
        public void UsesDefaultSettingsWhenRemotingSettingsIsNull()
        {
            FabricTransportServiceRemotingClientFactoryImpl factory = new(
                serializersManager,
                remotingSettings: null,
                remotingCallbackMessageHandler,
                servicePartitionResolver,
                exceptionHandlers,
                exceptionConvertors,
                traceId);

            Assert.NotNull(factory.Field<FabricTransportRemotingSettings>().Value);
        }

        [Fact]
        public void CreatesCallbackMessageHandlerWhenRemotingCallbackMessageHandlerIsNull()
        {
            FabricTransportServiceRemotingClientFactoryImpl factory = new(
                serializersManager,
                remotingSettings,
                remotingCallbackMessageHandler: null,
                servicePartitionResolver,
                exceptionHandlers,
                exceptionConvertors,
                traceId);

            _ = (FabricTransportRemotingCallbackMessageHandler)factory.Field<IFabricTransportCallbackMessageHandler>().Value;
        }

        [Fact]
        public void CreatesExceptionDeserializerWhenExceptionConvertorsIsNull()
        {
            FabricTransportServiceRemotingClientFactoryImpl factory = new(
                serializersManager,
                remotingSettings,
                remotingCallbackMessageHandler,
                servicePartitionResolver,
                exceptionHandlers,
                exceptionConvertors: null,
                traceId);

            Assert.NotNull(factory.Field<ExceptionDeserializer>().Value);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor does not validate serializersManager; FabricTransportRemotingCallbackMessageHandler and created remoting clients dereference it and throw NullReferenceException.
        public void ThrowsArgumentNullExceptionWhenSerializersManagerIsNull()
        {
            // The constructor stores the null reference without validation. FabricTransportRemotingCallbackMessageHandler
            // dereferences serializersManager when handling callbacks, and created FabricTransportServiceRemotingClient
            // instances dereference it during RequestResponseAsync, surfacing the bug as a low-level
            // NullReferenceException. This test pins down the desired post-fix behavior: the constructor should throw
            // ArgumentNullException naming the offending parameter.
            var thrown = Assert.Throws<ArgumentNullException>(() => new FabricTransportServiceRemotingClientFactoryImpl(
                serializersManager: null,
                remotingSettings,
                remotingCallbackMessageHandler,
                servicePartitionResolver,
                exceptionHandlers,
                exceptionConvertors,
                traceId));
            Assert.Equal(sut.Constructor().Parameter<ServiceRemotingMessageSerializersManager>().Name, thrown.ParamName);
        }
    }

    public sealed class CreateClientAsync : FabricTransportServiceRemotingClientFactoryImplTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportClient cannot be created without the Service Fabric runtime.
        public void ReturnsClientForEndpoint()
        {
            // The SUT constructs a FabricTransportClient whose public constructor invokes native COM. A test double
            // cannot intercept the call and the real path requires a running cluster. Verifying that the SUT wires up
            // the native client, the serializers manager, the event handlers and the exception deserializer requires
            // product testability changes (e.g. an interface seam) that are out of scope for putting this SUT under
            // test.
            throw new NotImplementedException();
        }
    }

    public sealed class OpenClient : FabricTransportServiceRemotingClientFactoryImplTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportServiceRemotingClient.OpenAsync cannot be intercepted in tests.
        public void OpensClient()
        {
            // The SUT delegates to FabricTransportServiceRemotingClient.OpenAsync, which dereferences the private
            // nativeClient field initialized only by the public constructor's native COM call. Verifying the
            // delegation requires product testability changes (e.g. an interface seam or virtual member) that are out
            // of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class ValidateClient_FabricTransportServiceRemotingClient : FabricTransportServiceRemotingClientFactoryImplTest
    {
        // FabricTransportClient has a protected default constructor and its public constructor invokes native code.
        // Bypass initialization so the remoting client can be constructed without the Service Fabric runtime.
        readonly FabricTransportClient fabricTransportClient = Type<FabricTransportClient>.Uninitialized();

        // Method parameters
        readonly FabricTransportServiceRemotingClient remotingClient;

        readonly Func<FabricTransportServiceRemotingClient, bool> validateClient;

        public ValidateClient_FabricTransportServiceRemotingClient()
        {
            remotingClient = new(serializersManager, fabricTransportClient, new FabricTransportRemotingClientEventHandler(), new ExceptionDeserializer([]));
            validateClient = sut.Declared().Method<Func<FabricTransportServiceRemotingClient, bool>>();
        }

        [Fact]
        public void ReturnsTrueWhenClientIsValid() =>
            Assert.True(validateClient(remotingClient));

        [Fact]
        public void ReturnsFalseWhenClientIsNotValid()
        {
            remotingClient.Property<bool>().Set(false); // IsValid

            Assert.False(validateClient(remotingClient));
        }
    }

    public sealed class ValidateClient_String_FabricTransportServiceRemotingClient : FabricTransportServiceRemotingClientFactoryImplTest
    {
        // FabricTransportClient has a protected default constructor and its public constructor invokes native code.
        // Bypass initialization so the remoting client can be constructed without the Service Fabric runtime.
        readonly FabricTransportClient fabricTransportClient = Type<FabricTransportClient>.Uninitialized();

        // Method parameters
        readonly string endpoint = fuzzy.String();
        readonly FabricTransportServiceRemotingClient remotingClient;

        readonly Func<string, FabricTransportServiceRemotingClient, bool> validateClient;

        public ValidateClient_String_FabricTransportServiceRemotingClient()
        {
            remotingClient = new(serializersManager, fabricTransportClient, new FabricTransportRemotingClientEventHandler(), new ExceptionDeserializer([]));
            fabricTransportClient.Property<string>().Set(new string(endpoint.ToCharArray())); // ConnectionAddress, distinct instance with equal value
            validateClient = sut.Declared().Method<Func<string, FabricTransportServiceRemotingClient, bool>>();
        }

        [Fact]
        public void ReturnsTrueWhenClientIsValidAndConnectionAddressEqualsEndpoint() =>
            Assert.True(validateClient(endpoint, remotingClient));

        [Fact]
        public void ReturnsFalseWhenClientIsNotValid()
        {
            remotingClient.Property<bool>().Set(false); // IsValid

            Assert.False(validateClient(endpoint, remotingClient));
        }

        [Fact]
        public void ReturnsFalseWhenConnectionAddressDoesNotEqualEndpoint()
        {
            fabricTransportClient.Property<string>().Set(endpoint + fuzzy.String());

            Assert.False(validateClient(endpoint, remotingClient));
        }

        [Fact]
        public void DoesNotEvaluateConnectionAddressWhenClientIsNotValid()
        {
            remotingClient.Property<bool>().Set(false); // IsValid
            fabricTransportClient.Property<string>().Set(null); // ConnectionAddress.Equals would throw NRE if evaluated

            Assert.False(validateClient(endpoint, remotingClient));
        }
    }
}
