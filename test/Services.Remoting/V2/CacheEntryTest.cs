// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2;

public abstract class CacheEntryTest
{
    readonly CacheEntry sut;

    // Constructor parameters
    readonly IServiceRemotingRequestMessageBodySerializer requestBodySerializer = Mock.Of<IServiceRemotingRequestMessageBodySerializer>();
    readonly IServiceRemotingResponseMessageBodySerializer responseBodySerializer = Mock.Of<IServiceRemotingResponseMessageBodySerializer>();

    CacheEntryTest() =>
        sut = new CacheEntry(requestBodySerializer, responseBodySerializer);

    public sealed class RequestBodySerializer : CacheEntryTest
    {
        [Fact]
        public void ReturnsValueGivenToConstructor() =>
            Assert.Same(requestBodySerializer, sut.RequestBodySerializer);
    }

    public sealed class ResponseBodySerializer : CacheEntryTest
    {
        [Fact]
        public void ReturnsValueGivenToConstructor() =>
            Assert.Same(responseBodySerializer, sut.ResponseBodySerializer);
    }
}
