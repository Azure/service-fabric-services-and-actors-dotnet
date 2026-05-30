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

    // Custom delegates required to Callback-capture arguments of methods with `out` parameters.
    delegate void TryConvertCallback(ServiceException serviceException, out Exception actualException);
    delegate void TryConvertWithInnerCallback(ServiceException serviceException, Exception innerException, out Exception actualException);
    delegate void TryConvertWithInnersCallback(ServiceException serviceException, Exception[] innerExceptions, out Exception actualException);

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
            ServiceException actual = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actual = e; result = converted; }))
                .Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            AssertEqual(serialized, actual);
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
            ServiceException actual = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actual = e; result = converted; }))
                .Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            AssertEqual(serialized, actual);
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
            ServiceException actualInner = null;
            ServiceException actualOuter = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out innerConverted))
                .Callback(new TryConvertCallback((e, out result) => { actualInner = e; result = innerConverted; }))
                .Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), innerConverted, out outerConverted))
                .Callback(new TryConvertWithInnerCallback((e, _, out result) => { actualOuter = e; result = outerConverted; }))
                .Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(outerConverted, ((AggregateException)result).InnerException);
            AssertEqual(serialized.InnerExceptions[0], actualInner);
            AssertEqual(serialized, actualOuter);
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
            string firstMessage = fuzzy.String();
            string secondMessage = firstMessage + " " + fuzzy.String();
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
                        Message = firstMessage,
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = secondMessage,
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                ],
            };
            ServiceException actualFirst = null;
            ServiceException actualSecond = null;
            ServiceException actualOuter = null;
            Exception[] actualInners = null;
            // Dispatch by unique fuzzy Message: the same overload is invoked twice with different ServiceExceptions.
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => e.Message == serialized.InnerExceptions[0].Message),
                out firstConverted))
                .Callback(new TryConvertCallback((e, out result) => { actualFirst = e; result = firstConverted; }))
                .Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => e.Message == serialized.InnerExceptions[1].Message),
                out secondConverted))
                .Callback(new TryConvertCallback((e, out result) => { actualSecond = e; result = secondConverted; }))
                .Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.IsAny<ServiceException>(),
                It.IsAny<Exception[]>(),
                out outerConverted))
                .Callback(new TryConvertWithInnersCallback((e, inners, out result) =>
                {
                    actualOuter = e;
                    actualInners = inners;
                    result = outerConverted;
                }))
                .Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(outerConverted, ((AggregateException)result).InnerException);
            AssertEqual(serialized.InnerExceptions[0], actualFirst);
            AssertEqual(serialized.InnerExceptions[1], actualSecond);
            AssertEqual(serialized, actualOuter);
            Assert.Equal([firstConverted, secondConverted], actualInners);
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
            Exception ignored = null;
            ServiceException actual = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored))
                .Callback(new TryConvertCallback((e, out result) => { actual = e; result = null; }))
                .Returns(false);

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
            AssertEqual(serialized, actual);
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
            ServiceException actual = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actual = e; result = converted; }))
                .Returns(true);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, result);
            AssertEqual(serialized, actual);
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

            // Act
            var result = (ServiceException)sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Equal(typeof(NullReferenceException).FullName, result.ActualExceptionType);
            Assert.Contains(typeof(NullReferenceException).FullName, result.Message);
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
            Exception ignored = null;
            ServiceException actualDeclining = null;
            _ = declining.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored))
                .Callback(new TryConvertCallback((e, out result) => { actualDeclining = e; result = null; }))
                .Returns(false);
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            ServiceException actualSucceeding = null;
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actualSucceeding = e; result = converted; }))
                .Returns(true);
            var sut = new ExceptionDeserializer([declining.Object, succeeding.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            AssertEqual(serialized, actualDeclining);
            AssertEqual(serialized, actualSucceeding);
            declining.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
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
            Exception ignored = null;
            ServiceException actualFaulting = null;
            _ = faulting.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored))
                .Callback(new TryConvertCallback((e, out result) => { actualFaulting = e; result = null; }))
                .Throws(new InvalidOperationException(fuzzy.String()));
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            ServiceException actualSucceeding = null;
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actualSucceeding = e; result = converted; }))
                .Returns(true);
            var sut = new ExceptionDeserializer([faulting.Object, succeeding.Object]);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Assert.Same(converted, ((AggregateException)result).InnerException);
            AssertEqual(serialized, actualFaulting);
            AssertEqual(serialized, actualSucceeding);
            faulting.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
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
            ServiceException actual = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actual = e; result = converted; }))
                .Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result.InnerException);
            AssertEqual(serialized, actual);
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
            ServiceException actualInner = null;
            ServiceException actualOuter = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out innerConverted))
                .Callback(new TryConvertCallback((e, out result) => { actualInner = e; result = innerConverted; }))
                .Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), innerConverted, out outerConverted))
                .Callback(new TryConvertWithInnerCallback((e, _, out result) => { actualOuter = e; result = outerConverted; }))
                .Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(outerConverted, result.InnerException);
            AssertEqual(serialized.InnerExceptions[0], actualInner);
            AssertEqual(serialized, actualOuter);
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
            string firstMessage = fuzzy.String();
            string secondMessage = firstMessage + " " + fuzzy.String();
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
                        Message = firstMessage,
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                    new RemoteException2
                    {
                        Type = fuzzy.String(),
                        Message = secondMessage,
                        StackTrace = fuzzy.String(),
                        Data = FuzzyData(),
                    },
                ],
            };
            ServiceException actualFirst = null;
            ServiceException actualSecond = null;
            ServiceException actualOuter = null;
            Exception[] actualInners = null;
            // Dispatch by unique fuzzy Message: the same overload is invoked twice with different ServiceExceptions.
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => e.Message == serialized.InnerExceptions[0].Message),
                out firstConverted))
                .Callback(new TryConvertCallback((e, out result) => { actualFirst = e; result = firstConverted; }))
                .Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.Is<ServiceException>(e => e.Message == serialized.InnerExceptions[1].Message),
                out secondConverted))
                .Callback(new TryConvertCallback((e, out result) => { actualSecond = e; result = secondConverted; }))
                .Returns(true);
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(
                It.IsAny<ServiceException>(),
                It.IsAny<Exception[]>(),
                out outerConverted))
                .Callback(new TryConvertWithInnersCallback((e, inners, out result) =>
                {
                    actualOuter = e;
                    actualInners = inners;
                    result = outerConverted;
                }))
                .Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(outerConverted, result.InnerException);
            AssertEqual(serialized.InnerExceptions[0], actualFirst);
            AssertEqual(serialized.InnerExceptions[1], actualSecond);
            AssertEqual(serialized, actualOuter);
            Assert.Equal([firstConverted, secondConverted], actualInners);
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
            ServiceException actual = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actual = e; result = converted; }))
                .Returns(true);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result);
            AssertEqual(serialized, actual);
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
            Exception ignored = null;
            ServiceException actual = null;
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored))
                .Callback(new TryConvertCallback((e, out result) => { actual = e; result = null; }))
                .Returns(false);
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
            AssertEqual(serialized, actual);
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
            Exception ignored = null;
            ServiceException actualDeclining = null;
            _ = declining.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored))
                .Callback(new TryConvertCallback((e, out result) => { actualDeclining = e; result = null; }))
                .Returns(false);
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            ServiceException actualSucceeding = null;
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actualSucceeding = e; result = converted; }))
                .Returns(true);
            var sut = new ExceptionDeserializer([declining.Object, succeeding.Object]);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result.InnerException);
            AssertEqual(serialized, actualDeclining);
            AssertEqual(serialized, actualSucceeding);
            declining.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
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
            Exception ignored = null;
            ServiceException actualFaulting = null;
            _ = faulting.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored))
                .Callback(new TryConvertCallback((e, out result) => { actualFaulting = e; result = null; }))
                .Throws(new InvalidOperationException(fuzzy.String()));
            var succeeding = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            ServiceException actualSucceeding = null;
            _ = succeeding.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted))
                .Callback(new TryConvertCallback((e, out result) => { actualSucceeding = e; result = converted; }))
                .Returns(true);
            var sut = new ExceptionDeserializer([faulting.Object, succeeding.Object]);
            using Stream stream = SerializeRemoteException(serialized);

            // Act & Assert
            AggregateException result = await Assert.ThrowsAsync<AggregateException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.Same(converted, result.InnerException);
            AssertEqual(serialized, actualFaulting);
            AssertEqual(serialized, actualSucceeding);
            faulting.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
            succeeding.Verify(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out ignored), Times.Once);
        }

        [Fact]
        public async Task ThrowsServiceExceptionWrappingDeserializationFailureWhenStreamIsNotDeserializable()
        {
            byte[] garbage = [0x01, 0x02, 0x03, 0x04];
            using var stream = new MemoryStream(garbage);

            ServiceException svcEx = await Assert.ThrowsAsync<ServiceException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Assert.False(string.IsNullOrEmpty(svcEx.ActualExceptionType));
            Assert.StartsWith("Failed to deserialize and get remote exception", svcEx.Message);
            Assert.Contains(svcEx.ActualExceptionType, svcEx.Message);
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
            using Stream stream = SerializeRemoteException(serialized);

            // Act
            ServiceException svcEx = await Assert.ThrowsAsync<ServiceException>(
                () => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            // Assert
            Assert.Equal(typeof(NullReferenceException).FullName, svcEx.ActualExceptionType);
            Assert.Contains(typeof(NullReferenceException).FullName, svcEx.Message);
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

    static Dictionary<string, string> FuzzyData() => fuzzy.Dictionary(fuzzy.String, fuzzy.String);

    static void AssertEqual(RemoteException2 expected, ServiceException actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Type, actual.ActualExceptionType);
        Assert.Equal(expected.Message, actual.Message);
        Assert.Equal(expected.StackTrace, actual.ActualExceptionStackTrace);
        AssertDataEqual(expected.Data, actual.ActualExceptionData);
        AssertInnerExceptionsEqual(expected.InnerExceptions, actual.ActualInnerExceptions);
    }

    static void AssertDataEqual(IDictionary<string, string> expected, IDictionary<string, string> actual)
    {
        if (expected == null)
        {
            Assert.Null(actual);
            return;
        }
        Assert.NotNull(actual);
        Assert.Equal(expected.Count, actual.Count);
        foreach (KeyValuePair<string, string> kvp in expected)
        {
            Assert.True(actual.TryGetValue(kvp.Key, out string v), $"Missing key '{kvp.Key}'");
            Assert.Equal(kvp.Value, v);
        }
    }

    static void AssertInnerExceptionsEqual(IList<RemoteException2> expected, IList<ServiceException> actual)
    {
        if (expected == null || expected.Count == 0)
        {
            Assert.True(actual == null || actual.Count == 0);
            return;
        }
        Assert.NotNull(actual);
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
            AssertEqual(expected[i], actual[i]);
    }
}
