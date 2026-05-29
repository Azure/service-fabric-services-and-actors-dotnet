// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.Threading.Tasks;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Moq;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting;

public abstract class ExceptionDeserializerTest
{
    readonly ExceptionDeserializer sut;

    // Constructor parameters
    readonly IEnumerable<IExceptionConvertor> convertors =
    [
        new SystemExceptionConvertor(),
        new FabricExceptionConvertor(),
    ];

    // Test fixture
    readonly V2.Runtime.ExceptionSerializer exceptionSerializer = V2.Runtime.ExceptionSerializer
        .CreateDefault([], Mock.Of<V2.Runtime.IExceptionSerializerSettings>());

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ExceptionDeserializerTest() => sut = new ExceptionDeserializer(convertors);

    public sealed class Constructor : ExceptionDeserializerTest
    {
        [Fact]
        public void UsesProvidedExceptionConvertors()
        {
            // Arrange
            var convertor = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = convertor.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted)).Returns(true);
            var sut = new ExceptionDeserializer([convertor.Object]);

            RemoteException2 serialized = exceptionSerializer.BuildRemoteException(new UnknownException(fuzzy.String()));

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Exception inner = Assert.IsType<AggregateException>(result).Flatten().InnerException;
            Assert.Same(converted, inner);
        }
    }

    public sealed class CreateDefault : ExceptionDeserializerTest
    {
        [Fact]
        public void InvokesCustomConvertorsBeforeDefaults()
        {
            // Arrange
            var custom = new Mock<IExceptionConvertor>();
            Exception converted = new InvalidOperationException(fuzzy.String());
            _ = custom.Setup(_ => _.TryConvertFromServiceException(It.IsAny<ServiceException>(), out converted)).Returns(true);
            var sut = ExceptionDeserializer.CreateDefault([custom.Object]);

            // Default FabricExceptionConvertor would otherwise handle this type.
            RemoteException2 serialized = exceptionSerializer.BuildRemoteException(new FabricInsufficientMaxLoadCapacityException(fuzzy.String()));

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert
            Exception inner = Assert.IsType<AggregateException>(result).Flatten().InnerException;
            Assert.Same(converted, inner);
        }

        [Fact]
        public void UsesDefaultConvertorsWhenNullPassed()
        {
            // Arrange
            var original = new FabricInsufficientMaxLoadCapacityException(fuzzy.String());
            RemoteException2 serialized = exceptionSerializer.BuildRemoteException(original);
            var sut = ExceptionDeserializer.CreateDefault(null);

            // Act
            Exception result = sut.ConvertRemoteException(serialized);

            // Assert - default FabricExceptionConvertor reconstructs the original exception type.
            Exception inner = Assert.IsType<AggregateException>(result).Flatten().InnerException;
            _ = Assert.IsType<FabricInsufficientMaxLoadCapacityException>(inner);
            Assert.Equal(original.Message, inner.Message);
        }
    }

    public sealed class ConvertRemoteException : ExceptionDeserializerTest
    {
        [Fact]
        public void ReturnsOriginalExceptionIfItIsKnownExceptionType()
        {
            // Arrange
            var originalException = new FabricInsufficientMaxLoadCapacityException(fuzzy.String());

            RemoteException2 serializedException = exceptionSerializer.BuildRemoteException(originalException);

            // Act
            Exception resultException = sut.ConvertRemoteException(serializedException);

            // Assert
            _ = Assert.IsType<AggregateException>(resultException);
            Exception innerException = ((AggregateException)resultException).Flatten().InnerException;
            _ = Assert.IsType<FabricInsufficientMaxLoadCapacityException>(innerException);
            Assert.Equal(originalException.Message, innerException.Message);
        }

        [Fact]
        public void ReturnsServiceExceptionForUnknownExceptions()
        {
            // Arrange
            var originalException = new UnknownException(fuzzy.String());

            RemoteException2 serializedException = exceptionSerializer.BuildRemoteException(originalException);

            // Act
            Exception resultException = sut.ConvertRemoteException(serializedException);

            // Assert
            _ = Assert.IsType<AggregateException>(resultException);
            Exception innerException = ((AggregateException)resultException).Flatten().InnerException;
            _ = Assert.IsType<ServiceException>(innerException);
            Assert.Equal(originalException.Message, innerException.Message);
        }
    }

    public sealed class DeserializeRemoteExceptionAndThrowAsync : ExceptionDeserializerTest
    {
        [Fact]
        public async Task ThrowsOriginalExceptionIfItIsKnownExceptionTypeAsync()
        {
            // Arrange
            var originalException = new FabricInsufficientMaxLoadCapacityException(fuzzy.String());

            List<ArraySegment<byte>> serializedException = exceptionSerializer.SerializeRemoteException(originalException);
            var stream = new SegmentedReadMemoryStream(serializedException);

            // Act & Assert
            AggregateException exception = await Assert.ThrowsAsync<AggregateException>(async () => await sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Exception innerException = exception.Flatten().InnerException;
            _ = Assert.IsType<FabricInsufficientMaxLoadCapacityException>(innerException);
            Assert.Equal(originalException.Message, innerException.Message);
        }

        [Fact]
        public async Task ThrowsServiceExceptionForUnknownExceptions()
        {
            // Arrange
            var originalException = new UnknownException(fuzzy.String());

            List<ArraySegment<byte>> serializedException = exceptionSerializer.SerializeRemoteException(originalException);
            var stream = new SegmentedReadMemoryStream(serializedException);

            // Act & Assert
            AggregateException exception = await Assert.ThrowsAsync<AggregateException>(async () => await sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Exception innerException = exception.Flatten().InnerException;
            _ = Assert.IsType<ServiceException>(innerException);
            Assert.Equal(originalException.Message, innerException.Message);
        }
    }

    class UnknownException(string message) : Exception(message) { }
}
