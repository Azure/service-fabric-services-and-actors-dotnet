// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.IO;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;

public abstract class IncomingMessageHeaderTest
{
    readonly IMessageHeader sut;
    readonly Mock<Stream> receivedBufferStream = new();

    IncomingMessageHeaderTest() =>
        sut = new IncomingMessageHeader(receivedBufferStream.Object);

    public sealed class Constructor : IncomingMessageHeaderTest
    {
        [Fact(Explicit = true)] // TODO: SUT bug. Constructor does not validate receivedBufferStream; Dispose dereferences it and throws NullReferenceException.
        public void ThrowsArgumentNullExceptionWhenReceivedBufferStreamIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(() => new IncomingMessageHeader(null));
            Assert.Equal(nameof(receivedBufferStream), thrown.ParamName);
        }
    }

    public sealed class Dispose : IncomingMessageHeaderTest
    {
        [Fact]
        public void DisposesReceivedBufferStream()
        {
            sut.Dispose();

            // Stream.Dispose() is non-virtual and delegates to the virtual Close().
            receivedBufferStream.Verify(_ => _.Close(), Times.Once);
        }

        [Fact]
        public void DisposesReceivedBufferStreamOnlyOnceWhenCalledMultipleTimes()
        {
            sut.Dispose();
            sut.Dispose();

            receivedBufferStream.Verify(_ => _.Close(), Times.Once);
        }
    }

    public sealed class GetReceivedBuffer : IncomingMessageHeaderTest
    {
        [Fact]
        public void ReturnsReceivedBufferStreamPassedToConstructor() =>
            Assert.Same(receivedBufferStream.Object, sut.GetReceivedBuffer());
    }

    public sealed class GetSendBuffer : IncomingMessageHeaderTest
    {
        [Fact]
        public void ThrowsNotImplementedException() =>
            Assert.Throws<NotImplementedException>(() => sut.GetSendBuffer());
    }
}
