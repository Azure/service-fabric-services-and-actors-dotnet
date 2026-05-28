// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System.Collections.Generic;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;

public class BufferPoolManagerTest
{
    [Fact]
    public void TestReleaseBufferFromManager()
    {
        var bufferManager = new BufferPoolManager(100, 5);
        var pooledBuffers = new List<IPooledBuffer>();

        // Use Max Buffer
        for (int i = 0; i < 5; i++)
        {
            IPooledBuffer buffer = bufferManager.TakeBuffer();
            Assert.True(buffer != null);
            pooledBuffers.Add(buffer);
        }

        IPooledBuffer buffer1 = bufferManager.TakeBuffer();

        // ReleaseBuffer
        foreach (IPooledBuffer pooledBuff in pooledBuffers)
        {
            Assert.True(pooledBuff.Release());
        }

        Assert.False(buffer1.Release());
    }

    [Fact]
    public void TestOutLimitBufferPoolSize()
    {
        var bufferManager = new BufferPoolManager(100, 1);
        var buffer = bufferManager.TakeBuffer();
        var buffer1 = bufferManager.TakeBuffer();
        Assert.True(buffer.Release());
        Assert.False(buffer1.Release(), "Limit is reached , so it return false");
    }

    [Fact]
    public void TestBufferSegmentSize()
    {
        var bufferManager = new BufferPoolManager(100, 1);
        var buffer = bufferManager.TakeBuffer();
        Assert.True(buffer.Value.Count == 100);
        _ = buffer.Release();
    }
}
