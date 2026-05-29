// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.IO;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Xml;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Client;

public abstract class ExceptionDeserializerTest
{
    readonly ExceptionDeserializer sut;

    // Constructor parameters
    readonly IEnumerable<IExceptionConvertor> convertors =
    [
        new SystemExceptionConvertor(),
        new FabricExceptionConvertor(),
    ];

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ExceptionDeserializerTest() => sut = new ExceptionDeserializer(convertors);

    public sealed class ConvertRemoteException : ExceptionDeserializerTest
    {
        [Fact]
        public void ReturnsOriginalExceptionWhenRemoteExceptionTypeIsKnown()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = typeof(FabricInsufficientMaxLoadCapacityException).FullName,
                Message = fuzzy.String(),
                Data = FabricExceptionData(),
            };

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Exception inner = ((AggregateException)result).Flatten().InnerException;
            _ = (FabricInsufficientMaxLoadCapacityException)inner;
            Assert.Equal(serialized.Message, inner.Message);
        }

        [Fact]
        public void ReturnsServiceExceptionWhenRemoteExceptionTypeIsUnknown()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
            };

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Exception inner = ((AggregateException)result).Flatten().InnerException;
            var svcEx = (ServiceException)inner;
            Assert.Equal(serialized.Message, svcEx.Message);
            Assert.Equal(serialized.Type, svcEx.ActualExceptionType);
        }

        [Fact]
        public void InvokesConvertorOverloadWithoutInnerWhenInnerExceptionsIsEmpty()
        {
            // Arrange
            var convertor = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = Data(),
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out converted)).Returns(true);
            var sut = new ExceptionDeserializer([convertor.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).Flatten().InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception>(), out ignored), Times.Never);
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored), Times.Never);
        }

        [Fact]
        public void InvokesConvertorOverloadWithSingleInnerWhenInnerExceptionsHasOneItem()
        {
            // Arrange
            var convertor = new Mock<IExceptionConvertor>();
            Exception innerConverted = new InvalidOperationException(fuzzy.String());
            Exception outerConverted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = Data(),
                InnerExceptions =
                [
                    new RemoteException2
                    {
                        Type = typeof(UnknownException).FullName,
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = Data(),
                    },
                ],
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[0])), out innerConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), innerConverted, out outerConverted)).Returns(true);
            var sut = new ExceptionDeserializer([convertor.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(outerConverted, ((AggregateException)result).Flatten().InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), innerConverted, out ignored), Times.Once);
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored), Times.Never);
        }

        [Fact]
        public void InvokesConvertorOverloadWithInnerArrayWhenInnerExceptionsHasMultipleItems()
        {
            // Arrange
            var convertor = new Mock<IExceptionConvertor>();
            Exception firstConverted = new InvalidOperationException(fuzzy.String());
            Exception secondConverted = new InvalidOperationException(fuzzy.String());
            Exception outerConverted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = Data(),
                InnerExceptions =
                [
                    new RemoteException2
                    {
                        Type = typeof(UnknownException).FullName,
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = Data(),
                    },
                    new RemoteException2
                    {
                        Type = typeof(UnknownException).FullName,
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = Data(),
                    },
                ],
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[0])), out firstConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[1])), out secondConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                It.Is<Exception[]>(a => a.Length == 2 && a[0] == firstConverted && a[1] == secondConverted),
                out outerConverted)).Returns(true);
            var sut = new ExceptionDeserializer([convertor.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(outerConverted, ((AggregateException)result).Flatten().InnerException);
            Exception ignored;
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored),
                Times.Once);
        }

        [Fact]
        public void ReturnsConvertedExceptionAsIsWhenAlreadyAggregateException()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = Data(),
            };
            var convertor = new Mock<IExceptionConvertor>();
            Exception converted = new AggregateException(new InvalidOperationException(fuzzy.String()));
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out converted)).Returns(true);
            var sut = new ExceptionDeserializer([convertor.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, result);
        }

        [Fact]
        public void ReturnsServiceExceptionWrappingDeserializationFailureWhenConversionThrows()
        {
            // Arrange - a null entry in InnerExceptions causes FromRemoteException2 to dereference null.
            var serialized = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
                InnerExceptions = [null],
            };

            // Act
            var result = (ServiceException)sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Equal(typeof(NullReferenceException).FullName, result.ActualExceptionType);
            Assert.False(string.IsNullOrEmpty(result.Message));
        }

        [Fact]
        public void TriesNextConvertorWhenPreviousThrows()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = Data(),
            };
            var faulting = new Mock<IExceptionConvertor>();
            Exception unused;
            _ = faulting.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out unused)).Throws(new InvalidOperationException(fuzzy.String()));
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out converted)).Returns(true);
            var sut = new ExceptionDeserializer([faulting.Object, succeeding.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).Flatten().InnerException);
        }
    }

    public sealed class CreateDefault : ExceptionDeserializerTest
    {
        [Fact]
        public void InvokesCustomConvertorsBeforeDefaults()
        {
            // Arrange
            // Default FabricExceptionConvertor would otherwise handle this type.
            var serialized = new RemoteException2
            {
                Type = typeof(FabricInsufficientMaxLoadCapacityException).FullName,
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FabricExceptionData(),
            };
            var custom = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = custom.Setup(_ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out converted)).Returns(true);
            var sut = ExceptionDeserializer.CreateDefault([custom.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Exception inner = ((AggregateException)result).Flatten().InnerException;
            Assert.Same(converted, inner);
        }

        [Fact]
        public void UsesDefaultConvertorsWhenExceptionConvertorsIsNull()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = typeof(FabricInsufficientMaxLoadCapacityException).FullName,
                Message = fuzzy.String(),
                Data = FabricExceptionData(),
            };
            var sut = ExceptionDeserializer.CreateDefault(null);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert - default FabricExceptionConvertor reconstructs the original exception type.
            Exception inner = ((AggregateException)result).Flatten().InnerException;
            _ = (FabricInsufficientMaxLoadCapacityException)inner;
            Assert.Equal(serialized.Message, inner.Message);
        }
    }

    public sealed class DeserializeRemoteExceptionAndThrowAsync : ExceptionDeserializerTest
    {
        [Fact]
        public async Task ThrowsConvertedExceptionDeserializedFromStream()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = typeof(FabricInsufficientMaxLoadCapacityException).FullName,
                Message = fuzzy.String(),
                Data = FabricExceptionData(),
            };
            Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(() => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Exception inner = result.Flatten().InnerException;
            _ = (FabricInsufficientMaxLoadCapacityException)inner;
            Assert.Equal(serialized.Message, inner.Message);
        }

        [Fact]
        public async Task ThrowsServiceExceptionWrappingDeserializationFailureWhenStreamIsNotDeserializable()
        {
            byte[] garbage = [0x01, 0x02, 0x03, 0x04];

            ServiceException svcEx = await Assert.ThrowsAsync<ServiceException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(new MemoryStream(garbage)));

            Assert.False(string.IsNullOrEmpty(svcEx.ActualExceptionType));
            Assert.False(string.IsNullOrEmpty(svcEx.Message));
        }

        static Stream SerializeRemoteException(RemoteException2 serialized)
        {
            var serializer = new DataContractSerializer(typeof(RemoteException2));
            var stream = new MemoryStream();
            using (var writer = XmlDictionaryWriter.CreateBinaryWriter(stream, null, null, ownsStream: false))
                serializer.WriteObject(writer, serialized);
            stream.Position = 0;
            return stream;
        }
    }

    static Dictionary<string, string> FabricExceptionData() =>
        new()
        {
            { "HResult", "0" },
            { "FabricErrorCode", "0" },
        };

    static Dictionary<string, string> Data() => new() { [fuzzy.String()] = fuzzy.String() };

    static bool Matches(ServiceException e, RemoteException2 r) =>
        e.ActualExceptionType == r.Type
        && e.Message == r.Message
        && e.ActualExceptionStackTrace == r.StackTrace
        && DataMatches(e.ActualExceptionData, r.Data)
        && InnerExceptionsMatch(e.ActualInnerExceptions, r.InnerExceptions);

    static bool DataMatches(IDictionary<string, string> a, IDictionary<string, string> b)
    {
        if (a == null || b == null) return a == b;
        if (a.Count != b.Count) return false;
        foreach (KeyValuePair<string, string> kvp in a)
            if (!b.TryGetValue(kvp.Key, out string v) || v != kvp.Value) return false;
        return true;
    }

    static bool InnerExceptionsMatch(IList<ServiceException> a, IList<RemoteException2> b)
    {
        int ac = a?.Count ?? 0;
        int bc = b?.Count ?? 0;
        if (ac != bc) return false;
        for (int i = 0; i < ac; i++)
            if (!Matches(a[i], b[i])) return false;
        return true;
    }

    sealed class UnknownException(string message) : Exception(message) { }
}
