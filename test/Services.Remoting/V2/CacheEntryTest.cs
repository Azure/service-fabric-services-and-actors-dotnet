// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2;

public abstract class CacheEntryTest
{
    readonly CacheEntry sut;

    readonly IServiceRemotingRequestMessageBodySerializer requestBodySerializer = Mock.Of<IServiceRemotingRequestMessageBodySerializer>();
    readonly IServiceRemotingResponseMessageBodySerializer responseBodySerializer = Mock.Of<IServiceRemotingResponseMessageBodySerializer>();

    CacheEntryTest() =>
        sut = new CacheEntry(requestBodySerializer, responseBodySerializer);

    public sealed class Constructor : CacheEntryTest
    {
        [Fact]
        public void InitializesProperties()
        {
            Assert.Same(requestBodySerializer, sut.RequestBodySerializer);
            Assert.Same(responseBodySerializer, sut.ResponseBodySerializer);
        }
    }
}
