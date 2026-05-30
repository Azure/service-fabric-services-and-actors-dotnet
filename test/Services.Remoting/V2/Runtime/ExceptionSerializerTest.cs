// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Xml;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;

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
        readonly Exception exception = new(fuzzy.String());

        [Fact]
        public void PropagatesFieldsFromConvertedServiceException()
        {
            ServiceException converted = new(fuzzy.String(), fuzzy.String())
            {
                ActualExceptionStackTrace = fuzzy.String(),
                ActualExceptionData = new Dictionary<string, string> { [fuzzy.String()] = fuzzy.String() },
            };
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(exception, out converted)).Returns(true);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(exception);

            Assert.Equal(converted.ActualExceptionType, result.Type);
            Assert.Equal(converted.Message, result.Message);
            Assert.Equal(converted.ActualExceptionStackTrace, result.StackTrace);
            Assert.Same(converted.ActualExceptionData, result.Data);
            convertor.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted), Times.Once);
        }

        [Fact]
        public void TriesNextConvertorWhenPreviousReturnsFalse()
        {
            var original = new Exception(fuzzy.String());
            var declining = new Mock<IExceptionConvertor>();
            ServiceException declined = null;
            _ = declining.Setup(_ => _.TryConvertToServiceException(original, out declined))
                .Returns(false);
            var succeeding = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertToServiceException(original, out converted))
                .Returns(true);
            var sut = new ExceptionSerializer(
                [declining.Object, succeeding.Object],
                new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(original);

            Assert.Equal(converted.ActualExceptionType, result.Type);
            Assert.Equal(converted.Message, result.Message);
            declining.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out declined), Times.Once);
            succeeding.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted), Times.Once);
        }

        [Fact]
        public void TriesNextConvertorWhenPreviousThrows()
        {
            var original = new Exception(fuzzy.String());
            var faulting = new Mock<IExceptionConvertor>();
            ServiceException ignored;
            _ = faulting.Setup(_ => _.TryConvertToServiceException(original, out ignored))
                .Throws(new InvalidOperationException(fuzzy.String()));
            var succeeding = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertToServiceException(original, out converted))
                .Returns(true);
            var sut = new ExceptionSerializer(
                [faulting.Object, succeeding.Object],
                new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(original);

            Assert.Equal(converted.ActualExceptionType, result.Type);
            Assert.Equal(converted.Message, result.Message);
            faulting.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored), Times.Once);
            succeeding.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted), Times.Once);
        }

        [Fact]
        public void StopsConsultingConvertorsAfterFirstSuccess()
        {
            var original = new Exception(fuzzy.String());
            var succeeding = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = succeeding.Setup(_ => _.TryConvertToServiceException(original, out converted)).Returns(true);
            var unused1 = new Mock<IExceptionConvertor>(MockBehavior.Strict);
            var unused2 = new Mock<IExceptionConvertor>(MockBehavior.Strict);
            var sut = new ExceptionSerializer(
                [succeeding.Object, unused1.Object, unused2.Object],
                new FabricTransportRemotingListenerSettings());

            _ = sut.BuildRemoteException(original);

            ServiceException ignored = null;
            unused1.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored), Times.Never);
            unused2.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored), Times.Never);
        }

        [Fact]
        public void StopsConsultingConvertorsAfterFirstSuccessWithInnerExceptions()
        {
            var inner = new Exception(fuzzy.String());
            var original = new Exception(fuzzy.String(), inner);
            ServiceException originalConverted = new(original.GetType().FullName, original.Message);
            ServiceException innerConverted = new(inner.GetType().FullName, inner.Message);
            var succeeding = new Mock<IExceptionConvertor>();
            _ = succeeding.Setup(_ => _.TryConvertToServiceException(original, out originalConverted)).Returns(true);
            _ = succeeding.Setup(_ => _.TryConvertToServiceException(inner, out innerConverted)).Returns(true);
            _ = succeeding.Setup(_ => _.GetInnerExceptions(original)).Returns([inner]);
            var unused1 = new Mock<IExceptionConvertor>(MockBehavior.Strict);
            var unused2 = new Mock<IExceptionConvertor>(MockBehavior.Strict);
            var sut = new ExceptionSerializer(
                [succeeding.Object, unused1.Object, unused2.Object],
                new FabricTransportRemotingListenerSettings());

            _ = sut.BuildRemoteException(original);

            ServiceException ignored = null;
            unused1.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored), Times.Never);
            unused2.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored), Times.Never);
        }

        [Fact]
        public void TruncatesInnerExceptionChainAtRemotingExceptionDepth()
        {
            var settings = Mock.Of<IExceptionSerializerSettings>(_ => _.RemotingExceptionDepth == 2);
            var leaf = new Exception(fuzzy.String());
            var middle = new Exception(fuzzy.String(), leaf);
            var root = new Exception(fuzzy.String(), middle);
            ServiceException rootConverted = new(root.GetType().FullName, root.Message);
            ServiceException middleConverted = new(middle.GetType().FullName, middle.Message);
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(root, out rootConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertToServiceException(middle, out middleConverted)).Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(root)).Returns([middle]);
            var sut = new ExceptionSerializer([convertor.Object], settings);

            RemoteException2 result = sut.BuildRemoteException(root);

            Assert.Equal(root.Message, result.Message);
            RemoteException2 inner = Assert.Single(result.InnerExceptions);
            Assert.Equal(middle.Message, inner.Message);
            Assert.Null(inner.InnerExceptions);
            convertor.Verify(_ => _.GetInnerExceptions(It.IsAny<Exception>()), Times.Once);
        }

        [Fact]
        public void TruncatesInnerExceptionListAtRemotingExceptionDepth()
        {
            var settings = Mock.Of<IExceptionSerializerSettings>(_ => _.RemotingExceptionDepth == 2);
            var first = new Exception(fuzzy.String());
            var second = new Exception(fuzzy.String());
            var third = new Exception(fuzzy.String());
            var root = new Exception(fuzzy.String());
            ServiceException rootConverted = new(root.GetType().FullName, root.Message);
            ServiceException firstConverted = new(first.GetType().FullName, first.Message);
            ServiceException secondConverted = new(second.GetType().FullName, second.Message);
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(root, out rootConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertToServiceException(first, out firstConverted)).Returns(true);
            _ = convertor.Setup(_ => _.TryConvertToServiceException(second, out secondConverted)).Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(root)).Returns([first, second, third]);
            var sut = new ExceptionSerializer([convertor.Object], settings);

            RemoteException2 result = sut.BuildRemoteException(root);

            Assert.Collection(
                result.InnerExceptions,
                inner => Assert.Equal(first.Message, inner.Message),
                inner => Assert.Equal(second.Message, inner.Message));
            convertor.Verify(_ => _.GetInnerExceptions(It.IsAny<Exception>()), Times.Once);
        }

        [Fact]
        public void LeavesInnerExceptionsNullWhenConvertorReturnsEmptyInnerExceptionsArray()
        {
            var original = new Exception(fuzzy.String());
            var convertor = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = convertor.Setup(_ => _.TryConvertToServiceException(original, out converted)).Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(original)).Returns([]);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(original);

            Assert.Null(result.InnerExceptions);
            convertor.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted), Times.Once);
            convertor.Verify(_ => _.GetInnerExceptions(It.IsAny<Exception>()), Times.Once);
        }

        [Fact]
        public void LeavesInnerExceptionsNullWhenConvertorReturnsNullInnerExceptionsArray()
        {
            var original = new Exception(fuzzy.String());
            var convertor = new Mock<IExceptionConvertor>();
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            _ = convertor.Setup(_ => _.TryConvertToServiceException(original, out converted)).Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(original)).Returns((Exception[])null);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(original);

            Assert.Null(result.InnerExceptions);
            convertor.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted), Times.Once);
            convertor.Verify(_ => _.GetInnerExceptions(It.IsAny<Exception>()), Times.Once);
        }

        [Fact]
        public void LeavesInnerExceptionsNullWhenConvertedServiceExceptionHasEmptyInnerExceptionsList()
        {
            var original = new Exception(fuzzy.String());
            ServiceException converted = new(fuzzy.String(), fuzzy.String())
            {
                ActualInnerExceptions = [],
            };
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(original, out converted)).Returns(true);
            _ = convertor.Setup(_ => _.GetInnerExceptions(original)).Returns((Exception[])null);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            RemoteException2 result = sut.BuildRemoteException(original);

            Assert.Null(result.InnerExceptions);
            convertor.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted), Times.Once);
            convertor.Verify(_ => _.GetInnerExceptions(It.IsAny<Exception>()), Times.Once);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ToServiceException returns null when convertors is empty; ToRemoteException then dereferences it.
        public void ThrowsNullReferenceExceptionWhenConvertorsIsEmpty()
        {
            var sut = new ExceptionSerializer([], new FabricTransportRemotingListenerSettings());

            _ = Assert.Throws<NullReferenceException>(() => sut.BuildRemoteException(new Exception(fuzzy.String())));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ToServiceException returns null when every convertor returns false; ToRemoteException then dereferences it.
        public void ThrowsNullReferenceExceptionWhenEveryConvertorReturnsFalse()
        {
            var original = new Exception(fuzzy.String());
            var declining = new Mock<IExceptionConvertor>();
            ServiceException ignored = null;
            _ = declining.Setup(_ => _.TryConvertToServiceException(original, out ignored)).Returns(false);
            var sut = new ExceptionSerializer([declining.Object], new FabricTransportRemotingListenerSettings());

            _ = Assert.Throws<NullReferenceException>(() => sut.BuildRemoteException(original));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. BuildRemoteException does not validate exception; null propagates to convertors and ToServiceException's catch handler dereferences originalException.GetType().Name.
        public void ThrowsNullReferenceExceptionWhenExceptionIsNull()
        {
            ServiceException ignored = null;
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(null, out ignored)).Throws<InvalidOperationException>();
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            _ = Assert.Throws<NullReferenceException>(() => sut.BuildRemoteException(null));
        }
    }

    public sealed class Constructor : ExceptionSerializerTest
    {
        [Fact]
        public void ThrowsArgumentNullExceptionWhenSettingsIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(() => new ExceptionSerializer(convertors, null));
            Assert.Equal(nameof(settings), thrown.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ExceptionSerializer does not validate convertors.
        public void ThrowsArgumentNullExceptionWhenConvertorsIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(() => new ExceptionSerializer(null, settings));
            Assert.Equal(nameof(convertors), thrown.ParamName);
        }
    }

    public sealed class CreateDefault : ExceptionSerializerTest
    {
        readonly IEnumerable<IExceptionConvertor> exceptionConvertors = null;

        [Fact]
        public void ConsultsCustomConvertorsBeforeFallingThroughToDefaults()
        {
            // Custom convertor returns false so processing falls through to the appended defaults.
            var custom = new Mock<IExceptionConvertor>();
            ServiceException ignored;
            var original = new UnknownException(fuzzy.String());
            _ = custom.Setup(_ => _.TryConvertToServiceException(original, out ignored)).Returns(false);
            var sut = ExceptionSerializer.CreateDefault([custom.Object], settings);

            RemoteException2 result = sut.BuildRemoteException(original);

            custom.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out ignored), Times.Once);
            Assert.Equal(typeof(UnknownException).FullName, result.Type);
            Assert.Equal(original.Message, result.Message);
        }

        [Fact]
        public void UsesDefaultConvertorsIfNullPassed()
        {
            var sut = ExceptionSerializer.CreateDefault(exceptionConvertors, settings);
            var original = new UnknownException(fuzzy.String());

            RemoteException2 result = sut.BuildRemoteException(original);

            Assert.Equal(typeof(UnknownException).FullName, result.Type);
            Assert.Equal(original.Message, result.Message);
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenSettingsIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(
                () => ExceptionSerializer.CreateDefault(exceptionConvertors, null));
            Assert.Equal(nameof(settings), thrown.ParamName);
        }

        [Fact]
        public void UsesPassedSettings()
        {
            var settings = Mock.Of<IExceptionSerializerSettings>(_ => _.RemotingExceptionDepth == 1);
            var sut = ExceptionSerializer.CreateDefault(exceptionConvertors, settings);
            var root = new Exception(fuzzy.String(), new Exception(fuzzy.String()));

            RemoteException2 result = sut.BuildRemoteException(root);

            // Depth=1 from the passed settings truncates the inner exception.
            Assert.Null(result.InnerExceptions);
        }

        sealed class UnknownException(string message) : Exception(message) { }
    }

    public sealed class SerializeRemoteException : ExceptionSerializerTest
    {
        readonly Exception exception = new(fuzzy.String());

        [Fact]
        public void ReturnsSingleSegmentDeserializableAsRemoteException2()
        {
            ServiceException converted = new(fuzzy.String(), fuzzy.String());
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(exception, out converted)).Returns(true);
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            List<ArraySegment<byte>> segments = sut.SerializeRemoteException(exception);

            ArraySegment<byte> segment = Assert.Single(segments);
            Assert.NotEqual(0, segment.Count);
            RemoteException2 actual = Deserialize(segment);
            Assert.Equal(converted.ActualExceptionType, actual.Type);
            Assert.Equal(converted.Message, actual.Message);
            convertor.Verify(_ => _.TryConvertToServiceException(It.IsAny<Exception>(), out converted), Times.Once);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. SerializeRemoteException does not validate exception; null propagates to BuildRemoteException and ToServiceException's catch handler dereferences originalException.GetType().Name.
        public void ThrowsNullReferenceExceptionWhenExceptionIsNull()
        {
            ServiceException ignored = null;
            var convertor = new Mock<IExceptionConvertor>();
            _ = convertor.Setup(_ => _.TryConvertToServiceException(null, out ignored)).Throws<InvalidOperationException>();
            var sut = new ExceptionSerializer([convertor.Object], new FabricTransportRemotingListenerSettings());

            _ = Assert.Throws<NullReferenceException>(() => sut.SerializeRemoteException(null));
        }

        static RemoteException2 Deserialize(ArraySegment<byte> segment)
        {
            var serializer = new DataContractSerializer(typeof(RemoteException2));
            using var stream = new MemoryStream(segment.Array, segment.Offset, segment.Count);
            using var reader = XmlDictionaryReader.CreateBinaryReader(stream, XmlDictionaryReaderQuotas.Max);
            return (RemoteException2)serializer.ReadObject(reader);
        }
    }
}
