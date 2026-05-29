// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.IO;
using Fuzzy;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;

public abstract class DisposableStreamTest
{
    readonly Stream sut;

    // Constructor parameters
    readonly Mock<Stream> streamImplementation = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    DisposableStreamTest() =>
        sut = new DisposableStream(streamImplementation.Object);

    public sealed class CanRead : DisposableStreamTest
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ReturnsValueFromStreamImplementation(bool expected)
        {
            _ = streamImplementation.Setup(_ => _.CanRead).Returns(expected);
            Assert.Equal(expected, sut.CanRead);
        }
    }

    public sealed class CanSeek : DisposableStreamTest
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ReturnsValueFromStreamImplementation(bool expected)
        {
            _ = streamImplementation.Setup(_ => _.CanSeek).Returns(expected);
            Assert.Equal(expected, sut.CanSeek);
        }
    }

    public sealed class CanWrite : DisposableStreamTest
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ReturnsValueFromStreamImplementation(bool expected)
        {
            _ = streamImplementation.Setup(_ => _.CanWrite).Returns(expected);
            Assert.Equal(expected, sut.CanWrite);
        }
    }

    public sealed class Dispose : DisposableStreamTest
    {
        [Fact]
        public void DisposesStreamImplementation()
        {
            sut.Dispose();

            // Stream.Dispose() is non-virtual and delegates to the virtual Close().
            streamImplementation.Verify(_ => _.Close(), Times.Once);
        }

        [Fact]
        public void DisposesStreamImplementationOnlyOnceWhenCalledMultipleTimes()
        {
            sut.Dispose();
            sut.Dispose();

            streamImplementation.Verify(_ => _.Close(), Times.Once);
        }

        [Fact]
        public void DoesNotDisposeStreamImplementationWhenDisposingIsFalse()
        {
            var exposed = new ExposedDisposableStream(streamImplementation.Object);

            exposed.Dispose(false);

            streamImplementation.Verify(_ => _.Close(), Times.Never);
        }

        [Fact]
        public void DoesNotDisposeStreamImplementationOnSubsequentManagedDisposeAfterDisposingIsFalse()
        {
            var exposed = new ExposedDisposableStream(streamImplementation.Object);

            exposed.Dispose(false);
            exposed.Dispose();

            streamImplementation.Verify(_ => _.Close(), Times.Never);
        }

        sealed class ExposedDisposableStream(Stream streamImplementation) : DisposableStream(streamImplementation)
        {
            public new void Dispose(bool disposing) => base.Dispose(disposing);
        }
    }

    public sealed class Flush : DisposableStreamTest
    {
        [Fact]
        public void FlushesStreamImplementation()
        {
            sut.Flush();
            streamImplementation.Verify(_ => _.Flush(), Times.Once);
        }
    }

    public sealed class Length : DisposableStreamTest
    {
        [Fact]
        public void ReturnsValueFromStreamImplementation()
        {
            long expected = fuzzy.Int64();
            _ = streamImplementation.Setup(_ => _.Length).Returns(expected);

            Assert.Equal(expected, sut.Length);
        }
    }

    public sealed class Position : DisposableStreamTest
    {
        [Fact]
        public void GetReturnsValueFromStreamImplementation()
        {
            long expected = fuzzy.Int64();
            _ = streamImplementation.Setup(_ => _.Position).Returns(expected);

            Assert.Equal(expected, sut.Position);
        }

        [Fact]
        public void SetForwardsValueToStreamImplementation()
        {
            long value = fuzzy.Int64();

            sut.Position = value;

            streamImplementation.VerifySet(_ => _.Position = value, Times.Once);
            streamImplementation.VerifySet(_ => _.Position = It.IsAny<long>(), Times.Once);
        }
    }

    public sealed class Read : DisposableStreamTest
    {
        // Method parameters
        readonly byte[] buffer = fuzzy.Array(fuzzy.Byte);
        readonly int offset = fuzzy.Int32();
        readonly int count = fuzzy.Int32();

        [Fact]
        public void ReturnsValueFromStreamImplementation()
        {
            int expected = fuzzy.Int32();
            _ = streamImplementation.Setup(_ => _.Read(buffer, offset, count)).Returns(expected);

            int actual = sut.Read(buffer, offset, count);

            Assert.Equal(expected, actual);
            streamImplementation.Verify(_ => _.Read(buffer, offset, count), Times.Once);
            streamImplementation.Verify(
                _ => _.Read(It.IsAny<byte[]>(), It.IsAny<int>(), It.IsAny<int>()),
                Times.Once);
        }
    }

    public sealed class Seek : DisposableStreamTest
    {
        // Method parameters
        readonly long offset = fuzzy.Int64();
        readonly SeekOrigin origin = fuzzy.Enum<SeekOrigin>();

        [Fact]
        public void ReturnsValueFromStreamImplementation()
        {
            long expected = fuzzy.Int64();
            _ = streamImplementation.Setup(_ => _.Seek(offset, origin)).Returns(expected);

            long actual = sut.Seek(offset, origin);

            Assert.Equal(expected, actual);
            streamImplementation.Verify(_ => _.Seek(offset, origin), Times.Once);
            streamImplementation.Verify(
                _ => _.Seek(It.IsAny<long>(), It.IsAny<SeekOrigin>()),
                Times.Once);
        }
    }

    public sealed class SetLength : DisposableStreamTest
    {
        // Method parameters
        readonly long value = fuzzy.Int64();

        [Fact]
        public void ForwardsValueToStreamImplementation()
        {
            sut.SetLength(value);

            streamImplementation.Verify(_ => _.SetLength(value), Times.Once);
            streamImplementation.Verify(_ => _.SetLength(It.IsAny<long>()), Times.Once);
        }
    }

    public sealed class Write : DisposableStreamTest
    {
        // Method parameters
        readonly byte[] buffer = fuzzy.Array(fuzzy.Byte);
        readonly int offset = fuzzy.Int32();
        readonly int count = fuzzy.Int32();

        [Fact]
        public void ForwardsArgumentsToStreamImplementation()
        {
            sut.Write(buffer, offset, count);

            streamImplementation.Verify(_ => _.Write(buffer, offset, count), Times.Once);
            streamImplementation.Verify(
                _ => _.Write(It.IsAny<byte[]>(), It.IsAny<int>(), It.IsAny<int>()),
                Times.Once);
        }
    }
}
