// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.IO;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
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
            var serializedException = new RemoteException2
            {
                Type = typeof(FabricInsufficientMaxLoadCapacityException).FullName,
                Message = fuzzy.String(),
                Data = FabricExceptionData(),
            };

            // Act
            Exception resultException = sut.ConvertRemoteException(serializedException);

            // Assert
            Exception innerException = Assert.IsType<AggregateException>(resultException).Flatten().InnerException;
            _ = Assert.IsType<FabricInsufficientMaxLoadCapacityException>(innerException);
            Assert.Equal(serializedException.Message, innerException.Message);
        }

        [Fact]
        public void ReturnsServiceExceptionForUnknownExceptions()
        {
            // Arrange
            var serializedException = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
            };

            // Act
            Exception resultException = sut.ConvertRemoteException(serializedException);

            // Assert
            Exception innerException = Assert.IsType<AggregateException>(resultException).Flatten().InnerException;
            ServiceException svcEx = Assert.IsType<ServiceException>(innerException);
            Assert.Equal(serializedException.Message, svcEx.Message);
            Assert.Equal(serializedException.Type, svcEx.ActualExceptionType);
        }
    }

    public sealed class DeserializeRemoteExceptionAndThrowAsync : ExceptionDeserializerTest
    {
        [Fact]
        public async Task ThrowsOriginalExceptionIfItIsKnownExceptionTypeAsync()
        {
            // Arrange
            var remoteException = new RemoteException2
            {
                Type = typeof(FabricInsufficientMaxLoadCapacityException).FullName,
                Message = fuzzy.String(),
                Data = FabricExceptionData(),
            };
            Stream stream = SerializeRemoteException(remoteException);

            // Act & Assert
            AggregateException exception = await Assert.ThrowsAsync<AggregateException>(() => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Exception innerException = exception.Flatten().InnerException;
            _ = Assert.IsType<FabricInsufficientMaxLoadCapacityException>(innerException);
            Assert.Equal(remoteException.Message, innerException.Message);
        }

        [Fact]
        public async Task ThrowsServiceExceptionForUnknownExceptions()
        {
            // Arrange
            var remoteException = new RemoteException2
            {
                Type = typeof(UnknownException).FullName,
                Message = fuzzy.String(),
            };
            Stream stream = SerializeRemoteException(remoteException);

            // Act & Assert
            AggregateException exception = await Assert.ThrowsAsync<AggregateException>(() => sut.DeserializeRemoteExceptionAndThrowAsync(stream));

            Exception innerException = exception.Flatten().InnerException;
            ServiceException svcEx = Assert.IsType<ServiceException>(innerException);
            Assert.Equal(remoteException.Message, svcEx.Message);
            Assert.Equal(remoteException.Type, svcEx.ActualExceptionType);
        }

        static Stream SerializeRemoteException(RemoteException2 remoteException)
        {
            var serializer = new DataContractSerializer(typeof(RemoteException2));
            var stream = new MemoryStream();
            using (var writer = XmlDictionaryWriter.CreateBinaryWriter(stream, null, null, ownsStream: false))
                serializer.WriteObject(writer, remoteException);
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

    class UnknownException(string message) : Exception(message) { }
}
