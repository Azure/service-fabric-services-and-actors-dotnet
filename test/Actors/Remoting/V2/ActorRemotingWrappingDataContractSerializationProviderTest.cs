// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2;

public abstract class ActorRemotingWrappingDataContractSerializationProviderTest
{
    readonly TestableProvider sut;

    // Constructor parameters
    readonly IBufferPoolManager bodyBufferPoolManager = Mock.Of<IBufferPoolManager>();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorRemotingWrappingDataContractSerializationProviderTest() =>
        sut = new TestableProvider(bodyBufferPoolManager);

    public sealed class CreateRemotingRequestMessageBodyDataContractSerializer : ActorRemotingWrappingDataContractSerializationProviderTest
    {
        readonly Type remotingRequestType = typeof(Payload);
        readonly IEnumerable<Type> knownTypes = [typeof(KnownPayload)];

        [Fact]
        public void ReturnsSerializerWithActorDataContractSurrogate()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);
            Assert.IsType<ActorDataContractSurrogate>(GetSurrogate(serializer));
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
        public void ReturnsSerializerWithActorReferenceAsDefaultKnownType()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes: []);

            var original = new Payload
            {
                Value = fuzzy.String(),
                Known = new ActorReference { ServiceUri = fuzzy.Uri(), ActorId = fuzzy.ActorId(), ListenerName = fuzzy.String() },
            };
            var deserialized = (Payload)Roundtrip(serializer, original);

            var expected = (ActorReference)original.Known;
            var actual = (ActorReference)deserialized.Known;
            Assert.Equal(expected.ServiceUri, actual.ServiceUri);
            Assert.Equal(expected.ActorId, actual.ActorId);
            Assert.Equal(expected.ListenerName, actual.ListenerName);
        }

        [Fact]
        public void ReturnsSerializerWithMaxItemsInObjectGraphSetToIntMaxValue()
        {
            DataContractSerializer serializer = sut.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);
            Assert.Equal(int.MaxValue, serializer.MaxItemsInObjectGraph);
        }
    }

    public sealed class CreateRemotingResponseMessageBodyDataContractSerializer : ActorRemotingWrappingDataContractSerializationProviderTest
    {
        readonly Type remotingResponseType = typeof(Payload);
        readonly IEnumerable<Type> knownTypes = [typeof(KnownPayload)];

        [Fact]
        public void ReturnsSerializerWithActorDataContractSurrogate()
        {
            DataContractSerializer serializer = sut.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes);
            Assert.IsType<ActorDataContractSurrogate>(GetSurrogate(serializer));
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
        public void ReturnsSerializerWithActorReferenceAsDefaultKnownType()
        {
            DataContractSerializer serializer = sut.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes: []);

            var original = new Payload
            {
                Value = fuzzy.String(),
                Known = new ActorReference { ServiceUri = fuzzy.Uri(), ActorId = fuzzy.ActorId(), ListenerName = fuzzy.String() },
            };
            var deserialized = (Payload)Roundtrip(serializer, original);

            var expected = (ActorReference)original.Known;
            var actual = (ActorReference)deserialized.Known;
            Assert.Equal(expected.ServiceUri, actual.ServiceUri);
            Assert.Equal(expected.ActorId, actual.ActorId);
            Assert.Equal(expected.ListenerName, actual.ListenerName);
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

    sealed class TestableProvider(IBufferPoolManager bodyBufferPoolManager)
        : ActorRemotingWrappingDataContractSerializationProvider(bodyBufferPoolManager)
    {
        internal new DataContractSerializer CreateRemotingRequestMessageBodyDataContractSerializer(
            Type remotingRequestType, IEnumerable<Type> knownTypes) =>
            base.CreateRemotingRequestMessageBodyDataContractSerializer(remotingRequestType, knownTypes);

        internal new DataContractSerializer CreateRemotingResponseMessageBodyDataContractSerializer(
            Type remotingResponseType, IEnumerable<Type> knownTypes) =>
            base.CreateRemotingResponseMessageBodyDataContractSerializer(remotingResponseType, knownTypes);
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
