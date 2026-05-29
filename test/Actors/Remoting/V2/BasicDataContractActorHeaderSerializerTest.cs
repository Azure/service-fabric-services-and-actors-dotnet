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

public abstract class BasicDataContractActorHeaderSerializerTest
{
    readonly IServiceRemotingMessageHeaderSerializer sut;

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    BasicDataContractActorHeaderSerializerTest() =>
        sut = new BasicDataContractActorHeaderSerializer();

    public sealed class Constructor : BasicDataContractActorHeaderSerializerTest
    {
        [Fact]
        public void RegistersActorRemotingMessageHeadersAsKnownTypeOfRequestHeaderSerializer()
        {
            string headerName = fuzzy.String();
            byte[] headerValue = fuzzy.Array(fuzzy.Byte);
            ActorRemotingMessageHeaders expected = new()
            {
                ActorId = fuzzy.ActorId(),
                CallContext = fuzzy.String(),
                InterfaceId = fuzzy.Int32(),
                MethodId = fuzzy.Int32(),
                MethodName = fuzzy.String(),
                InvocationId = fuzzy.String(),
                RequestId = Guid.NewGuid(),
            };
            expected.AddHeader(headerName, headerValue);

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
            Assert.Equal(expected.InvocationId, actual.InvocationId);
            Assert.Equal(expected.RequestId, actual.RequestId);
            Assert.True(actual.TryGetHeaderValue(headerName, out byte[] actualHeaderValue));
            Assert.Equal(headerValue, actualHeaderValue);
        }

        [Fact]
        public void RegistersServiceRemotingRequestMessageHeaderAsKnownTypeOfRequestHeaderSerializer()
        {
            string headerName = fuzzy.String();
            byte[] headerValue = fuzzy.Array(fuzzy.Byte);
            ServiceRemotingRequestMessageHeader expected = new()
            {
                InterfaceId = fuzzy.Int32(),
                MethodId = fuzzy.Int32(),
                MethodName = fuzzy.String(),
                InvocationId = fuzzy.String(),
                RequestId = Guid.NewGuid(),
            };
            expected.AddHeader(headerName, headerValue);

            using IMessageHeader serialized = sut.SerializeRequestHeader(expected);
            ArraySegment<byte> buffer = serialized.GetSendBuffer();
            using IMessageHeader incoming = new IncomingMessageHeader(new MemoryStream(buffer.Array, buffer.Offset, buffer.Count));
            IServiceRemotingRequestMessageHeader deserialized = sut.DeserializeRequestHeaders(incoming);

            ServiceRemotingRequestMessageHeader actual = Assert.IsType<ServiceRemotingRequestMessageHeader>(deserialized);
            Assert.Equal(expected.InterfaceId, actual.InterfaceId);
            Assert.Equal(expected.MethodId, actual.MethodId);
            Assert.Equal(expected.MethodName, actual.MethodName);
            Assert.Equal(expected.InvocationId, actual.InvocationId);
            Assert.Equal(expected.RequestId, actual.RequestId);
            Assert.True(actual.TryGetHeaderValue(headerName, out byte[] actualHeaderValue));
            Assert.Equal(headerValue, actualHeaderValue);
        }
    }
}
