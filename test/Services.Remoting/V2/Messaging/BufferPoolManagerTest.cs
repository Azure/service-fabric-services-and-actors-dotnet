// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using Fuzzy;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;

public abstract class BufferPoolManagerTest
{
    readonly IBufferPoolManager sut;

    // Constructor parameters
    readonly int segmentSize = fuzzy.Int32().Between(1, 4096);
    readonly int bufferLimit = fuzzy.Int32().Between(1, 8);

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    BufferPoolManagerTest() =>
        sut = new BufferPoolManager(segmentSize, bufferLimit);

    public sealed class ReturnBuffer : BufferPoolManagerTest
    {
        // Method parameters
        readonly IPooledBuffer buffer;

        readonly List<IPooledBuffer> extras = [];

        public ReturnBuffer()
        {
            buffer = sut.TakeBuffer();
            for (int i = 0; i < bufferLimit; i++)
                extras.Add(sut.TakeBuffer());
        }

        [Fact]
        public void ReturnsTrueWhenBufferLimitIsNotReached() =>
            Assert.True(sut.ReturnBuffer(buffer));

        [Fact]
        public void ReturnsFalseWhenBufferLimitIsReached()
        {
            foreach (IPooledBuffer extra in extras)
                _ = sut.ReturnBuffer(extra);

            Assert.False(sut.ReturnBuffer(buffer));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ReturnBuffer doesn't validate buffer; null causes NullReferenceException in bufferPool.Return.
        public void ThrowsArgumentNullExceptionWhenBufferIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => sut.ReturnBuffer(null));
            Assert.Equal(nameof(buffer), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ReturnBuffer doesn't validate buffer type; incompatible IPooledBuffer causes InvalidCastException.
        public void ThrowsArgumentExceptionWhenBufferIsIncompatibleType()
        {
            var incompatible = Mock.Of<IPooledBuffer>();
            var exception = Assert.Throws<ArgumentException>(() => sut.ReturnBuffer(incompatible));
            Assert.Equal(nameof(buffer), exception.ParamName);
        }
    }

    public sealed class TakeBuffer : BufferPoolManagerTest
    {
        [Fact]
        public void ReturnsBufferWithSegmentOfGivenSize()
        {
            IPooledBuffer result = sut.TakeBuffer();
            Assert.Equal(segmentSize, result.Value.Count);
            Assert.Equal(0, result.ContentLength);
        }

        [Fact]
        public void ReturnsBufferReturnedToPool()
        {
            IPooledBuffer expected = sut.TakeBuffer();
            expected.ContentLength = fuzzy.Int32().Between(1, expected.Value.Count);
            Assert.True(sut.ReturnBuffer(expected));

            IPooledBuffer actual = sut.TakeBuffer();

            Assert.Same(expected, actual);
            Assert.Equal(0, actual.ContentLength);
        }
    }
}
