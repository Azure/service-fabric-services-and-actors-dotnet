// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.IO;
using System.Runtime.Serialization;
using System.Xml;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2;

public abstract class BasicDataContractHeaderSerializerTest
{
    readonly IServiceRemotingMessageHeaderSerializer sut;

    // Constructor parameters
    readonly DataContractSerializer headerRequestSerializer = new( // SUT parameter name
        typeof(IServiceRemotingRequestMessageHeader),
        new DataContractSerializerSettings { KnownTypes = [typeof(ServiceRemotingRequestMessageHeader)] });

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    BasicDataContractHeaderSerializerTest() =>
        sut = new BasicDataContractHeaderSerializer(headerRequestSerializer);

    public sealed class Constructor : BasicDataContractHeaderSerializerTest
    {
        new readonly IServiceRemotingMessageHeaderSerializer sut = new BasicDataContractHeaderSerializer();

        [Fact]
        public void WiresDefaultRequestSerializerWithServiceRemotingRequestMessageHeaderKnownType()
        {
            var header = new ServiceRemotingRequestMessageHeader
            {
                MethodId = fuzzy.Int32(),
                InterfaceId = fuzzy.Int32(),
                RequestId = Guid.NewGuid(),
                MethodName = fuzzy.String(),
                InvocationId = fuzzy.String(),
            };

            IMessageHeader serialized = sut.SerializeRequestHeader(header);

            var actual = (ServiceRemotingRequestMessageHeader)DeserializeRequest(serialized);
            Assert.Equal(header.MethodId, actual.MethodId);
            Assert.Equal(header.InterfaceId, actual.InterfaceId);
            Assert.Equal(header.RequestId, actual.RequestId);
            Assert.Equal(header.MethodName, actual.MethodName);
            Assert.Equal(header.InvocationId, actual.InvocationId);
        }
    }

    public sealed class Constructor_DataContractSerializer : BasicDataContractHeaderSerializerTest
    {
        new readonly IServiceRemotingMessageHeaderSerializer sut;

        // Constructor parameters
        new readonly DataContractSerializer headerRequestSerializer = new( // SUT parameter name
            typeof(IServiceRemotingRequestMessageHeader),
            new DataContractSerializerSettings { KnownTypes = [typeof(CustomHeader)] });

        readonly CustomHeader header = new() { MethodId = fuzzy.Int32(), Custom = fuzzy.String() };

        public Constructor_DataContractSerializer() =>
            sut = new BasicDataContractHeaderSerializer(headerRequestSerializer);

        [Fact]
        public void UsesGivenSerializerToSerializeRequestHeaders()
        {
            IMessageHeader serialized = sut.SerializeRequestHeader(header);

            var actual = (CustomHeader)Deserialize(serialized, typeof(IServiceRemotingRequestMessageHeader), typeof(CustomHeader));
            Assert.Equal(header.MethodId, actual.MethodId);
            Assert.Equal(header.Custom, actual.Custom);
        }

        [Fact]
        public void UsesGivenSerializerToDeserializeRequestHeaders()
        {
            IMessageHeader incoming = Incoming(Serialize(header, typeof(IServiceRemotingRequestMessageHeader), typeof(CustomHeader)));

            var actual = (CustomHeader)sut.DeserializeRequestHeaders(incoming);

            Assert.Equal(header.MethodId, actual.MethodId);
            Assert.Equal(header.Custom, actual.Custom);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate headerRequestSerializer; null causes NullReferenceException in SerializeRequestHeader.
        public void ThrowsArgumentNullExceptionWhenHeaderRequestSerializerIsNull()
        {
            // The constructor should fail fast with ArgumentNullException when headerRequestSerializer is null.
            // Instead, the SUT stores the null reference without validation and defers the failure to SerializeRequestHeader,
            // which dereferences the field and throws NullReferenceException far away from the offending call site.
            var exception = Assert.Throws<ArgumentNullException>(() => new BasicDataContractHeaderSerializer(null));
            Assert.Equal(nameof(headerRequestSerializer), exception.ParamName);
        }

        [DataContract(Name = "CustomHeader", Namespace = "test")]
        sealed class CustomHeader : ServiceRemotingRequestMessageHeader
        {
            [DataMember]
            public string Custom { get; set; }
        }
    }

    public sealed class DeserializeRequestHeaders : BasicDataContractHeaderSerializerTest
    {
        // Method parameters
        readonly IMessageHeader messageHeader;

        readonly ServiceRemotingRequestMessageHeader expected = new()
        {
            MethodId = fuzzy.Int32(),
            InterfaceId = fuzzy.Int32(),
            RequestId = Guid.NewGuid(),
            MethodName = fuzzy.String(),
            InvocationId = fuzzy.String(),
        };
        readonly string headerName = fuzzy.String();
        readonly byte[] headerValue = fuzzy.Array(fuzzy.Byte);

