// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.ServiceModel.Channels;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Actors.Remoting.Client;
using Microsoft.ServiceFabric.Actors.Remoting.V2;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Microsoft.ServiceFabric.Services.Communication.Wcf.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Wcf;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Wcf.Client;

public abstract class WcfActorRemotingClientFactoryTest
{
    readonly IServiceRemotingClientFactory sut;

    // Constructor parameters
    readonly Binding clientBinding = null;
    readonly IServiceRemotingCallbackMessageHandler callbackClient = Mock.Of<IServiceRemotingCallbackMessageHandler>();
    readonly IEnumerable<IExceptionHandler> exceptionHandlers = new[] { Mock.Of<IExceptionHandler>() };
    readonly IEnumerable<IExceptionConvertor> exceptionConvertors = new[] { Mock.Of<IExceptionConvertor>() };
    readonly IServicePartitionResolver servicePartitionResolver = Mock.Of<IServicePartitionResolver>();
    readonly string traceId = fuzzy.String();
    readonly IServiceRemotingMessageSerializationProvider serializationProvider = null;
    readonly bool useWrappedMessage = false;

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    WcfActorRemotingClientFactoryTest() =>
        sut = new WcfActorRemotingClientFactory(
            clientBinding,
            callbackClient,
            exceptionHandlers,
            exceptionConvertors,
            servicePartitionResolver,
            traceId,
            serializationProvider,
            useWrappedMessage);

    public sealed class Constructor_Binding_IServiceRemotingCallbackMessageHandler_IEnumerableOfIExceptionHandler_IEnumerableOfIExceptionConvertor_IServicePartitionResolver_String_IServiceRemotingMessageSerializationProvider_Boolean : WcfActorRemotingClientFactoryTest
    {
        [Fact]
        public void UsesActorRemotingSerializationManagerWithBasicDataContractActorHeaderSerializer()
        {
            var manager = sut.Field<ServiceRemotingMessageSerializersManager>().Value;
            _ = (ActorRemotingSerializationManager)manager;
            _ = (BasicDataContractActorHeaderSerializer)manager.GetHeaderSerializer();
        }

        [Fact]
        public void UsesActorRemotingDataContractSerializationProviderWhenSerializationProviderIsNull()
        {
            var manager = sut.Field<ServiceRemotingMessageSerializersManager>().Value;
            _ = (ActorRemotingDataContractSerializationProvider)manager.GetSerializationProvider();
        }

        [Fact]
        public void UsesGivenSerializationProvider()
        {
            var expected = Mock.Of<IServiceRemotingMessageSerializationProvider>();
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers, exceptionConvertors,
                servicePartitionResolver, traceId, expected, useWrappedMessage);

            var manager = sut.Field<ServiceRemotingMessageSerializersManager>().Value;
            Assert.Same(expected, manager.GetSerializationProvider());
        }

        [Fact(Explicit = true)] // TODO: SUT bug. useWrappedMessage is ignored when serializationProvider is null because InitializeSerializerManager unconditionally overwrites the wrapping provider.
        public void UsesActorRemotingWrappingDataContractSerializationProviderWhenSerializationProviderIsNullAndUseWrappedMessageIsTrue()
        {
            // WcfActorRemotingClientFactory.InitializeSerializerManager has the following body when
            // serializationProvider is null and useWrappedMessage is true:
            //   if (useWrappedMessage) serializationProvider = new ActorRemotingWrappingDataContractSerializationProvider(null);
            //   serializationProvider = new ActorRemotingDataContractSerializationProvider(null);
            // The second statement is outside the inner if, so it always overwrites the wrapping provider that
            // the inner if just assigned. The wrapping branch therefore has no observable effect.
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers, exceptionConvertors,
                servicePartitionResolver, traceId, serializationProvider: null, useWrappedMessage: true);

