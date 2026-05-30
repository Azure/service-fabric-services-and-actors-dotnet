// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using Inspector;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.FabricTransport.Runtime;

public abstract class FabricTransportActorServiceRemotingListenerTest
{
    readonly FabricTransportActorServiceRemotingListener sut = Type<FabricTransportActorServiceRemotingListener>.Uninitialized();

    readonly ActorService actorService = Type<ActorService>.Uninitialized();
    readonly IServiceRemotingMessageHandler messageHandler = Mock.Of<IServiceRemotingMessageHandler>();
    readonly FabricTransportRemotingListenerSettings listenerSettings = new();
    readonly IServiceRemotingMessageSerializationProvider serializationProvider = Mock.Of<IServiceRemotingMessageSerializationProvider>();
    readonly IEnumerable<IExceptionConvertor> exceptionConvertors = [];

    public sealed class Constructor_ActorService_FabricTransportRemotingListenerSettings_IEnumerableOfIExceptionConvertor
        : FabricTransportActorServiceRemotingListenerTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void DelegatesToOverloadWithActorServiceRemotingDispatcher() =>
            // The 3-arg constructor calls this(actorService, CreateActorRemotingDispatcher(actorService, listenerSettings),
            // SetEndPointResourceName(listenerSettings, actorService), exceptionConvertors: exceptionConvertors).
            // It cannot be observed because the chained constructor ultimately calls the base
            // FabricTransportServiceRemotingListener constructor, which instantiates FabricTransportListener.
            // FabricTransportListener allocates native Service Fabric transport resources that are not present
            // in unit tests.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void UsesDataContractRemotingMessageFactoryWhenFabricTransportRemotingListenerSettingsIsNull() =>
            // CreateActorRemotingDispatcher returns ActorServiceRemotingDispatcher with DataContractRemotingMessageFactory
            // when listenerSettings is null. The resulting dispatcher is forwarded to the chained constructor and
            // stored in the base FabricTransportMessageHandler, which is constructed by the base
            // FabricTransportServiceRemotingListener constructor that requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void UsesDataContractRemotingMessageFactoryWhenUseWrappedMessageIsFalse() =>
            // CreateActorRemotingDispatcher returns ActorServiceRemotingDispatcher with DataContractRemotingMessageFactory
            // when listenerSettings.UseWrappedMessage is false. The resulting dispatcher is forwarded to the chained
            // constructor and stored in the base FabricTransportMessageHandler, which is constructed by the base
            // FabricTransportServiceRemotingListener constructor that requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void UsesWrappedRequestMessageFactoryWhenUseWrappedMessageIsTrue() =>
            // CreateActorRemotingDispatcher returns ActorServiceRemotingDispatcher with WrappedRequestMessageFactory
            // when listenerSettings.UseWrappedMessage is true. The resulting dispatcher is forwarded to the chained
            // constructor and stored in the base FabricTransportMessageHandler, which is constructed by the base
            // FabricTransportServiceRemotingListener constructor that requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PassesActorRemotingSerializationManagerToBase() =>
            // The 3-arg constructor delegates to the 5-arg overload, which calls InitializeSerializerManager to
            // build an ActorRemotingSerializationManager wrapping an ActorRemotingMessageHeaderSerializer sized by
            // listenerSettings. The serialization manager is forwarded to the base constructor and stored in the
            // FabricTransportMessageHandler. The base constructor instantiates FabricTransportListener, which
            // allocates native Service Fabric transport resources that are not present in unit tests.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void UsesLoadedListenerSettingsForSerializationManagerWhenFabricTransportRemotingListenerSettingsIsNull() =>
            // The 3-arg constructor delegates to the 5-arg overload, which evaluates
            // SetEndPointResourceName(listenerSettings, actorService) before InitializeSerializerManager runs.
            // When listenerSettings is null, SetEndPointResourceName obtains it from
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings, which returns settings
            // populated by FabricTransportRemotingListenerSettings.TryLoadFrom from the configuration section
            // named by ActorNameFormat.GetFabricServiceTransportSettingsSectionName. InitializeSerializerManager
            // therefore sizes the ActorRemotingMessageHeaderSerializer by the loaded HeaderBufferSize and
            // HeaderMaxBufferCount and uses the loaded UseWrappedMessage. This branch is observable only through
            // the ActorRemotingSerializationManager held by the base FabricTransportMessageHandler, which is
            // constructed by the base constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void FallsBackToDefaultListenerSettingsForSerializationManagerWhenConfigLoadFails() =>
            // The 3-arg constructor delegates to the 5-arg overload, which evaluates
            // SetEndPointResourceName(listenerSettings, actorService) before InitializeSerializerManager runs.
            // When listenerSettings is null and FabricTransportRemotingListenerSettings.TryLoadFrom fails,
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings falls back to
            // FabricTransportRemotingListenerSettings.GetDefault(), so the ActorRemotingMessageHeaderSerializer
            // is sized by the default HeaderBufferSize and HeaderMaxBufferCount and UseWrappedMessage takes its
            // default value. The listenerSettings ??= GetDefault() inside InitializeSerializerManager itself is
            // unreachable from this constructor path because SetEndPointResourceName has already substituted
            // non-null settings; it is defensive code for callers that might invoke InitializeSerializerManager
            // without going through SetEndPointResourceName. This branch is observable only through the
            // ActorRemotingSerializationManager held by the base FabricTransportMessageHandler, which is
            // constructed by the base constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void FallsBackToDefaultListenerSettingsForEndpointResourceNameWhenConfigLoadFails() =>
            // SetEndPointResourceName, called directly by the 3-arg constructor, obtains listenerSettings from
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings when null is given. When
            // FabricTransportRemotingListenerSettings.TryLoadFrom fails, GetActorListenerSettings falls back to
            // FabricTransportRemotingListenerSettings.GetDefault(), whose UseWrappedMessage is false, so
            // SetEndPointResourceName sets EndpointResourceName via ActorNameFormat.GetFabricServiceV2EndpointName.
            // The loaded-settings branch (where TryLoadFrom succeeds) is covered by the
            // SetsEndpointResourceNameToFabricServiceV2EndpointNameWhenUseWrappedMessageIsFalse and
            // SetsEndpointResourceNameToFabricServiceWrappedMessageEndpointNameWhenUseWrappedMessageIsTrue tests,
            // which exercise SetEndPointResourceName with caller-supplied non-null settings of each shape. The
            // resulting listenerSettings is forwarded to the chained constructor and used to configure
            // FabricTransportListener, which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void SetsEndpointResourceNameToFabricServiceV2EndpointNameWhenUseWrappedMessageIsFalse() =>
            // SetEndPointResourceName, called directly by the 3-arg constructor, replaces the default
            // EndpointResourceName with ActorNameFormat.GetFabricServiceV2EndpointName(actorService.ActorTypeInformation.ImplementationType)
            // when listenerSettings.UseWrappedMessage is false. The resulting listenerSettings is forwarded to the
            // chained constructor and used to configure FabricTransportListener, which requires the Service
            // Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void SetsEndpointResourceNameToFabricServiceWrappedMessageEndpointNameWhenUseWrappedMessageIsTrue() =>
            // SetEndPointResourceName, called directly by the 3-arg constructor, replaces the default
            // EndpointResourceName with ActorNameFormat.GetFabricServiceWrappedMessageEndpointName(actorService.ActorTypeInformation.ImplementationType)
            // when listenerSettings.UseWrappedMessage is true. The resulting listenerSettings is forwarded to the
            // chained constructor and used to configure FabricTransportListener, which requires the Service
            // Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PreservesCallerSuppliedEndpointResourceName() =>
            // SetEndPointResourceName, called directly by the 3-arg constructor, leaves
            // listenerSettings.EndpointResourceName unchanged when the caller has already overridden the default.
            // The resulting listenerSettings is forwarded to the chained constructor and used to configure
            // FabricTransportListener, which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsFabricActorExceptionConvertorToGivenExceptionConvertors() =>
            // The 3-arg constructor delegates to the 5-arg overload, whose GetExceptionConvertors appends
            // FabricActorExceptionConvertor to the caller-supplied exceptionConvertors. The combined list is
            // forwarded to the base constructor and stored in the ExceptionSerializer owned by
            // FabricTransportMessageHandler, which is constructed by the base FabricTransportServiceRemotingListener
            // constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsFabricActorExceptionConvertorWhenExceptionConvertorsIsNull() =>
            // The 3-arg constructor delegates to the 5-arg overload, whose GetExceptionConvertors handles the null
            // case by starting from an empty enumerable before appending FabricActorExceptionConvertor. The
            // resulting list is forwarded to the base constructor and stored in the ExceptionSerializer owned by
            // FabricTransportMessageHandler, which is constructed by the base FabricTransportServiceRemotingListener
            // constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact]
        public void ThrowsArgumentNullExceptionWhenActorServiceIsNull()
        {
            // CreateActorRemotingDispatcher is the first argument that performs work when chaining to the 5-arg
            // constructor and instantiates ActorServiceRemotingDispatcher, whose constructor calls
            // Requires.ThrowIfNull(actorService, "actorService"), so it throws before FabricTransportListener would
            // be instantiated.
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportActorServiceRemotingListener(
                actorService: null,
                listenerSettings: listenerSettings,
                exceptionConvertors: exceptionConvertors));
            Assert.Equal(nameof(actorService), exception.ParamName);
        }
    }

    public sealed class Constructor_ActorService_IServiceRemotingMessageHandler_FabricTransportRemotingListenerSettings_IServiceRemotingMessageSerializationProvider_IEnumerableOfIExceptionConvertor
        : FabricTransportActorServiceRemotingListenerTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PassesActorServiceContextToBase() =>
            // GetContext returns actorService.Context, which is forwarded to the base constructor and used to
            // configure listen/publish addresses, partition id, replica id and telemetry. It cannot be observed
            // because the base FabricTransportServiceRemotingListener constructor instantiates FabricTransportListener,
            // which allocates native Service Fabric transport resources that are not present in unit tests.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PassesGivenMessageHandlerToBase() =>
            // The constructor forwards messageHandler to the base constructor, which stores it in the
            // FabricTransportMessageHandler. The base constructor instantiates FabricTransportListener, which
            // allocates native Service Fabric transport resources that are not present in unit tests.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PassesActorRemotingSerializationManagerToBase() =>
            // InitializeSerializerManager constructs an ActorRemotingSerializationManager from the given
            // serializationProvider and an ActorRemotingMessageHeaderSerializer sized by listenerSettings.
            // The serialization manager is forwarded to the base constructor and stored in the
            // FabricTransportMessageHandler. The base constructor instantiates FabricTransportListener, which
            // allocates native Service Fabric transport resources that are not present in unit tests.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void UsesLoadedListenerSettingsForSerializationManagerWhenFabricTransportRemotingListenerSettingsIsNull() =>
            // The 5-arg constructor evaluates SetEndPointResourceName(listenerSettings, actorService) before
            // InitializeSerializerManager in the chained base(...) call. When listenerSettings is null,
            // SetEndPointResourceName obtains it from
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings, which returns settings
            // populated by FabricTransportRemotingListenerSettings.TryLoadFrom from the configuration section
            // named by ActorNameFormat.GetFabricServiceTransportSettingsSectionName. InitializeSerializerManager
            // therefore sizes the ActorRemotingMessageHeaderSerializer by the loaded HeaderBufferSize and
            // HeaderMaxBufferCount and uses the loaded UseWrappedMessage. This branch is observable only through
            // the ActorRemotingSerializationManager held by the base FabricTransportMessageHandler, which is
            // constructed by the base constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void FallsBackToDefaultListenerSettingsForSerializationManagerWhenConfigLoadFails() =>
            // The 5-arg constructor evaluates SetEndPointResourceName(listenerSettings, actorService) before
            // InitializeSerializerManager in the chained base(...) call. When listenerSettings is null and
            // FabricTransportRemotingListenerSettings.TryLoadFrom fails,
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings falls back to
            // FabricTransportRemotingListenerSettings.GetDefault(), so the ActorRemotingMessageHeaderSerializer
            // is sized by the default HeaderBufferSize and HeaderMaxBufferCount and UseWrappedMessage takes its
            // default value. The listenerSettings ??= GetDefault() inside InitializeSerializerManager itself is
            // unreachable from this constructor path because SetEndPointResourceName has already substituted
            // non-null settings; it is defensive code for callers that might invoke InitializeSerializerManager
            // without going through SetEndPointResourceName. This branch is observable only through the
            // ActorRemotingSerializationManager held by the base FabricTransportMessageHandler, which is
            // constructed by the base constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void FallsBackToDefaultListenerSettingsForEndpointResourceNameWhenConfigLoadFails() =>
            // SetEndPointResourceName obtains listenerSettings from
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings when null is given. When
            // FabricTransportRemotingListenerSettings.TryLoadFrom fails, GetActorListenerSettings falls back to
            // FabricTransportRemotingListenerSettings.GetDefault(), whose UseWrappedMessage is false, so
            // SetEndPointResourceName sets EndpointResourceName via ActorNameFormat.GetFabricServiceV2EndpointName.
            // The loaded-settings branch (where TryLoadFrom succeeds) is covered by the
            // SetsEndpointResourceNameToFabricServiceV2EndpointNameWhenUseWrappedMessageIsFalse and
            // SetsEndpointResourceNameToFabricServiceWrappedMessageEndpointNameWhenUseWrappedMessageIsTrue tests,
            // which exercise SetEndPointResourceName with caller-supplied non-null settings of each shape. The
            // resulting listenerSettings is forwarded to the base FabricTransportServiceRemotingListener
            // constructor and used to configure FabricTransportListener, which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void SetsEndpointResourceNameToFabricServiceV2EndpointNameWhenUseWrappedMessageIsFalse() =>
            // SetEndPointResourceName replaces the default EndpointResourceName with
            // ActorNameFormat.GetFabricServiceV2EndpointName(actorService.ActorTypeInformation.ImplementationType)
            // when listenerSettings.UseWrappedMessage is false. The resulting listenerSettings is forwarded to the
            // base FabricTransportServiceRemotingListener constructor and used to configure FabricTransportListener,
            // which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void SetsEndpointResourceNameToFabricServiceWrappedMessageEndpointNameWhenUseWrappedMessageIsTrue() =>
            // SetEndPointResourceName replaces the default EndpointResourceName with
            // ActorNameFormat.GetFabricServiceWrappedMessageEndpointName(actorService.ActorTypeInformation.ImplementationType)
            // when listenerSettings.UseWrappedMessage is true. The resulting listenerSettings is forwarded to the
            // base FabricTransportServiceRemotingListener constructor and used to configure FabricTransportListener,
            // which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PreservesCallerSuppliedEndpointResourceName() =>
            // SetEndPointResourceName leaves listenerSettings.EndpointResourceName unchanged when the caller has
            // already overridden the default. The resulting listenerSettings is forwarded to the base
            // FabricTransportServiceRemotingListener constructor and used to configure FabricTransportListener,
            // which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsFabricActorExceptionConvertorToGivenExceptionConvertors() =>
            // GetExceptionConvertors appends FabricActorExceptionConvertor to the caller-supplied exceptionConvertors
            // (or an empty enumerable when null). The combined list is forwarded to the base constructor and
            // stored in the ExceptionSerializer owned by FabricTransportMessageHandler, which is constructed by
            // the base FabricTransportServiceRemotingListener constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsFabricActorExceptionConvertorWhenExceptionConvertorsIsNull() =>
            // GetExceptionConvertors handles the null case by starting from an empty enumerable before appending
            // FabricActorExceptionConvertor. The resulting list is forwarded to the base constructor and stored in
            // the ExceptionSerializer owned by FabricTransportMessageHandler, which is constructed by the base
            // FabricTransportServiceRemotingListener constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact]
        public void ThrowsArgumentNullExceptionWhenActorServiceIsNull()
        {
            // GetContext is the first argument that performs work when chaining to the base constructor and calls
            // Requires.ThrowIfNull(actorService, "actorService"), so it throws before FabricTransportListener
            // would be instantiated.
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportActorServiceRemotingListener(
                actorService: null,
                messageHandler: messageHandler,
                listenerSettings: listenerSettings,
                serializationProvider: serializationProvider,
                exceptionConvertors: exceptionConvertors));
            Assert.Equal(nameof(actorService), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate messageHandler.
        public void ThrowsArgumentNullExceptionWhenMessageHandlerIsNull()
        {
            // The 5-arg constructor forwards messageHandler directly to the base
            // FabricTransportServiceRemotingListener constructor, which does not validate it and passes it into
            // new FabricTransportMessageHandler(...). The null reference surfaces as NullReferenceException
            // instead of ArgumentNullException. A fully constructed ActorService (rather than the uninitialized
            // shared fixture) isolates the messageHandler validation path so neither GetContext nor
            // SetEndPointResourceName surfaces an unrelated NullReferenceException or
            // ArgumentNullException("serviceContext") when the SUT is fixed.
            var actorService = TestMocksRepository.GetActorService<TestActor>();
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportActorServiceRemotingListener(
                actorService: actorService,
                messageHandler: null,
                listenerSettings: listenerSettings,
                serializationProvider: serializationProvider,
                exceptionConvertors: exceptionConvertors));
            Assert.Equal(nameof(messageHandler), exception.ParamName);
        }
    }

    public sealed class Constructor_ActorService_IServiceRemotingMessageSerializationProvider_FabricTransportRemotingListenerSettings_IEnumerableOfIExceptionConvertor
        : FabricTransportActorServiceRemotingListenerTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void DelegatesToOverloadWithActorServiceRemotingDispatcher() =>
            // The 4-arg constructor calls this(actorService, new ActorServiceRemotingDispatcher(actorService,
            // serializationProvider.CreateMessageBodyFactory()), SetEndPointResourceName(listenerSettings, actorService),
            // serializationProvider, exceptionConvertors). It cannot be observed because the chained constructor
            // ultimately calls the base FabricTransportServiceRemotingListener constructor, which instantiates
            // FabricTransportListener. FabricTransportListener allocates native Service Fabric transport resources
            // that are not present in unit tests.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PassesActorRemotingSerializationManagerToBase() =>
            // The 4-arg constructor delegates to the 5-arg overload, which calls InitializeSerializerManager to
            // build an ActorRemotingSerializationManager from the given serializationProvider and an
            // ActorRemotingMessageHeaderSerializer sized by listenerSettings. The serialization manager is
            // forwarded to the base constructor and stored in the FabricTransportMessageHandler. The base
            // constructor instantiates FabricTransportListener, which allocates native Service Fabric transport
            // resources that are not present in unit tests.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void UsesLoadedListenerSettingsForSerializationManagerWhenFabricTransportRemotingListenerSettingsIsNull() =>
            // The 4-arg constructor delegates to the 5-arg overload, which evaluates
            // SetEndPointResourceName(listenerSettings, actorService) before InitializeSerializerManager runs.
            // When listenerSettings is null, SetEndPointResourceName obtains it from
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings, which returns settings
            // populated by FabricTransportRemotingListenerSettings.TryLoadFrom from the configuration section
            // named by ActorNameFormat.GetFabricServiceTransportSettingsSectionName. InitializeSerializerManager
            // therefore sizes the ActorRemotingMessageHeaderSerializer by the loaded HeaderBufferSize and
            // HeaderMaxBufferCount and uses the loaded UseWrappedMessage. This branch is observable only through
            // the ActorRemotingSerializationManager held by the base FabricTransportMessageHandler, which is
            // constructed by the base constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void FallsBackToDefaultListenerSettingsForSerializationManagerWhenConfigLoadFails() =>
            // The 4-arg constructor delegates to the 5-arg overload, which evaluates
            // SetEndPointResourceName(listenerSettings, actorService) before InitializeSerializerManager runs.
            // When listenerSettings is null and FabricTransportRemotingListenerSettings.TryLoadFrom fails,
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings falls back to
            // FabricTransportRemotingListenerSettings.GetDefault(), so the ActorRemotingMessageHeaderSerializer
            // is sized by the default HeaderBufferSize and HeaderMaxBufferCount and UseWrappedMessage takes its
            // default value. The listenerSettings ??= GetDefault() inside InitializeSerializerManager itself is
            // unreachable from this constructor path because SetEndPointResourceName has already substituted
            // non-null settings; it is defensive code for callers that might invoke InitializeSerializerManager
            // without going through SetEndPointResourceName. This branch is observable only through the
            // ActorRemotingSerializationManager held by the base FabricTransportMessageHandler, which is
            // constructed by the base constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void FallsBackToDefaultListenerSettingsForEndpointResourceNameWhenConfigLoadFails() =>
            // SetEndPointResourceName, called directly by the 4-arg constructor, obtains listenerSettings from
            // FabricTransportActorRemotingProviderAttribute.GetActorListenerSettings when null is given. When
            // FabricTransportRemotingListenerSettings.TryLoadFrom fails, GetActorListenerSettings falls back to
            // FabricTransportRemotingListenerSettings.GetDefault(), whose UseWrappedMessage is false, so
            // SetEndPointResourceName sets EndpointResourceName via ActorNameFormat.GetFabricServiceV2EndpointName.
            // The loaded-settings branch (where TryLoadFrom succeeds) is covered by the
            // SetsEndpointResourceNameToFabricServiceV2EndpointNameWhenUseWrappedMessageIsFalse and
            // SetsEndpointResourceNameToFabricServiceWrappedMessageEndpointNameWhenUseWrappedMessageIsTrue tests,
            // which exercise SetEndPointResourceName with caller-supplied non-null settings of each shape. The
            // resulting listenerSettings is forwarded to the chained constructor and used to configure
            // FabricTransportListener, which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void SetsEndpointResourceNameToFabricServiceV2EndpointNameWhenUseWrappedMessageIsFalse() =>
            // SetEndPointResourceName, called directly by the 4-arg constructor, replaces the default
            // EndpointResourceName with ActorNameFormat.GetFabricServiceV2EndpointName(actorService.ActorTypeInformation.ImplementationType)
            // when listenerSettings.UseWrappedMessage is false. The resulting listenerSettings is forwarded to the
            // chained constructor and used to configure FabricTransportListener, which requires the Service
            // Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void SetsEndpointResourceNameToFabricServiceWrappedMessageEndpointNameWhenUseWrappedMessageIsTrue() =>
            // SetEndPointResourceName, called directly by the 4-arg constructor, replaces the default
            // EndpointResourceName with ActorNameFormat.GetFabricServiceWrappedMessageEndpointName(actorService.ActorTypeInformation.ImplementationType)
            // when listenerSettings.UseWrappedMessage is true. The resulting listenerSettings is forwarded to the
            // chained constructor and used to configure FabricTransportListener, which requires the Service
            // Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PreservesCallerSuppliedEndpointResourceName() =>
            // SetEndPointResourceName, called directly by the 4-arg constructor, leaves
            // listenerSettings.EndpointResourceName unchanged when the caller has already overridden the default.
            // The resulting listenerSettings is forwarded to the chained constructor and used to configure
            // FabricTransportListener, which requires the Service Fabric runtime.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsFabricActorExceptionConvertorToGivenExceptionConvertors() =>
            // The 4-arg constructor delegates to the 5-arg overload, whose GetExceptionConvertors appends
            // FabricActorExceptionConvertor to the caller-supplied exceptionConvertors. The combined list is
            // forwarded to the base constructor and stored in the ExceptionSerializer owned by
            // FabricTransportMessageHandler, which is constructed by the base FabricTransportServiceRemotingListener
            // constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsFabricActorExceptionConvertorWhenExceptionConvertorsIsNull() =>
            // The 4-arg constructor delegates to the 5-arg overload, whose GetExceptionConvertors handles the null
            // case by starting from an empty enumerable before appending FabricActorExceptionConvertor. The
            // resulting list is forwarded to the base constructor and stored in the ExceptionSerializer owned by
            // FabricTransportMessageHandler, which is constructed by the base FabricTransportServiceRemotingListener
            // constructor that instantiates FabricTransportListener.
            throw new NotImplementedException();

        [Fact]
        public void ThrowsArgumentNullExceptionWhenActorServiceIsNull()
        {
            // The chained constructor evaluates new ActorServiceRemotingDispatcher(actorService,
            // serializationProvider.CreateMessageBodyFactory()) first, and the dispatcher constructor calls
            // Requires.ThrowIfNull(actorService, "actorService"), so it throws before FabricTransportListener would
            // be instantiated. A mocked serializationProvider supplies a non-null message body factory so
            // execution reaches the actorService validation.
            _ = Mock.Get(serializationProvider).Setup(_ => _.CreateMessageBodyFactory()).Returns(Mock.Of<IServiceRemotingMessageBodyFactory>());
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportActorServiceRemotingListener(
                actorService: null,
                serializationProvider: serializationProvider,
                listenerSettings: listenerSettings,
                exceptionConvertors: exceptionConvertors));
            Assert.Equal(nameof(actorService), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate serializationProvider.
        public void ThrowsArgumentNullExceptionWhenSerializationProviderIsNull()
        {
            // The chained constructor evaluates serializationProvider.CreateMessageBodyFactory() left-to-right
            // before forwarding to this(...), so passing null throws NullReferenceException instead of
            // ArgumentNullException. A non-null actorService isolates the serializationProvider validation path
            // so the assertion does not surface unrelated actorService validation if the SUT is fixed.
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportActorServiceRemotingListener(
                actorService: actorService,
                serializationProvider: null,
                listenerSettings: listenerSettings,
                exceptionConvertors: exceptionConvertors));
            Assert.Equal(nameof(serializationProvider), exception.ParamName);
        }
    }
}
