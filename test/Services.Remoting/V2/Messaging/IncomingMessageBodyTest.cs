// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System.IO;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;

public abstract class IncomingMessageBodyTest
{
    readonly IIncomingMessageBody sut;

    // Constructor parameters
    readonly Mock<Stream> receivedBufferStream = new();

    IncomingMessageBodyTest() =>
        sut = new IncomingMessageBody(receivedBufferStream.Object);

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
