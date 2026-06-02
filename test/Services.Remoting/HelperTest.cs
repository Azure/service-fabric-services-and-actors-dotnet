// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting;

public abstract class HelperTest
{
    public sealed class IsRemotingV2_RemotingClientVersion : HelperTest
    {
        [Fact]
        public void ReturnsTrueWhenRemotingClientHasV2Flag() =>
            Assert.True(Helper.IsRemotingV2(RemotingClientVersion.V2));

        [Fact]
        public void ReturnsFalseWhenRemotingClientDoesNotHaveV2Flag() =>
            Assert.False(Helper.IsRemotingV2(RemotingClientVersion.V2_1));
    }

    public sealed class IsRemotingV2_RemotingListenerVersion : HelperTest
    {
        [Fact]
        public void ReturnsTrueWhenRemotingListenerHasV2Flag() =>
            Assert.True(Helper.IsRemotingV2(RemotingListenerVersion.V2 | RemotingListenerVersion.V2_1));

        [Fact]
        public void ReturnsFalseWhenRemotingListenerDoesNotHaveV2Flag() =>
            Assert.False(Helper.IsRemotingV2(RemotingListenerVersion.V2_1));
    }

    public sealed class IsRemotingV2_1_RemotingClientVersion : HelperTest
    {
        [Fact]
        public void ReturnsTrueWhenRemotingClientHasV2_1Flag() =>
            Assert.True(Helper.IsRemotingV2_1(RemotingClientVersion.V2_1));

        [Fact]
        public void ReturnsFalseWhenRemotingClientDoesNotHaveV2_1Flag() =>
            Assert.False(Helper.IsRemotingV2_1(RemotingClientVersion.V2));
    }

    public sealed class IsRemotingV2_1_RemotingListenerVersion : HelperTest
    {
        [Fact]
        public void ReturnsTrueWhenRemotingListenerHasV2_1Flag() =>
            Assert.True(Helper.IsRemotingV2_1(RemotingListenerVersion.V2 | RemotingListenerVersion.V2_1));

        [Fact]
        public void ReturnsFalseWhenRemotingListenerDoesNotHaveV2_1Flag() =>
            Assert.False(Helper.IsRemotingV2_1(RemotingListenerVersion.V2));
    }
}
