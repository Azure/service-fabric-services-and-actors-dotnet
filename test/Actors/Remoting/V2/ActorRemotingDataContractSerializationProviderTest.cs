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
            _ = (ActorDataContractSurrogate)GetSurrogate(serializer);
        }

        [Fact]
        public void ReturnsSerializerForRemotingRequestType()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);

            var original = new Payload { Value = fuzzy.String(), Known = new KnownPayload { Name = fuzzy.String() } };
            var deserialized = (Payload)Roundtrip(serializer, original);

            Assert.Equal(original.Value, deserialized.Value);
            Assert.Equal(((KnownPayload)original.Known).Name, ((KnownPayload)deserialized.Known).Name);
        }

#if NETFRAMEWORK
        [Fact]
        public void ReturnsSerializerWithMaxItemsInObjectGraphSetToIntMaxValue()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);
            Assert.Equal(int.MaxValue, serializer.MaxItemsInObjectGraph);
        }
#endif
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
            _ = (ActorDataContractSurrogate)GetSurrogate(serializer);
        }

        [Fact]
        public void ReturnsSerializerForRemotingResponseType()
        {
            DataContractSerializer serializer = sut.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes);

            var original = new Payload { Value = fuzzy.String(), Known = new KnownPayload { Name = fuzzy.String() } };
            var deserialized = (Payload)Roundtrip(serializer, original);

            Assert.Equal(original.Value, deserialized.Value);
            Assert.Equal(((KnownPayload)original.Known).Name, ((KnownPayload)deserialized.Known).Name);
        }

#if NETFRAMEWORK
        [Fact]
        public void ReturnsSerializerWithMaxItemsInObjectGraphSetToIntMaxValue()
        {
            DataContractSerializer serializer = sut.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes);
            Assert.Equal(int.MaxValue, serializer.MaxItemsInObjectGraph);
        }
#endif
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
        internal string Value { get; set; }

        [DataMember]
        internal object Known { get; set; }
    }

    [DataContract]
    sealed class KnownPayload
    {
        [DataMember]
        internal string Name { get; set; }
    }
}
