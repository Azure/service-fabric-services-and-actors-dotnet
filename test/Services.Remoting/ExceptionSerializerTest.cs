// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Xml;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting;

public abstract class ExceptionSerializerTest
{
    readonly ExceptionSerializer sut;

    // Constructor parameters
    readonly IEnumerable<IExceptionConvertor> convertors = [];
    readonly IExceptionSerializerSettings settings = new FabricTransportRemotingListenerSettings();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ExceptionSerializerTest() => sut = new ExceptionSerializer(convertors, settings);

    public sealed class BuildRemoteException : ExceptionSerializerTest
    {
        [Fact]
        public void TruncatesInnerExceptionChainAtRemotingExceptionDepth()
        {
            var settings = new Mock<IExceptionSerializerSettings>();
            _ = settings.SetupGet(_ => _.RemotingExceptionDepth).Returns(2);
            var convertor = new Mock<IExceptionConvertor>();
            ServiceException placeholder;
            _ = convertor.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out placeholder))
                .Callback(new TryConvertCallback((e, out result) =>
                    result = new ServiceException(e.GetType().FullName, e.Message)))
                .Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(It.IsAny<Exception>()))
                .Returns<Exception>(e => e.InnerException == null ? null : [e.InnerException]);
            var leaf = new Exception(fuzzy.String());
            var middle = new Exception(fuzzy.String(), leaf);
            var root = new Exception(fuzzy.String(), middle);
            var sut = new ExceptionSerializer([convertor.Object], settings.Object);

            RemoteException2 result = sut.BuildRemoteException(root);

            Assert.Equal(root.Message, result.Message);
            RemoteException2 inner = Assert.Single(result.InnerExceptions);
            Assert.Equal(middle.Message, inner.Message);
            Assert.Null(inner.InnerExceptions);
            convertor.Verify(_ => _.GetInnerExceptions(leaf), Times.Never);
        }

        [Fact]
        public void TruncatesInnerExceptionListAtRemotingExceptionDepth()
        {
            var settings = new Mock<IExceptionSerializerSettings>();
            _ = settings.SetupGet(_ => _.RemotingExceptionDepth).Returns(2);
            var first = new Exception(fuzzy.String());
            var second = new Exception(fuzzy.String());
            var third = new Exception(fuzzy.String());
            var root = new AggregateException(first, second, third);
            var convertor = new Mock<IExceptionConvertor>();
            ServiceException placeholder;
            _ = convertor.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out placeholder))
                .Callback(new TryConvertCallback((e, out result) =>
                    result = new ServiceException(e.GetType().FullName, e.Message)))
                .Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(root)).Returns([first, second, third]);
            var sut = new ExceptionSerializer([convertor.Object], settings.Object);

            RemoteException2 result = sut.BuildRemoteException(root);

            Assert.Equal(2, result.InnerExceptions.Count);
            Assert.Equal(first.Message, result.InnerExceptions[0].Message);
            Assert.Equal(second.Message, result.InnerExceptions[1].Message);
        }

        [Fact]
        public void LeavesInnerExceptionsNullWhenConvertorReturnsEmptyInnerExceptionsArray()
        {
            var convertor = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = convertor.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted)).Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(It.IsAny<Exception>())).Returns([]);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(new Exception(fuzzy.String()));

            Assert.Null(result.InnerExceptions);
        }

        [Fact]
        public void PropagatesFieldsFromConvertedServiceException()
        {
            ServiceException converted = new(fuzzy.String(), fuzzy.String())
            {
                ActualExceptionStackTrace = fuzzy.String(),
                ActualExceptionData = new Dictionary<string, string> { [fuzzy.String()] = fuzzy.String() },
            };
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted)).Returns(true);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(new Exception(fuzzy.String()));

            Assert.Equal(converted.ActualExceptionType, result.Type);
            Assert.Equal(converted.Message, result.Message);
            Assert.Equal(converted.ActualExceptionStackTrace, result.StackTrace);
            Assert.Same(converted.ActualExceptionData, result.Data);
        }

        [Fact]
        public void TriesNextConvertorWhenPreviousThrows()
        {
            var faulting = new Mock<IExceptionConvertor>();
            ServiceException ignored;
            _ = faulting.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored))
                .Throws(new InvalidOperationException(fuzzy.String()));
            var succeeding = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted))
                .Returns(true);
            var sut = new ExceptionSerializer(
                [faulting.Object, succeeding.Object],
                new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(new Exception(fuzzy.String()));

            Assert.Equal(converted.ActualExceptionType, result.Type);
            Assert.Equal(converted.Message, result.Message);
        }

        [Fact]
        public void TriesNextConvertorWhenPreviousReturnsFalse()
        {
            var declining = new Mock<IExceptionConvertor>();
            ServiceException declined = null;
            _ = declining.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out declined))
                .Returns(false);
            var succeeding = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted))
                .Returns(true);
            var sut = new ExceptionSerializer(
                [declining.Object, succeeding.Object],
                new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(new Exception(fuzzy.String()));

            Assert.Equal(converted.ActualExceptionType, result.Type);
            Assert.Equal(converted.Message, result.Message);
        }

        // Custom delegate required to Callback-capture out parameter of TryConvertToServiceException.
        delegate void TryConvertCallback(Exception originalException, out ServiceException serviceException);
    }

    public sealed class Constructor : ExceptionSerializerTest
    {
        [Fact]
        public void ThrowsArgumentNullExceptionWhenSettingsIsNull()
        {
            var convertors = new List<IExceptionConvertor> { new SystemExceptionConvertor() };
            var thrown = Assert.Throws<ArgumentNullException>(() => new ExceptionSerializer(convertors, null));
            Assert.Equal(sut.Constructor().Parameter<IExceptionSerializerSettings>().Name, thrown.ParamName);
        }
    }

    public sealed class CreateDefault : ExceptionSerializerTest
    {
        [Fact]
        public void ConsultsCustomConvertorsBeforeFallingThroughToDefaults()
        {
            // Custom convertor returns false so processing falls through to the appended defaults.
            var custom = new Mock<IExceptionConvertor>();
            ServiceException ignored;
            _ = custom.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored)).Returns(false);
            var sut = ExceptionSerializer.CreateDefault(
                [custom.Object],
                new FabricTransportRemotingListenerSettings());
            var originalException = new UnknownException(fuzzy.String());

            RemoteException2 result = sut.BuildRemoteException(originalException);

            custom.Verify(_ => _.TryConvertToServiceException(originalException, out ignored), Times.Once);
            Assert.Equal(typeof(UnknownException).FullName, result.Type);
            Assert.Equal(originalException.Message, result.Message);
        }

        [Fact]
        public void UsesDefaultConvertorsIfNullPassed()
        {
            var sut = ExceptionSerializer.CreateDefault(null, new FabricTransportRemotingListenerSettings());
            var originalException = new UnknownException(fuzzy.String());

            RemoteException2 result = sut.BuildRemoteException(originalException);

            Assert.Equal(typeof(UnknownException).FullName, result.Type);
            Assert.Equal(originalException.Message, result.Message);
        }

        [Fact]
        public void UsesPassedRemotingListenerSettings()
        {
            var settings = new Mock<IExceptionSerializerSettings>();
            _ = settings.SetupGet(_ => _.RemotingExceptionDepth).Returns(1);
            var sut = ExceptionSerializer.CreateDefault(null, settings.Object);
            var root = new Exception(fuzzy.String(), new Exception(fuzzy.String()));

            RemoteException2 result = sut.BuildRemoteException(root);

            // Depth=1 from the passed settings truncates the inner exception.
            Assert.Null(result.InnerExceptions);
            settings.VerifyGet(_ => _.RemotingExceptionDepth, Times.AtLeastOnce);
        }
    }

    public sealed class DefaultRemotingExceptionDepth : ExceptionSerializerTest
    {
        [Fact]
        public void IsTwo() => Assert.Equal(2, ExceptionSerializer.DefaultRemotingExceptionDepth);
    }

    public sealed class SerializeRemoteException : ExceptionSerializerTest
    {
        [Fact]
        public void ReturnsSingleSegmentDeserializableAsRemoteException2()
        {
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted)).Returns(true);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            List<ArraySegment<byte>> segments = sut.SerializeRemoteException(new Exception(fuzzy.String()));

            ArraySegment<byte> segment = Assert.Single(segments);
            Assert.NotEqual(0, segment.Count);
            RemoteException2 actual = Deserialize(segment);
            Assert.Equal(converted.ActualExceptionType, actual.Type);
            Assert.Equal(converted.Message, actual.Message);
        }

        static RemoteException2 Deserialize(ArraySegment<byte> segment)
        {
            var serializer = new DataContractSerializer(typeof(RemoteException2));
            using var stream = new MemoryStream(segment.Array, segment.Offset, segment.Count);
            using var reader = XmlDictionaryReader.CreateBinaryReader(stream, XmlDictionaryReaderQuotas.Max);
            return (RemoteException2)serializer.ReadObject(reader);
        }
    }

    sealed class UnknownException(string message) : Exception(message) { }
}
