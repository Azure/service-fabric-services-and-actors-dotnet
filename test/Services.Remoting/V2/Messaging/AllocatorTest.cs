// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;

public abstract class AllocatorTest
{
    readonly Allocator sut;

    // Constructor parameters
    readonly int segmentSize = fuzzy.Int32().Between(0, 1024);

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    AllocatorTest() =>
        sut = new Allocator(segmentSize);

    public sealed class GetSegment : AllocatorTest
    {
        [Fact]
        public void ReturnsArraySegmentBackedByNewArrayOfGivenSegmentSize()
        {
            ArraySegment<byte> result = sut.GetSegment();

            Assert.NotNull(result.Array);
            Assert.Equal(segmentSize, result.Array.Length);
            Assert.Equal(0, result.Offset);
            Assert.Equal(segmentSize, result.Count);
        }

        [Fact]
        public void ReturnsNewArrayOnEachCall()
        {
            ArraySegment<byte> first = sut.GetSegment();
            ArraySegment<byte> second = sut.GetSegment();

            Assert.NotSame(first.Array, second.Array);
        }
    }
}
