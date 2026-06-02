// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Builder;

public abstract class InterfaceDetailsTest
{
    readonly InterfaceDetails sut = new();

    public sealed class Constructor : InterfaceDetailsTest
    {
        [Fact]
        public void InitializesProperties()
        {
            Assert.Equal(0, sut.Id);
            Assert.Null(sut.ServiceInterfaceType);
            Assert.Empty(sut.MethodNames);
            Assert.Empty(sut.RequestKnownTypes);
            Assert.Empty(sut.ResponseKnownTypes);
            Assert.Empty(sut.RequestWrappedKnownTypes);
            Assert.Empty(sut.ResponseWrappedKnownTypes);
        }
    }
}
