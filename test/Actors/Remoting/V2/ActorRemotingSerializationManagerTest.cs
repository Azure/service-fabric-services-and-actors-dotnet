// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.IO;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;
using Microsoft.ServiceFabric.Services.Common;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Builder;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2;

public abstract class ActorRemotingSerializationManagerTest
{
    readonly ActorRemotingSerializationManager sut;

    // Constructor parameters
    readonly Mock<IServiceRemotingMessageSerializationProvider> serializationProvider = new() { DefaultValue = DefaultValue.Mock };
    readonly IServiceRemotingMessageHeaderSerializer headerSerializer = Mock.Of<IServiceRemotingMessageHeaderSerializer>();
    readonly bool useWrappedMessage = fuzzy.Boolean();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorRemotingSerializationManagerTest() =>
        sut = new ActorRemotingSerializationManager(serializationProvider.Object, headerSerializer, useWrappedMessage);

    public sealed class Constructor : ActorRemotingSerializationManagerTest
    {
        [Fact]
        public void PassesGivenSerializationProviderToBase() =>
            Assert.Same(serializationProvider.Object, sut.GetSerializationProvider());

        [Fact]
        public void PassesGivenHeaderSerializerToBase() =>
            Assert.Same(headerSerializer, sut.GetHeaderSerializer());

        [Fact]
        public void UsesActorRemotingDataContractSerializationProviderWhenSerializationProviderIsNullAndUseWrappedMessageIsFalse()
        {
            var sut = new ActorRemotingSerializationManager(null, headerSerializer, useWrappedMessage: false);
            Assert.IsType<ActorRemotingDataContractSerializationProvider>(sut.GetSerializationProvider());
        }

        [Fact]
        public void UsesActorRemotingWrappingDataContractSerializationProviderWhenSerializationProviderIsNullAndUseWrappedMessageIsTrue()
        {
            var sut = new ActorRemotingSerializationManager(null, headerSerializer, useWrappedMessage: true);
            Assert.IsType<ActorRemotingWrappingDataContractSerializationProvider>(sut.GetSerializationProvider());
        }
    }

    public sealed class CreateSerializers : ActorRemotingSerializationManagerTest
    {
        [Fact]
        public void RequestBodySerializerRoundTripsEventSubscriptionRequestBodyWhenInterfaceIdIsActorEventSubscriptionId()
        {
            var payload = new EventSubscriptionRequestBody
            {
                EventInterfaceId = fuzzy.Int32(),
                SubscriptionId = Guid.NewGuid(),
            };
            var requestBody = new ServiceRemotingRequestMessageBody(1);
            requestBody.SetParameter(0, "Value", payload);

            CacheEntry entry = sut.CreateSerializers(ActorEventSubscription.InterfaceId);

            using IOutgoingMessageBody serialized = entry.RequestBodySerializer.Serialize(requestBody);
            using var incoming = new IncomingMessageBody(ToStream(serialized));
            var deserialized = (EventSubscriptionRequestBody)entry.RequestBodySerializer
                .Deserialize(incoming)
                .GetParameter(0, "Value", typeof(EventSubscriptionRequestBody));

            Assert.Equal(payload.EventInterfaceId, deserialized.EventInterfaceId);
            Assert.Equal(payload.SubscriptionId, deserialized.SubscriptionId);
        }

        [Fact]
        public void ResponseBodySerializerRoundTripsEventSubscriptionRequestBodyWhenInterfaceIdIsActorEventSubscriptionId()
        {
            var payload = new EventSubscriptionRequestBody
            {
                EventInterfaceId = fuzzy.Int32(),
                SubscriptionId = Guid.NewGuid(),
            };
            var responseBody = new ServiceRemotingResponseMessageBody();
            responseBody.Set(payload);

            CacheEntry entry = sut.CreateSerializers(ActorEventSubscription.InterfaceId);

            using IOutgoingMessageBody serialized = entry.ResponseBodySerializer.Serialize(responseBody);
            using var incoming = new IncomingMessageBody(ToStream(serialized));
            var deserialized = (EventSubscriptionRequestBody)entry.ResponseBodySerializer
                .Deserialize(incoming)
                .Get(typeof(EventSubscriptionRequestBody));

            Assert.Equal(payload.EventInterfaceId, deserialized.EventInterfaceId);
            Assert.Equal(payload.SubscriptionId, deserialized.SubscriptionId);
        }

        [Fact]
        public void DoesNotUseSerializationProviderPassedToConstructorWhenInterfaceIdIsActorEventSubscriptionId()
        {
            _ = sut.CreateSerializers(ActorEventSubscription.InterfaceId);

            serializationProvider.VerifyNoOtherCalls();
        }

        [Fact]
        public void DelegatesToBaseWhenInterfaceIdIsNotActorEventSubscriptionId()
        {
            int interfaceId = RegisterFactoryTestActor();
            _ = ActorCodeBuilder.TryGetKnownTypes(interfaceId, out InterfaceDetails interfaceDetails);
            var requestBodySerializer = Mock.Of<IServiceRemotingRequestMessageBodySerializer>();
            var responseBodySerializer = Mock.Of<IServiceRemotingResponseMessageBodySerializer>();
            _ = serializationProvider
                .Setup(_ => _.CreateRequestMessageSerializer(typeof(IFactoryTestActor), interfaceDetails.RequestKnownTypes, interfaceDetails.RequestWrappedKnownTypes))
                .Returns(requestBodySerializer);
            _ = serializationProvider
                .Setup(_ => _.CreateResponseMessageSerializer(typeof(IFactoryTestActor), interfaceDetails.ResponseKnownTypes, interfaceDetails.ResponseWrappedKnownTypes))
                .Returns(responseBodySerializer);

            CacheEntry entry = sut.CreateSerializers(interfaceId);

            Assert.Same(requestBodySerializer, entry.RequestBodySerializer);
            Assert.Same(responseBodySerializer, entry.ResponseBodySerializer);
        }
    }

    public sealed class GetInterfaceDetails : ActorRemotingSerializationManagerTest
    {
        [Fact]
        public void ReturnsDetailsRegisteredWithActorCodeBuilder()
        {
            int interfaceId = RegisterFactoryTestActor();
            _ = ActorCodeBuilder.TryGetKnownTypes(interfaceId, out InterfaceDetails expected);

            InterfaceDetails actual = sut.GetInterfaceDetails(interfaceId);

            Assert.Same(expected, actual);
        }

        [Fact]
        public void DelegatesToBaseWhenInterfaceIdIsNotRegisteredWithActorCodeBuilder()
        {
            int interfaceId = fuzzy.Int32();

            var exception = Assert.Throws<ArgumentException>(() => sut.GetInterfaceDetails(interfaceId));
            Assert.Contains(interfaceId.ToString(), exception.Message);
        }
    }

    static int RegisterFactoryTestActor()
    {
        _ = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(IFactoryTestActor));
        return IdUtil.ComputeIdWithCRC(typeof(IFactoryTestActor));
    }

    static Stream ToStream(IOutgoingMessageBody body)
    {
        var stream = new MemoryStream();
        foreach (var segment in body.GetSendBuffers())
            stream.Write(segment.Array, segment.Offset, segment.Count);
        stream.Position = 0;
        return stream;
    }
}