        public DeserializeRequestHeaders()
        {
            expected.AddHeader(headerName, headerValue);
            messageHeader = Incoming(SerializeRequest(expected));
        }

        [Fact]
        public void ReturnsHeaderWithDeserializedFieldValues()
        {
            IServiceRemotingRequestMessageHeader actual = sut.DeserializeRequestHeaders(messageHeader);

            Assert.Equal(expected.MethodId, actual.MethodId);
            Assert.Equal(expected.InterfaceId, actual.InterfaceId);
            Assert.Equal(expected.RequestId, actual.RequestId);
            Assert.Equal(expected.MethodName, actual.MethodName);
            Assert.Equal(expected.InvocationId, actual.InvocationId);
            Assert.True(actual.TryGetHeaderValue(headerName, out byte[] value));
            Assert.Equal(headerValue, value);
        }

        [Fact]
        public void ReturnsNullWhenMessageHeaderIsNull() =>
            Assert.Null(sut.DeserializeRequestHeaders(null));

        [Fact]
        public void ReturnsNullWhenReceivedBufferIsNull()
        {
            Mock<IMessageHeader> messageHeader = new();
            _ = messageHeader.Setup(_ => _.GetReceivedBuffer()).Returns((Stream)null);
            Assert.Null(sut.DeserializeRequestHeaders(messageHeader.Object));
        }

        [Fact]
        public void ReturnsNullWhenReceivedBufferIsEmpty()
        {
            Mock<IMessageHeader> messageHeader = new();
            using var stream = new MemoryStream([]);
            _ = messageHeader.Setup(_ => _.GetReceivedBuffer()).Returns(stream);
            Assert.Null(sut.DeserializeRequestHeaders(messageHeader.Object));
        }
    }

    public sealed class DeserializeResponseHeaders : BasicDataContractHeaderSerializerTest
    {
        // Method parameters
        readonly IMessageHeader messageHeader;

        readonly string headerName = fuzzy.String();
        readonly byte[] headerValue = fuzzy.Array(fuzzy.Byte);

        public DeserializeResponseHeaders()
        {
            var header = new ServiceRemotingResponseMessageHeader();
            header.AddHeader(headerName, headerValue);
            messageHeader = Incoming(SerializeResponse(header));
        }

        [Fact]
        public void ReturnsHeaderWithDeserializedFieldValues()
        {
            IServiceRemotingResponseMessageHeader actual = sut.DeserializeResponseHeaders(messageHeader);

            Assert.True(actual.TryGetHeaderValue(headerName, out byte[] value));
            Assert.Equal(headerValue, value);
        }

        [Fact]
        public void ReturnsNullWhenMessageHeaderIsNull() =>
            Assert.Null(sut.DeserializeResponseHeaders(null));

        [Fact]
        public void ReturnsNullWhenReceivedBufferIsNull()
        {
            Mock<IMessageHeader> messageHeader = new();
            _ = messageHeader.Setup(_ => _.GetReceivedBuffer()).Returns((Stream)null);
            Assert.Null(sut.DeserializeResponseHeaders(messageHeader.Object));
        }

        [Fact]
        public void ReturnsNullWhenReceivedBufferIsEmpty()
        {
            Mock<IMessageHeader> messageHeader = new();
            using var stream = new MemoryStream([]);
            _ = messageHeader.Setup(_ => _.GetReceivedBuffer()).Returns(stream);
            Assert.Null(sut.DeserializeResponseHeaders(messageHeader.Object));
        }
    }

    public sealed class SerializeRequestHeader : BasicDataContractHeaderSerializerTest
    {
        // Method parameters
        readonly IServiceRemotingRequestMessageHeader serviceRemotingRequestMessageHeader = new ServiceRemotingRequestMessageHeader // SUT parameter name
        {
            MethodId = fuzzy.Int32(),
            InterfaceId = fuzzy.Int32(),
            RequestId = Guid.NewGuid(),
            MethodName = fuzzy.String(),
            InvocationId = fuzzy.String(),
        };

        readonly string headerName = fuzzy.String();
        readonly byte[] headerValue = fuzzy.Array(fuzzy.Byte);

        public SerializeRequestHeader() =>
            serviceRemotingRequestMessageHeader.AddHeader(headerName, headerValue);

