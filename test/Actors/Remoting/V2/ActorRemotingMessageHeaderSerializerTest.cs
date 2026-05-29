// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.IO;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2;

public abstract class ActorRemotingMessageHeaderSerializerTest
{
    readonly ActorRemotingMessageHeaderSerializer sut;

    // Constructor parameters
    readonly int headerBufferSize = fuzzy.Int32().Between(1024, 8 * 1024);
    readonly int headerBufferCount = fuzzy.Int32().Between(1, 16);

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorRemotingMessageHeaderSerializerTest() =>
        sut = new ActorRemotingMessageHeaderSerializer(headerBufferSize, headerBufferCount);

    public sealed class Constructor : ActorRemotingMessageHeaderSerializerTest
    {
        [Fact]
        public void RegistersActorRemotingMessageHeadersAsKnownTypeOfRequestHeaderSerializer()
        {
            ActorRemotingMessageHeaders expected = new()
            {
                ActorId = fuzzy.ActorId(),
                CallContext = fuzzy.String(),
                InterfaceId = fuzzy.Int32(),
                MethodId = fuzzy.Int32(),
                MethodName = fuzzy.String(),
            };

            using IMessageHeader serialized = sut.SerializeRequestHeader(expected);
            ArraySegment<byte> buffer = serialized.GetSendBuffer();
            using IMessageHeader incoming = new IncomingMessageHeader(new MemoryStream(buffer.Array, buffer.Offset, buffer.Count));
            IServiceRemotingRequestMessageHeader deserialized = sut.DeserializeRequestHeaders(incoming);

            ActorRemotingMessageHeaders actual = Assert.IsType<ActorRemotingMessageHeaders>(deserialized);
            Assert.Equal(expected.ActorId, actual.ActorId);
            Assert.Equal(expected.CallContext, actual.CallContext);
            Assert.Equal(expected.InterfaceId, actual.InterfaceId);
            Assert.Equal(expected.MethodId, actual.MethodId);
            Assert.Equal(expected.MethodName, actual.MethodName);
        }
    }
}
