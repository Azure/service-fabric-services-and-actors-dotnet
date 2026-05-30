// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Xml;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Fuzzy;
using Inspector;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting;

public abstract class ExceptionSerializerTest
{
    // Test fixture
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public class Constructor : ExceptionSerializerTest
    {
        [Fact]
        public void UsesProvidedExceptionConvertors()
        {
            // Arrange
            var customConvertors = new List<IExceptionConvertor> { new SystemExceptionConvertor() };
            var serializer = new ExceptionSerializer(customConvertors, new FabricTransportRemotingListenerSettings());

            // Assert
            Assert.Same(customConvertors, serializer.Field<IEnumerable<IExceptionConvertor>>().Value);
        }
    }

    public class CreateDefault : ExceptionSerializerTest
    {
        [Fact]
        public void AppendsDefaultConvertorsToCustomList()
        {
            // Arrange
            var customConvertors = new List<IExceptionConvertor> { new FabricExceptionConvertor() };

            // Act
            var serializer = ExceptionSerializer.CreateDefault(customConvertors, new FabricTransportRemotingListenerSettings());

            // Assert
            IEnumerable<IExceptionConvertor> actualConvertors = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;
            Assert.Equal(4, actualConvertors.Count());
            _ = Assert.IsType<FabricExceptionConvertor>(actualConvertors.ElementAt(0)); // custom
            _ = Assert.IsType<SystemExceptionConvertor>(actualConvertors.ElementAt(1)); // default
            _ = Assert.IsType<FabricExceptionConvertor>(actualConvertors.ElementAt(2)); // default
            _ = Assert.IsType<DefaultExceptionConvertor>(actualConvertors.ElementAt(3)); // default
        }

        [Fact]
        public void UsesDefaultConvertorsIfNullPassed()
        {
            // Arrange
            var expectedConvertors = new List<IExceptionConvertor>
            {
                new SystemExceptionConvertor(),
                new FabricExceptionConvertor(),
                new DefaultExceptionConvertor()
            };

            // Act
            var serializer = ExceptionSerializer.CreateDefault(null, new FabricTransportRemotingListenerSettings());

            // Assert
            IEnumerable<IExceptionConvertor> actualConvertors = serializer.Field<IEnumerable<IExceptionConvertor>>().Value;
            Assert.Equal(expectedConvertors.Count, actualConvertors.Count());
            for (int i = 0; i < expectedConvertors.Count; i++)
            {
                Assert.IsType(expectedConvertors[i].GetType(), actualConvertors.ElementAt(i));
            }
        }

        [Fact]
        public void UsesPassedRemotingListenerSettings()
        {
            var expectedSettings = new FabricTransportRemotingListenerSettings();

            var serializer = ExceptionSerializer.CreateDefault(null, expectedSettings);

            Assert.Same(expectedSettings, serializer.Field<IExceptionSerializerSettings>().Value);
        }
    }

    public class BuildRemoteException : ExceptionSerializerTest
    {
        [Fact]
        public void BuildsOriginalExceptionIfItIsKnownExceptionType()
        {
            // Arrange
            var exceptionSerializer = ExceptionSerializer.CreateDefault([], new FabricTransportRemotingListenerSettings());
            var exceptionDeserializer = Remoting.V2.Client.ExceptionDeserializer.CreateDefault([]);
            var originalException = new FabricInsufficientMaxLoadCapacityException(fuzzy.String());

            // Act
            RemoteException2 serializedException = exceptionSerializer.BuildRemoteException(originalException);

            // Assert
            Exception resultException = exceptionDeserializer.ConvertRemoteException(serializedException);
            _ = Assert.IsType<AggregateException>(resultException);
            Exception innerException = ((AggregateException)resultException).Flatten().InnerException;
            _ = Assert.IsType<FabricInsufficientMaxLoadCapacityException>(innerException);
            Assert.Equal(originalException.Message, innerException.Message);
        }

        [Fact]
        public void BuildsServiceExceptionIfItIsNotKnownExceptionType()
        {
            // Arrange
            var exceptionSerializer = ExceptionSerializer.CreateDefault([], new FabricTransportRemotingListenerSettings());
            var exceptionDeserializer = Remoting.V2.Client.ExceptionDeserializer.CreateDefault([]);
            var originalException = new UnknownException(fuzzy.String());

            // Act
            RemoteException2 serializedException = exceptionSerializer.BuildRemoteException(originalException);

            // Assert
            Exception resultException = exceptionDeserializer.ConvertRemoteException(serializedException);
            _ = Assert.IsType<AggregateException>(resultException);
            Exception innerException = ((AggregateException)resultException).Flatten().InnerException;
            _ = Assert.IsType<ServiceException>(innerException);
            Assert.Equal(originalException.Message, innerException.Message);
        }
    }
    
    public class SerializeRemoteException : ExceptionSerializerTest
    {
        readonly ExceptionSerializer sut = ExceptionSerializer.CreateDefault([], new FabricTransportRemotingListenerSettings());

        [Fact]
        public void ReturnsSingleSegmentDeserializableAsRemoteException2()
        {
            var originalException = new FabricInsufficientMaxLoadCapacityException(fuzzy.String());
            RemoteException2 expected = sut.BuildRemoteException(originalException);

            List<ArraySegment<byte>> segments = sut.SerializeRemoteException(originalException);

            ArraySegment<byte> segment = Assert.Single(segments);
            Assert.NotEqual(0, segment.Count);
            RemoteException2 actual = Deserialize(segment);
            Assert.Equal(expected.Type, actual.Type);
            Assert.Equal(expected.Message, actual.Message);
        }

        static RemoteException2 Deserialize(ArraySegment<byte> segment)
        {
            var serializer = new DataContractSerializer(typeof(RemoteException2));
            using var stream = new MemoryStream(segment.Array, segment.Offset, segment.Count);
            using var reader = XmlDictionaryReader.CreateBinaryReader(stream, XmlDictionaryReaderQuotas.Max);
            return (RemoteException2)serializer.ReadObject(reader);
        }
    }

    class UnknownException(string message) : Exception(message) { }
}
