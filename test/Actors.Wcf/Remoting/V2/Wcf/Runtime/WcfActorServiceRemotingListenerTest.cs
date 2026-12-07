// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Fabric;
using System.Fabric.Description;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Wcf.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Wcf.Runtime;

public abstract class WcfActorServiceRemotingListenerTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    readonly WcfActorServiceRemotingListener sut;

    // Constructor parameters
    readonly ActorService actorService;
    readonly Binding listenerBinding = new BasicHttpBinding();
    readonly bool useWrappedMessage = false;
    readonly IExceptionConvertor givenConvertor = Mock.Of<IExceptionConvertor>();
    readonly List<IExceptionConvertor> exceptionConvertors;
    readonly WcfRemotingListenerSettings settings = new();

    WcfActorServiceRemotingListenerTest()
    {
        exceptionConvertors = [givenConvertor];

        var endpoints = Mock.Of<KeyedCollection<string, EndpointResourceDescription>>();
        var codePackageActivationContext = Mock.Of<ICodePackageActivationContext>();
        _ = Mock.Get(codePackageActivationContext).Setup(_ => _.GetEndpoints()).Returns(endpoints);
        _ = Mock.Get(codePackageActivationContext).Setup(_ => _.ApplicationName).Returns(fuzzy.String());
        _ = Mock.Get(codePackageActivationContext).Setup(_ => _.ApplicationTypeName).Returns(fuzzy.String());

        // SUT parses NodeContext.IPAddressOrFQDN as a URI hostname, which requires letters/digits only.
        var nodeContext = new NodeContext(fuzzy.String(), fuzzy.NodeId(), fuzzy.Int64(), fuzzy.String(), fuzzy.String().LettersOrDigits());
        var serviceContext = new StatefulServiceContext(
            nodeContext,
            codePackageActivationContext,
            fuzzy.String(),
            fuzzy.Uri(),
            null,
            Guid.NewGuid(),
            fuzzy.Int64());

        actorService = new ActorService(serviceContext, ActorTypeInformation.Get(typeof(DummyActor)));

        sut = new WcfActorServiceRemotingListener(
            actorService,
            listenerBinding,
            useWrappedMessage,
            exceptionConvertors,
            settings);
    }

    [Obsolete("Tests an [Obsolete] WcfActorServiceRemotingListener constructor.")]
    public sealed class Constructor_ActorService_Binding_Boolean : WcfActorServiceRemotingListenerTest
    {
        new readonly WcfActorServiceRemotingListener sut;

        public Constructor_ActorService_Binding_Boolean() =>
            sut = new WcfActorServiceRemotingListener(actorService, listenerBinding, useWrappedMessage);

        [Fact]
        public void AppendsOnlyFabricActorExceptionConvertorBecauseExceptionConvertorsDefaultsToNull()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;
            IEnumerable<IExceptionConvertor> actual = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;

            Assert.Collection(
                actual,
                c => _ = (FabricActorExceptionConvertor)c,
                c => _ = (SystemExceptionConvertor)c,
                c => _ = (FabricExceptionConvertor)c,
                c => _ = (DefaultExceptionConvertor)c);
        }

        [Fact]
        public void DefaultsSettingsToNewWcfRemotingListenerSettingsBecauseSettingsIsNotAParameter()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;
            IExceptionSerializerSettings actual = serializer.Field<IExceptionSerializerSettings>().Value;

            Assert.NotSame(settings, actual);
            _ = (WcfRemotingListenerSettings)actual;
        }

        [Fact]
        public void PassesGivenListenerBindingToBase()
        {
            ICommunicationListener wcfListener = sut.Field<ICommunicationListener>().Value;
            ServiceEndpoint endpoint = wcfListener.Field<ServiceEndpoint>().Value;

            Assert.Same(listenerBinding, endpoint.Binding);
        }

        [Fact]
        public void UsesWrappedRequestMessageFactoryAndWrappingSerializationProviderWhenUseWrappedMessageIsTrue()
        {
            var listener = new WcfActorServiceRemotingListener(actorService, listenerBinding, useWrappedMessage: true);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            IServiceRemotingMessageHandler handler = remotingService.Field<IServiceRemotingMessageHandler>().Value;
            IServiceRemotingMessageBodyFactory factory = handler.Field<IServiceRemotingMessageBodyFactory>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (WrappedRequestMessageFactory)factory;
            _ = (ActorRemotingWrappingDataContractSerializationProvider)manager.Field<IServiceRemotingMessageSerializationProvider>().Value;
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenActorServiceIsNull()
        {
            // GetContext is the first argument evaluated when chaining to base and explicitly throws
            // ArgumentNullException("actorService") before actorService is dereferenced elsewhere.
            var exception = Assert.Throws<ArgumentNullException>(() => new WcfActorServiceRemotingListener(
                actorService: null,
                listenerBinding,
                useWrappedMessage));
            Assert.Equal(nameof(actorService), exception.ParamName);
        }
    }

    public sealed class Constructor_ActorService_Binding_Boolean_IEnumerableOfIExceptionConvertor_WcfRemotingListenerSettings : WcfActorServiceRemotingListenerTest
    {
        [Fact]
        public void UsesDataContractRemotingMessageFactoryWhenUseWrappedMessageIsFalse()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            IServiceRemotingMessageHandler handler = remotingService.Field<IServiceRemotingMessageHandler>().Value;
            IServiceRemotingMessageBodyFactory factory = handler.Field<IServiceRemotingMessageBodyFactory>().Value;

            _ = (DataContractRemotingMessageFactory)factory;
        }

        [Fact]
        public void UsesWrappedRequestMessageFactoryWhenUseWrappedMessageIsTrue()
        {
            var listener = new WcfActorServiceRemotingListener(
                actorService,
                listenerBinding,
                useWrappedMessage: true,
                exceptionConvertors,
                settings);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            IServiceRemotingMessageHandler handler = remotingService.Field<IServiceRemotingMessageHandler>().Value;
            IServiceRemotingMessageBodyFactory factory = handler.Field<IServiceRemotingMessageBodyFactory>().Value;

            _ = (WrappedRequestMessageFactory)factory;
        }

        [Fact]
        public void UsesActorRemotingSerializationManagerWithBasicDataContractActorHeaderSerializer()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (ActorRemotingSerializationManager)manager;
            _ = (BasicDataContractActorHeaderSerializer)manager.GetHeaderSerializer();
        }

        [Fact]
        public void UsesActorRemotingDataContractSerializationProviderWhenUseWrappedMessageIsFalse()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (ActorRemotingDataContractSerializationProvider)manager.Field<IServiceRemotingMessageSerializationProvider>().Value;
        }

        [Fact]
        public void UsesActorRemotingWrappingDataContractSerializationProviderWhenUseWrappedMessageIsTrue()
        {
            var listener = new WcfActorServiceRemotingListener(
                actorService,
                listenerBinding,
                useWrappedMessage: true,
                exceptionConvertors,
                settings);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (ActorRemotingWrappingDataContractSerializationProvider)manager.Field<IServiceRemotingMessageSerializationProvider>().Value;
        }

        [Fact]
        public void PrependsGivenExceptionConvertorsToDefaultConvertors()
        {
            WcfRemotingService wcfRemotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = wcfRemotingService.Field<ExceptionSerializer>().Value;
            IEnumerable<IExceptionConvertor> actual = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;

            Assert.Collection(
                actual,
                c => Assert.Same(givenConvertor, c),
                c => _ = (FabricActorExceptionConvertor)c,
                c => _ = (SystemExceptionConvertor)c,
                c => _ = (FabricExceptionConvertor)c,
                c => _ = (DefaultExceptionConvertor)c);
        }

        [Fact]
        public void AppendsOnlyFabricActorExceptionConvertorWhenExceptionConvertorsIsNull()
        {
            var listener = new WcfActorServiceRemotingListener(
                actorService,
                listenerBinding,
                useWrappedMessage,
                exceptionConvertors: null,
                settings);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;
            IEnumerable<IExceptionConvertor> actual = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;

            Assert.Collection(
                actual,
                c => _ = (FabricActorExceptionConvertor)c,
                c => _ = (SystemExceptionConvertor)c,
                c => _ = (FabricExceptionConvertor)c,
                c => _ = (DefaultExceptionConvertor)c);
        }

        [Fact]
        public void PassesGivenSettingsToExceptionSerializer()
        {
            WcfRemotingService wcfRemotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = wcfRemotingService.Field<ExceptionSerializer>().Value;

            Assert.Same(settings, serializer.Field<IExceptionSerializerSettings>().Value);
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenActorServiceIsNull()
        {
            // GetContext is the first argument evaluated when chaining to base and explicitly throws
            // ArgumentNullException("actorService") before actorService is dereferenced elsewhere.
            var exception = Assert.Throws<ArgumentNullException>(() => new WcfActorServiceRemotingListener(
                actorService: null,
                listenerBinding,
                useWrappedMessage,
                exceptionConvertors,
                settings));
            Assert.Equal(nameof(actorService), exception.ParamName);
        }

        [Fact]
        public void PassesGivenActorServiceToActorServiceRemotingDispatcher()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            var dispatcher = (ActorServiceRemotingDispatcher)remotingService.Field<IServiceRemotingMessageHandler>().Value;

            Assert.Same(actorService, dispatcher.Field<ActorService>().Value);
        }

        [Fact]
        public void PassesGivenListenerBindingToBase()
        {
            ICommunicationListener wcfListener = sut.Field<ICommunicationListener>().Value;
            ServiceEndpoint endpoint = wcfListener.Field<ServiceEndpoint>().Value;

            Assert.Same(listenerBinding, endpoint.Binding);
        }

    }

    [Obsolete("Tests an [Obsolete] WcfActorServiceRemotingListener constructor.")]
    public sealed class Constructor_ServiceContext_IServiceRemotingMessageHandler_IServiceRemotingMessageSerializationProvider_Binding_EndpointAddress_Boolean : WcfActorServiceRemotingListenerTest
    {
        new readonly WcfActorServiceRemotingListener sut;

        readonly ServiceContext serviceContext;
        readonly IServiceRemotingMessageHandler serviceRemotingMessageHandler = Mock.Of<IServiceRemotingMessageHandler>();
        readonly IServiceRemotingMessageSerializationProvider serializationProvider = Mock.Of<IServiceRemotingMessageSerializationProvider>();
        readonly EndpointAddress address = new(fuzzy.Uri());

        public Constructor_ServiceContext_IServiceRemotingMessageHandler_IServiceRemotingMessageSerializationProvider_Binding_EndpointAddress_Boolean()
        {
            serviceContext = actorService.Context;
            sut = new WcfActorServiceRemotingListener(
                serviceContext,
                serviceRemotingMessageHandler,
                serializationProvider,
                listenerBinding,
                address,
                useWrappedMessage);
        }

        [Fact]
        public void AppendsOnlyFabricActorExceptionConvertorBecauseExceptionConvertorsDefaultsToNull()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;
            IEnumerable<IExceptionConvertor> actual = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;

            Assert.Collection(
                actual,
                c => _ = (FabricActorExceptionConvertor)c,
                c => _ = (SystemExceptionConvertor)c,
                c => _ = (FabricExceptionConvertor)c,
                c => _ = (DefaultExceptionConvertor)c);
        }

        [Fact]
        public void DefaultsSettingsToNewWcfRemotingListenerSettingsBecauseSettingsIsNotAParameter()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;
            IExceptionSerializerSettings actual = serializer.Field<IExceptionSerializerSettings>().Value;

            Assert.NotSame(settings, actual);
            _ = (WcfRemotingListenerSettings)actual;
        }

        [Fact]
        public void PassesGivenMessageHandlerToBase()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;

            Assert.Same(serviceRemotingMessageHandler, remotingService.Field<IServiceRemotingMessageHandler>().Value);
        }

        [Fact]
        public void PassesGivenListenerBindingToBase()
        {
            ICommunicationListener wcfListener = sut.Field<ICommunicationListener>().Value;
            ServiceEndpoint endpoint = wcfListener.Field<ServiceEndpoint>().Value;

            Assert.Same(listenerBinding, endpoint.Binding);
        }

        [Fact]
        public void PassesGivenAddressToBase()
        {
            ICommunicationListener wcfListener = sut.Field<ICommunicationListener>().Value;
            ServiceEndpoint endpoint = wcfListener.Field<ServiceEndpoint>().Value;

            Assert.Same(address, endpoint.Address);
        }

        [Fact]
        public void UsesGivenSerializationProvider()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            Assert.Same(serializationProvider, manager.Field<IServiceRemotingMessageSerializationProvider>().Value);
        }

        [Fact]
        public void UsesActorRemotingWrappingDataContractSerializationProviderWhenSerializationProviderIsNullAndUseWrappedMessageIsTrue()
        {
            var listener = new WcfActorServiceRemotingListener(
                serviceContext,
                serviceRemotingMessageHandler,
                serializationProvider: null,
                listenerBinding,
                address,
                useWrappedMessage: true);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (ActorRemotingWrappingDataContractSerializationProvider)manager.Field<IServiceRemotingMessageSerializationProvider>().Value;
        }
    }

    public sealed class Constructor_ServiceContext_IServiceRemotingMessageHandler_IServiceRemotingMessageSerializationProvider_Binding_EndpointAddress_Boolean_IEnumerableOfIExceptionConvertor_WcfRemotingListenerSettings
        : WcfActorServiceRemotingListenerTest
    {
        new readonly WcfActorServiceRemotingListener sut;

        readonly ServiceContext serviceContext;
        readonly IServiceRemotingMessageHandler serviceRemotingMessageHandler = Mock.Of<IServiceRemotingMessageHandler>();
        readonly IServiceRemotingMessageSerializationProvider serializationProvider = Mock.Of<IServiceRemotingMessageSerializationProvider>();
        readonly EndpointAddress address = new(fuzzy.Uri());

        public Constructor_ServiceContext_IServiceRemotingMessageHandler_IServiceRemotingMessageSerializationProvider_Binding_EndpointAddress_Boolean_IEnumerableOfIExceptionConvertor_WcfRemotingListenerSettings()
        {
            serviceContext = actorService.Context;
            sut = new WcfActorServiceRemotingListener(
                serviceContext,
                serviceRemotingMessageHandler,
                serializationProvider,
                listenerBinding,
                address,
                useWrappedMessage,
                exceptionConvertors,
                settings);
        }

        [Fact]
        public void PassesGivenMessageHandlerToBase()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;

            Assert.Same(serviceRemotingMessageHandler, remotingService.Field<IServiceRemotingMessageHandler>().Value);
        }

        [Fact]
        public void UsesGivenSerializationProvider()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            Assert.Same(serializationProvider, manager.Field<IServiceRemotingMessageSerializationProvider>().Value);
        }

        [Fact]
        public void UsesActorRemotingSerializationManagerWithBasicDataContractActorHeaderSerializer()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (ActorRemotingSerializationManager)manager;
            _ = (BasicDataContractActorHeaderSerializer)manager.GetHeaderSerializer();
        }

        [Fact]
        public void UsesActorRemotingDataContractSerializationProviderWhenSerializationProviderIsNullAndUseWrappedMessageIsFalse()
        {
            var listener = new WcfActorServiceRemotingListener(
                serviceContext,
                serviceRemotingMessageHandler,
                serializationProvider: null,
                listenerBinding,
                address,
                useWrappedMessage: false,
                exceptionConvertors,
                settings);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (ActorRemotingDataContractSerializationProvider)manager.Field<IServiceRemotingMessageSerializationProvider>().Value;
        }

        [Fact]
        public void UsesActorRemotingWrappingDataContractSerializationProviderWhenSerializationProviderIsNullAndUseWrappedMessageIsTrue()
        {
            var listener = new WcfActorServiceRemotingListener(
                serviceContext,
                serviceRemotingMessageHandler,
                serializationProvider: null,
                listenerBinding,
                address,
                useWrappedMessage: true,
                exceptionConvertors,
                settings);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            ServiceRemotingMessageSerializersManager manager = remotingService.Field<ServiceRemotingMessageSerializersManager>().Value;

            _ = (ActorRemotingWrappingDataContractSerializationProvider)manager.Field<IServiceRemotingMessageSerializationProvider>().Value;
        }

        [Fact]
        public void PrependsGivenExceptionConvertorsToDefaultConvertors()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;
            IEnumerable<IExceptionConvertor> actual = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;

            Assert.Collection(
                actual,
                c => Assert.Same(givenConvertor, c),
                c => _ = (FabricActorExceptionConvertor)c,
                c => _ = (SystemExceptionConvertor)c,
                c => _ = (FabricExceptionConvertor)c,
                c => _ = (DefaultExceptionConvertor)c);
        }

        [Fact]
        public void AppendsOnlyFabricActorExceptionConvertorWhenExceptionConvertorsIsNull()
        {
            var listener = new WcfActorServiceRemotingListener(
                serviceContext,
                serviceRemotingMessageHandler,
                serializationProvider,
                listenerBinding,
                address,
                useWrappedMessage,
                exceptionConvertors: null,
                settings);

            WcfRemotingService remotingService = listener.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;
            IEnumerable<IExceptionConvertor> actual = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;

            Assert.Collection(
                actual,
                c => _ = (FabricActorExceptionConvertor)c,
                c => _ = (SystemExceptionConvertor)c,
                c => _ = (FabricExceptionConvertor)c,
                c => _ = (DefaultExceptionConvertor)c);
        }

        [Fact]
        public void PassesGivenSettingsToExceptionSerializer()
        {
            WcfRemotingService remotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = remotingService.Field<ExceptionSerializer>().Value;

            Assert.Same(settings, serializer.Field<IExceptionSerializerSettings>().Value);
        }

        [Fact]
        public void PassesGivenListenerBindingToBase()
        {
            ICommunicationListener wcfListener = sut.Field<ICommunicationListener>().Value;
            ServiceEndpoint endpoint = wcfListener.Field<ServiceEndpoint>().Value;

            Assert.Same(listenerBinding, endpoint.Binding);
        }

        [Fact]
        public void PassesGivenAddressToBase()
        {
            ICommunicationListener wcfListener = sut.Field<ICommunicationListener>().Value;
            ServiceEndpoint endpoint = wcfListener.Field<ServiceEndpoint>().Value;

            Assert.Same(address, endpoint.Address);
        }
    }

    public interface IDummyActor : IActor { }

    sealed class DummyActor(ActorService service, ActorId id) : Actor(service, id), IDummyActor;
}