            var manager = sut.Field<ServiceRemotingMessageSerializersManager>().Value;
            _ = (ActorRemotingWrappingDataContractSerializationProvider)manager.GetSerializationProvider();
        }

        [Fact]
        public void AppendsFabricActorExceptionConvertorToGivenExceptionConvertors()
        {
            var deserializer = sut.Field<ExceptionDeserializer>().Value;
            List<IExceptionConvertor> actual = deserializer.Field<IEnumerable<IExceptionConvertor>>().Value.ToList();

            Assert.Equal(4, actual.Count);
            Assert.Same(exceptionConvertors.Single(), actual[0]);
            _ = (FabricActorExceptionConvertor)actual[1];
        }

        [Fact]
        public void AppendsFabricActorExceptionConvertorWhenExceptionConvertorsIsNull()
        {
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers, exceptionConvertors: null,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var deserializer = sut.Field<ExceptionDeserializer>().Value;
            List<IExceptionConvertor> actual = deserializer.Field<IEnumerable<IExceptionConvertor>>().Value.ToList();

            Assert.Equal(3, actual.Count);
            _ = (FabricActorExceptionConvertor)actual[0];
        }

        [Fact]
        public void AppendsActorRemotingExceptionHandlerToGivenExceptionHandlers()
        {
            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            List<IExceptionHandler> actual = wcfFactory.ExceptionHandlers.ToList();

            Assert.Equal(4, actual.Count);
            Assert.Same(exceptionHandlers.Single(), actual[0]);
            _ = (ActorRemotingExceptionHandler)actual[1];
        }

        [Fact]
        public void AppendsActorRemotingExceptionHandlerWhenExceptionHandlersIsNull()
        {
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers: null, exceptionConvertors,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            List<IExceptionHandler> actual = wcfFactory.ExceptionHandlers.ToList();

            Assert.Equal(3, actual.Count);
            _ = (ActorRemotingExceptionHandler)actual[0];
        }

        [Fact]
        public void PassesServicePartitionResolverToWcfCommunicationClientFactory()
        {
            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            Assert.Same(servicePartitionResolver, wcfFactory.ServiceResolver);
        }

        [Fact]
        public void PassesTraceIdToWcfCommunicationClientFactory()
        {
            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            Assert.Equal(traceId, wcfFactory.Property<string>().Value);
        }

        [Fact]
        public void PassesCallbackClientToWcfCommunicationClientFactory()
        {
            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            var callbackReceiver = wcfFactory.Declared().Field<object>().Value;
            Assert.Same(callbackClient, callbackReceiver.Field<IServiceRemotingCallbackMessageHandler>().Value);
        }

        [Fact]
        public void PassesClientBindingToWcfCommunicationClientFactory()
        {
            Binding expected = new NetTcpBinding();
            var sut = new WcfActorRemotingClientFactory(
                expected, callbackClient, exceptionHandlers, exceptionConvertors,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            Assert.Same(expected, wcfFactory.Field<Binding>().Value);
        }
    }

    [Obsolete("Tests an [Obsolete] WcfActorRemotingClientFactory constructor.")]
    public sealed class Constructor_Binding_IServiceRemotingCallbackMessageHandler_IEnumerableOfIExceptionHandler_IServicePartitionResolver_String_IServiceRemotingMessageSerializationProvider_Boolean : WcfActorRemotingClientFactoryTest
    {
        [Fact]
        public void AppendsFabricActorExceptionConvertor()
        {
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var deserializer = sut.Field<ExceptionDeserializer>().Value;
            List<IExceptionConvertor> actual = deserializer.Field<IEnumerable<IExceptionConvertor>>().Value.ToList();

            Assert.Equal(3, actual.Count);
            _ = (FabricActorExceptionConvertor)actual[0];
        }

        [Fact]
        public void PassesClientBindingToWcfCommunicationClientFactory()
        {
            Binding expected = new NetTcpBinding();
            var sut = new WcfActorRemotingClientFactory(
                expected, callbackClient, exceptionHandlers,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            Assert.Same(expected, wcfFactory.Field<Binding>().Value);
        }

        [Fact]
        public void PassesCallbackClientToWcfCommunicationClientFactory()
        {
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            var callbackReceiver = wcfFactory.Declared().Field<object>().Value;
            Assert.Same(callbackClient, callbackReceiver.Field<IServiceRemotingCallbackMessageHandler>().Value);
        }

        [Fact]
        public void AppendsActorRemotingExceptionHandlerToGivenExceptionHandlers()
        {
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            List<IExceptionHandler> actual = wcfFactory.ExceptionHandlers.ToList();

            Assert.Equal(4, actual.Count);
            Assert.Same(exceptionHandlers.Single(), actual[0]);
            _ = (ActorRemotingExceptionHandler)actual[1];
        }

        [Fact]
        public void PassesServicePartitionResolverToWcfCommunicationClientFactory()
        {
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            Assert.Same(servicePartitionResolver, wcfFactory.ServiceResolver);
        }

        [Fact]
        public void PassesTraceIdToWcfCommunicationClientFactory()
        {
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers,
                servicePartitionResolver, traceId, serializationProvider, useWrappedMessage);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            Assert.Equal(traceId, wcfFactory.Property<string>().Value);
        }

        [Fact]
        public void UsesGivenSerializationProvider()
        {
            var expected = Mock.Of<IServiceRemotingMessageSerializationProvider>();
            var sut = new WcfActorRemotingClientFactory(
                clientBinding, callbackClient, exceptionHandlers,
                servicePartitionResolver, traceId, expected, useWrappedMessage);

            var manager = sut.Field<ServiceRemotingMessageSerializersManager>().Value;
            Assert.Same(expected, manager.GetSerializationProvider());
        }
    }

    public sealed class Constructor_IServiceRemotingCallbackMessageHandler : WcfActorRemotingClientFactoryTest
    {
        [Fact]
        public void AppendsFabricActorExceptionConvertor()
        {
            var sut = new WcfActorRemotingClientFactory(callbackClient);

            var deserializer = sut.Field<ExceptionDeserializer>().Value;
            List<IExceptionConvertor> actual = deserializer.Field<IEnumerable<IExceptionConvertor>>().Value.ToList();

            Assert.Equal(3, actual.Count);
            _ = (FabricActorExceptionConvertor)actual[0];
        }

        [Fact]
        public void PassesCallbackClientToWcfCommunicationClientFactory()
        {
            var sut = new WcfActorRemotingClientFactory(callbackClient);

            var wcfFactory = sut.Field<WcfCommunicationClientFactory<IServiceRemotingContract>>().Value;
            var callbackReceiver = wcfFactory.Declared().Field<object>().Value;
            Assert.Same(callbackClient, callbackReceiver.Field<IServiceRemotingCallbackMessageHandler>().Value);
        }
    }
}
