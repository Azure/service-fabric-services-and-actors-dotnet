// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2;

public abstract class ActorRemotingDataContractSerializationProviderTest
{
    readonly ActorRemotingDataContractSerializationProvider sut;

    // Constructor parameters
    readonly IBufferPoolManager bodyBufferPoolManager = Mock.Of<IBufferPoolManager>();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorRemotingDataContractSerializationProviderTest() =>
        sut = new ActorRemotingDataContractSerializationProvider(bodyBufferPoolManager);

    public sealed class CreateRemotingRequestMessageBodyDataContractSerializer : ActorRemotingDataContractSerializationProviderTest
    {
        // Method parameters
        readonly Type remotingRequestType = typeof(Payload);
        readonly IEnumerable<Type> knownTypes = [typeof(KnownPayload)];

        [Fact]
        public void ReturnsSerializerWithActorDataContractSurrogate()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);
            Assert.NotNull((ActorDataContractSurrogate)GetSurrogate(serializer));
        }

        [Fact]
        public void ReturnsSerializerForRemotingRequestTypeAndKnownTypes()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);

            var original = new Payload { Value = fuzzy.String(), Known = new KnownPayload { Name = fuzzy.String() } };
            var deserialized = (Payload)Roundtrip(serializer, original);

            Assert.Equal(original.Value, deserialized.Value);
            Assert.Equal(((KnownPayload)original.Known).Name, ((KnownPayload)deserialized.Known).Name);
        }

        [Fact]
        public void ReturnsSerializerWithMaxItemsInObjectGraphSetToIntMaxValue()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);
            Assert.Equal(int.MaxValue, serializer.MaxItemsInObjectGraph);
        }
    }

    public sealed class CreateRemotingResponseMessageBodyDataContractSerializer : ActorRemotingDataContractSerializationProviderTest
    {
        // Method parameters
        readonly Type remotingResponseType = typeof(Payload);
        readonly IEnumerable<Type> knownTypes = [typeof(KnownPayload)];

        [Fact]
        public void ReturnsSerializerWithActorDataContractSurrogate()
        {
            DataContractSerializer serializer = sut.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes);
            Assert.NotNull((ActorDataContractSurrogate)GetSurrogate(serializer));
        }

        [Fact]
        public void ReturnsSerializerForRemotingResponseTypeAndKnownTypes()
        {
            DataContractSerializer serializer = sut.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes);

            var original = new Payload { Value = fuzzy.String(), Known = new KnownPayload { Name = fuzzy.String() } };
            var deserialized = (Payload)Roundtrip(serializer, original);

            Assert.Equal(original.Value, deserialized.Value);
            Assert.Equal(((KnownPayload)original.Known).Name, ((KnownPayload)deserialized.Known).Name);
        }

        [Fact]
        public void ReturnsSerializerWithMaxItemsInObjectGraphSetToIntMaxValue()
        {
            DataContractSerializer serializer = sut.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes);
            Assert.Equal(int.MaxValue, serializer.MaxItemsInObjectGraph);
        }
    }

    static object GetSurrogate(DataContractSerializer serializer) =>
#if NET
        serializer.GetSerializationSurrogateProvider();
#elif NETFRAMEWORK
        serializer.DataContractSurrogate;
#endif

    static object Roundtrip(DataContractSerializer serializer, object original)
    {
        using var stream = new MemoryStream();
        serializer.WriteObject(stream, original);
        stream.Position = 0;
        return serializer.ReadObject(stream);
    }

    [DataContract]
    sealed class Payload
    {
        [DataMember]
        public string Value;

        [DataMember]
        public object Known;
    }

    [DataContract]
    sealed class KnownPayload
    {
        [DataMember]
        public string Name;
    }
}
