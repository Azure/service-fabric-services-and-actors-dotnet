// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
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

        public ReturnBuffer() =>
            buffer = sut.TakeBuffer();

        [Fact]
        public void ReturnsTrueWhenBufferLimitIsNotReached() =>
            Assert.True(sut.ReturnBuffer(buffer));

        [Fact]
        public void ReturnsFalseWhenBufferLimitIsReached()
        {
            var extras = new IPooledBuffer[bufferLimit];
            for (int i = 0; i < bufferLimit; i++)
                extras[i] = sut.TakeBuffer();
            foreach (IPooledBuffer extra in extras)
                _ = sut.ReturnBuffer(extra);

            Assert.False(sut.ReturnBuffer(buffer));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ReturnBuffer doesn't reject null; bufferPool.Return throws ArgumentNullException without ParamName "buffer".
        public void ThrowsArgumentNullExceptionWhenBufferIsNull()
        {
            // ReturnBuffer should validate its own argument and throw ArgumentNullException(nameof(buffer)).
            // Instead, the null is cast to PooledBuffer (which succeeds for reference types) and passed to
            // SynchronizedPool<T>.Return, which throws ArgumentNullException with a different ParamName.
            var exception = Assert.Throws<ArgumentNullException>(() => sut.ReturnBuffer(null));
            Assert.Equal(nameof(buffer), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ReturnBuffer doesn't validate buffer type; incompatible IPooledBuffer causes InvalidCastException.
        public void ThrowsArgumentExceptionWhenBufferIsIncompatibleType()
        {
            // ReturnBuffer should reject IPooledBuffer implementations it cannot handle by throwing
            // ArgumentException(nameof(buffer)). Instead, the unconditional cast to PooledBuffer throws
            // InvalidCastException, leaking an implementation detail to the caller.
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
            _ = sut.ReturnBuffer(expected);

            IPooledBuffer actual = sut.TakeBuffer();

            Assert.Same(expected, actual);
            Assert.Equal(0, actual.ContentLength);
        }
    }
}
