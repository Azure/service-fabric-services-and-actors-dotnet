// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.FabricTransport.Client;

public abstract class FabricTransportActorRemotingClientFactoryTest
{
    public sealed class Constructor_IServiceRemotingCallbackMessageHandler : FabricTransportActorRemotingClientFactoryTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void DelegatesToOverloadWithDefaultRemotingSettings()
        {
            // The 1-arg constructor calls this(FabricTransportRemotingSettings.GetDefault(), callbackMessageHandler).
            // It cannot be observed because the base FabricTransportServiceRemotingClientFactory constructor
            // instantiates FabricTransportServiceRemotingClientFactoryImpl, which allocates a
            // NativeFabricTransportMessageDisposer and otherwise depends on the Service Fabric runtime that is
            // not present in unit tests.
            throw new NotImplementedException();
        }
    }

    public sealed class Constructor_FabricTransportRemotingSettings_IServiceRemotingCallbackMessageHandler_IServicePartitionResolver_IEnumerableOfIExceptionHandler_String_IServiceRemotingMessageSerializationProvider_IEnumerableOfIExceptionConvertor : FabricTransportActorRemotingClientFactoryTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void PassesActorRemotingSerializationManagerToBase()
        {
            // The constructor calls base with an ActorRemotingSerializationManager built from the given
            // serializationProvider and an ActorRemotingMessageHeaderSerializer sized by the remoting settings.
            // The serialization manager and header serializer are stored in private fields of internal types
            // that are only reachable after the base constructor instantiates FabricTransportServiceRemotingClientFactoryImpl,
            // which requires the Service Fabric runtime.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsActorRemotingExceptionHandlerToGivenExceptionHandlers()
        {
            // The constructor appends ActorRemotingExceptionHandler to the caller-supplied exceptionHandlers
            // (or an empty enumerable when null). The combined list is forwarded to the base and stored in
            // CommunicationClientFactoryBase, which cannot be constructed without the Service Fabric runtime.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void AppendsFabricActorExceptionConvertorToGivenExceptionConvertors()
        {
            // The constructor appends FabricActorExceptionConvertor to the caller-supplied exceptionConvertors
            // (or an empty enumerable when null). The combined list is forwarded to the base and stored in
            // ExceptionDeserializer owned by FabricTransportServiceRemotingClientFactoryImpl, which cannot be
            // constructed without the Service Fabric runtime.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Constructor opens Fabric transport.
        public void UsesDefaultRemotingSettingsForSerializationManagerWhenFabricTransportRemotingSettingsIsNull()
        {
            // IntializeSerializationManager substitutes FabricTransportRemotingSettings.GetDefault() when the
            // caller passes null, so the ActorRemotingMessageHeaderSerializer is sized by the default buffer
            // settings. This branch is observable only through the ActorRemotingSerializationManager held by
            // the base, which cannot be reached without the Service Fabric runtime.
            throw new NotImplementedException();
        }
    }
}
