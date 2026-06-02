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
        public void InitializesIdToZero() =>
            Assert.Equal(0, sut.Id);

        [Fact]
        public void InitializesServiceInterfaceTypeToNull() =>
            Assert.Null(sut.ServiceInterfaceType);

        [Fact]
        public void InitializesMethodNamesToEmptyDictionary() =>
            Assert.Empty(sut.MethodNames);

        [Fact]
        public void InitializesRequestKnownTypesToEmptyList() =>
            Assert.Empty(sut.RequestKnownTypes);

        [Fact]
        public void InitializesResponseKnownTypesToEmptyList() =>
            Assert.Empty(sut.ResponseKnownTypes);

        [Fact]
        public void InitializesRequestWrappedKnownTypesToEmptyList() =>
            Assert.Empty(sut.RequestWrappedKnownTypes);

        [Fact]
        public void InitializesResponseWrappedKnownTypesToEmptyList() =>
            Assert.Empty(sut.ResponseWrappedKnownTypes);
    }
}
