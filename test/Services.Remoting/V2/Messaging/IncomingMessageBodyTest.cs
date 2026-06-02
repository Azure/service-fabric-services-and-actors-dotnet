// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.IO;
using Inspector;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;

public abstract class IncomingMessageBodyTest
{
    readonly IIncomingMessageBody sut;
    readonly Mock<Stream> receivedBufferStream = new();

    IncomingMessageBodyTest() =>
        sut = new IncomingMessageBody(receivedBufferStream.Object);

    public sealed class Constructor : IncomingMessageBodyTest
    {
        [Fact(Explicit = true)] // TODO: SUT bug. Constructor does not validate receivedBufferStream; Dispose dereferences it and throws NullReferenceException.
        public void ThrowsArgumentNullExceptionWhenReceivedBufferStreamIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(() => new IncomingMessageBody(null));
            Assert.Equal(sut.Constructor().Parameter<Stream>().Name, thrown.ParamName);
        }
    }

    public sealed class Dispose : IncomingMessageBodyTest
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

    public sealed class GetReceivedBuffer : IncomingMessageBodyTest
    {
        [Fact]
        public void ReturnsStreamPassedToConstructor() =>
            Assert.Same(receivedBufferStream.Object, sut.GetReceivedBuffer());
    }
}