        [Fact]
        public void ReturnsMessageHeaderContainingSerializedBytes()
        {
            IMessageHeader result = sut.SerializeRequestHeader(serviceRemotingRequestMessageHeader);

            Assert.NotNull(result);
            IServiceRemotingRequestMessageHeader actual = DeserializeRequest(result);
            Assert.Equal(serviceRemotingRequestMessageHeader.MethodId, actual.MethodId);
            Assert.Equal(serviceRemotingRequestMessageHeader.InterfaceId, actual.InterfaceId);
            Assert.Equal(serviceRemotingRequestMessageHeader.RequestId, actual.RequestId);
            Assert.Equal(serviceRemotingRequestMessageHeader.MethodName, actual.MethodName);
            Assert.Equal(serviceRemotingRequestMessageHeader.InvocationId, actual.InvocationId);
            Assert.True(actual.TryGetHeaderValue(headerName, out byte[] value));
            Assert.Equal(headerValue, value);
        }

        [Fact]
        public void ReturnsNullWhenServiceRemotingRequestMessageHeaderIsNull() =>
            Assert.Null(sut.SerializeRequestHeader(null));
    }

    public sealed class SerializeResponseHeader : BasicDataContractHeaderSerializerTest
    {
        readonly IServiceRemotingResponseMessageHeader serviceRemotingResponseMessageHeader = new ServiceRemotingResponseMessageHeader(); // SUT parameter name

        [Fact]
        public void ReturnsMessageHeaderContainingSerializedBytesWhenHeadersAreNotEmpty()
        {
            string name = fuzzy.String();
            byte[] value = fuzzy.Array(fuzzy.Byte);
            serviceRemotingResponseMessageHeader.AddHeader(name, value);

            IMessageHeader result = sut.SerializeResponseHeader(serviceRemotingResponseMessageHeader);

            Assert.NotNull(result);
            IServiceRemotingResponseMessageHeader actual = DeserializeResponse(result);
            Assert.True(actual.TryGetHeaderValue(name, out byte[] actualValue));
            Assert.Equal(value, actualValue);
        }

        [Fact]
        public void ReturnsNullWhenServiceRemotingResponseMessageHeaderIsEmpty()
        {
            Mock<IServiceRemotingResponseMessageHeader> header = new();
            _ = header.Setup(_ => _.CheckIfItsEmpty()).Returns(true);

            Assert.Null(sut.SerializeResponseHeader(header.Object));
        }

        [Fact]
        public void ReturnsNullWhenServiceRemotingResponseMessageHeaderIsNull() =>
            Assert.Null(sut.SerializeResponseHeader(null));
    }

    static IncomingMessageHeader Incoming(IMessageHeader outgoing)
    {
        ArraySegment<byte> buffer = outgoing.GetSendBuffer();
        return new IncomingMessageHeader(new MemoryStream(buffer.Array, buffer.Offset, buffer.Count));
    }

    static IMessageHeader SerializeRequest(IServiceRemotingRequestMessageHeader header) =>
        Serialize(header, typeof(IServiceRemotingRequestMessageHeader), typeof(ServiceRemotingRequestMessageHeader));

    static IMessageHeader SerializeResponse(IServiceRemotingResponseMessageHeader header) =>
        Serialize(header, typeof(IServiceRemotingResponseMessageHeader), typeof(ServiceRemotingResponseMessageHeader));

    static IMessageHeader Serialize(object header, Type contractType, Type knownType)
    {
        var serializer = new DataContractSerializer(
            contractType,
            new DataContractSerializerSettings { KnownTypes = [knownType] });
        using var stream = new MemoryStream();
        WriteObject(serializer, header, stream);
        return new OutgoingMessageHeader(new ArraySegment<byte>(stream.ToArray()));
    }

    static void WriteObject(DataContractSerializer serializer, object header, Stream stream)
    {
        using var writer = XmlDictionaryWriter.CreateBinaryWriter(stream, null, null, ownsStream: false);
        serializer.WriteObject(writer, header);
    }

    static IServiceRemotingRequestMessageHeader DeserializeRequest(IMessageHeader header) =>
        (IServiceRemotingRequestMessageHeader)Deserialize(header, typeof(IServiceRemotingRequestMessageHeader), typeof(ServiceRemotingRequestMessageHeader));

    static IServiceRemotingResponseMessageHeader DeserializeResponse(IMessageHeader header) =>
        (IServiceRemotingResponseMessageHeader)Deserialize(header, typeof(IServiceRemotingResponseMessageHeader), typeof(ServiceRemotingResponseMessageHeader));

    static object Deserialize(IMessageHeader header, Type contractType, Type knownType)
    {
        var serializer = new DataContractSerializer(
            contractType,
            new DataContractSerializerSettings { KnownTypes = [knownType] });
        ArraySegment<byte> buffer = header.GetSendBuffer();
        using var stream = new MemoryStream(buffer.Array, buffer.Offset, buffer.Count);
        using var reader = XmlDictionaryReader.CreateBinaryReader(stream, XmlDictionaryReaderQuotas.Max);
        return serializer.ReadObject(reader);
    }
}
