// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Xml;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Services.Communication;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Client;

public abstract class ExceptionDeserializerTest
{
    readonly ExceptionDeserializer sut;

    // Constructor parameters
    readonly Mock<IExceptionConvertor> convertor = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ExceptionDeserializerTest() => sut = new ExceptionDeserializer([convertor.Object]);

    public sealed class ConvertRemoteException : ExceptionDeserializerTest
    {
        [Fact]
        public void InvokesConvertorOverloadWithoutInnerWhenInnerExceptionsIsNull()
        {
            // Arrange
            Exception converted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception>(), out ignored),
                Times.Never);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored),
                Times.Never);
        }

        [Fact]
        public void InvokesConvertorOverloadWithoutInnerWhenInnerExceptionsIsEmpty()
        {
            // Arrange
            Exception converted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
                InnerExceptions = [],
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception>(), out ignored),
                Times.Never);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored),
                Times.Never);
        }

        [Fact]
        public void InvokesConvertorOverloadWithSingleInnerWhenInnerExceptionsHasOneItem()
        {
            // Arrange
            Exception innerConverted = new InvalidOperationException(fuzzy.String());
            Exception outerConverted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
                InnerExceptions =
                [
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                ],
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[0])),
                out innerConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                innerConverted,
                out outerConverted)).Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(outerConverted, ((AggregateException)result).InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception>(), out ignored),
                Times.Once);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored),
                Times.Never);
        }

        [Fact]
        public void InvokesConvertorOverloadWithInnerArrayWhenInnerExceptionsHasMultipleItems()
        {
            // Arrange
            Exception firstConverted = new InvalidOperationException(fuzzy.String());
            Exception secondConverted = new InvalidOperationException(fuzzy.String());
            Exception outerConverted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
                InnerExceptions =
                [
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                ],
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[0])),
                out firstConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[1])),
                out secondConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                It.Is<Exception[]>(a => a.Length == 2 && a[0] == firstConverted && a[1] == secondConverted),
                out outerConverted)).Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(outerConverted, ((AggregateException)result).InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Exactly(2));
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception>(), out ignored),
                Times.Never);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored),
                Times.Once);
        }

        [Fact]
        public void ReturnsOriginalServiceExceptionWhenNoConvertorHandlesIt()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            Exception unused;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out unused)).Returns(false);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Exception inner = ((AggregateException)result).InnerException;
            var svcEx = (ServiceException)inner;
            Assert.Equal(serialized.Type, svcEx.ActualExceptionType);
            Assert.Equal(serialized.Message, svcEx.Message);
            Assert.Equal(serialized.StackTrace, svcEx.ActualExceptionStackTrace);
            Assert.Same(serialized.Data, svcEx.ActualExceptionData);
            Assert.Null(svcEx.ActualInnerExceptions);
            Exception ignored;
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out ignored),
                Times.Once);
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
        }

        [Fact]
        public void ReturnsConvertedExceptionAsIsWhenAlreadyAggregateException()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            Exception converted = new AggregateException(new InvalidOperationException(fuzzy.String()));
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, result);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
        }

        [Fact]
        public void ReturnsServiceExceptionWrappingDeserializationFailureWhenRemoteExceptionIsMalformed()
        {
            // Arrange - a null entry in InnerExceptions causes FromRemoteException2 to dereference null.
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                InnerExceptions = [null],
            };

            var expected = new NullReferenceException();

            // Act
            var result = (ServiceException)sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Equal(expected.GetType().FullName, result.ActualExceptionType);
            Assert.Contains(expected.GetType().FullName, result.Message);
            Assert.Contains(expected.Message, result.Message);
        }

        [Fact]
        public void TriesNextConvertorWhenPreviousReturnsFalse()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            var declining = new Mock<IExceptionConvertor>();
            Exception unused;
            _ = declining.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out unused)).Returns(false);
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);
            var sut = new ExceptionDeserializer([declining.Object, succeeding.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            declining.Verify(
                _ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out unused),
                Times.Once);
            declining.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
        }

        [Fact]
        public void TriesNextConvertorWhenPreviousThrows()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            var faulting = new Mock<IExceptionConvertor>();
            Exception unused;
            _ = faulting.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out unused)).Throws(new InvalidOperationException(fuzzy.String()));
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);
            var sut = new ExceptionDeserializer([faulting.Object, succeeding.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            faulting.Verify(
                _ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out unused),
                Times.Once);
            faulting.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
        }
    }

    public sealed class CreateDefault : ExceptionDeserializerTest
    {
        [Fact]
        public void AppendsDefaultConvertorsAfterCustomConvertors()
        {
            var custom = Mock.Of<IExceptionConvertor>();

            var sut = ExceptionDeserializer.CreateDefault([custom]);

            Assert.Collection(
                sut.Field<IEnumerable<IExceptionConvertor>>().Value,
                c => Assert.Same(custom, c),
                c => { Assert.NotNull(c); _ = (SystemExceptionConvertor)c; },
                c => { Assert.NotNull(c); _ = (FabricExceptionConvertor)c; });
        }

        [Fact]
        public void UsesOnlyDefaultConvertorsWhenExceptionConvertorsIsNull()
        {
            var sut = ExceptionDeserializer.CreateDefault(null);

            Assert.Collection(
                sut.Field<IEnumerable<IExceptionConvertor>>().Value,
                c => { Assert.NotNull(c); _ = (SystemExceptionConvertor)c; },
                c => { Assert.NotNull(c); _ = (FabricExceptionConvertor)c; });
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
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result.InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
        }

        [Fact]
        public async Task ThrowsConvertedExceptionFromSingleInnerOverloadWhenInnerExceptionsHasOneItem()
        {
            // Arrange
            Exception innerConverted = new InvalidOperationException(fuzzy.String());
            Exception outerConverted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
                InnerExceptions =
                [
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                ],
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[0])),
                out innerConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                innerConverted,
                out outerConverted)).Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(outerConverted, result.InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception>(), out ignored),
                Times.Once);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored),
                Times.Never);
        }

        [Fact]
        public async Task ThrowsConvertedExceptionFromInnerArrayOverloadWhenInnerExceptionsHasMultipleItems()
        {
            // Arrange
            Exception firstConverted = new InvalidOperationException(fuzzy.String());
            Exception secondConverted = new InvalidOperationException(fuzzy.String());
            Exception outerConverted = new InvalidOperationException(fuzzy.String());
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
                InnerExceptions =
                [
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = fuzzy.String(),
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                ],
            };
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[0])),
                out firstConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized.InnerExceptions[1])),
                out secondConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                It.Is<Exception[]>(a => a.Length == 2 && a[0] == firstConverted && a[1] == secondConverted),
                out outerConverted)).Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(outerConverted, result.InnerException);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Exactly(2));
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception>(), out ignored),
                Times.Never);
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), It.IsAny<Exception[]>(), out ignored),
                Times.Once);
        }

        [Fact]
        public async Task ThrowsConvertedExceptionAsIsWhenAlreadyAggregateException()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            Exception converted = new AggregateException(new InvalidOperationException(fuzzy.String()));
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result);
            Exception ignored;
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
        }

        [Fact]
        public async Task ThrowsOriginalServiceExceptionWhenNoConvertorHandlesIt()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            Exception unused;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out unused)).Returns(false);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            var svcEx = (ServiceException)result.InnerException;
            Assert.Equal(serialized.Type, svcEx.ActualExceptionType);
            Assert.Equal(serialized.Message, svcEx.Message);
            Assert.Equal(serialized.StackTrace, svcEx.ActualExceptionStackTrace);
            Assert.Equal(serialized.Data, svcEx.ActualExceptionData);
            Assert.Null(svcEx.ActualInnerExceptions);
            Exception ignored;
            convertor.Verify(
                _ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out ignored),
                Times.Once);
            convertor.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
        }

        [Fact]
        public async Task TriesNextConvertorWhenPreviousReturnsFalse()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            var declining = new Mock<IExceptionConvertor>();
            Exception unused;
            _ = declining.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out unused)).Returns(false);
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);
            var sut = new ExceptionDeserializer([declining.Object, succeeding.Object]);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result.InnerException);
            declining.Verify(
                _ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out unused),
                Times.Once);
            declining.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
        }

        [Fact]
        public async Task TriesNextConvertorWhenPreviousThrows()
        {
            // Arrange
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                StackTrace = fuzzy.String(),
                Data = FuzzyData(),
            };
            var faulting = new Mock<IExceptionConvertor>();
            Exception unused;
            _ = faulting.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out unused)).Throws(new InvalidOperationException(fuzzy.String()));
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => Matches(e, serialized)),
                out converted)).Returns(true);
            var sut = new ExceptionDeserializer([faulting.Object, succeeding.Object]);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result.InnerException);
            faulting.Verify(
                _ => _.TryConvertFromServiceException(It.Is<ServiceException>(e => Matches(e, serialized)), out unused),
                Times.Once);
            faulting.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out unused), Times.Once);
        }

        [Fact]
        public async Task ThrowsServiceExceptionWrappingDeserializationFailureWhenStreamIsNotDeserializable()
        {
            byte[] garbage = [0x01, 0x02, 0x03, 0x04];
            Exception expected = CaptureDeserializationException(garbage);
            using var stream = new MemoryStream(garbage);

            ServiceException svcEx = await Assert.ThrowsAsync<ServiceException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Equal(expected.GetType().FullName, svcEx.ActualExceptionType);
            Assert.Contains(expected.GetType().FullName, svcEx.Message);
            Assert.Contains(expected.Message, svcEx.Message);
        }

        [Fact]
        public async Task ThrowsServiceExceptionWrappingDeserializationFailureWhenRemoteExceptionIsMalformed()
        {
            // Arrange - a null entry in InnerExceptions causes FromRemoteException2 to dereference null
            // after the stream deserializes successfully, exercising this entry point's own catch block.
            var serialized = new RemoteException2
            {
                Type = fuzzy.String(),
                Message = fuzzy.String(),
                InnerExceptions = [null],
            };
            var expected = new NullReferenceException();
            using Stream stream = SerializeRemoteException(serialized);

            // Act
            ServiceException svcEx = await Assert.ThrowsAsync<ServiceException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            // Assert
            Assert.Equal(expected.GetType().FullName, svcEx.ActualExceptionType);
            Assert.Contains(expected.GetType().FullName, svcEx.Message);
            Assert.Contains(expected.Message, svcEx.Message);
        }

        static Exception CaptureDeserializationException(byte[] buffer)
        {
            var serializer = new DataContractSerializer(typeof(RemoteException2));
            using var reader = XmlDictionaryReader.CreateBinaryReader(buffer, XmlDictionaryReaderQuotas.Max);
            return Assert.ThrowsAny<Exception>(() => serializer.ReadObject(reader));
        }

        static Stream SerializeRemoteException(RemoteException2 serialized)
        {
            var serializer = new DataContractSerializer(typeof(RemoteException2));
            var stream = new MemoryStream();
            WriteObject(stream, serializer, serialized);
            stream.Position = 0;
            return stream;
        }

        static void WriteObject(Stream stream, DataContractSerializer serializer, RemoteException2 serialized)
        {
            using var writer = XmlDictionaryWriter.CreateBinaryWriter(stream, null, null, ownsStream: false);
            serializer.WriteObject(writer, serialized);
        }
    }

    static Dictionary<string, string> FuzzyData() => new() { [fuzzy.String()] = fuzzy.String() };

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
}
