// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting;

public abstract class HelperTest
{
    public sealed class IsRemotingV2_1_RemotingClientVersion : HelperTest
    {
        [Theory]
        [InlineData(RemotingClientVersion.V2_1, true)]
        [InlineData(RemotingClientVersion.V2, false)]
        public void ReturnsWhetherRemotingClientIsV2_1(RemotingClientVersion remotingClient, bool expected) =>
            Assert.Equal(expected, Helper.IsRemotingV2_1(remotingClient));
    }

    public sealed class IsRemotingV2_1_RemotingListenerVersion : HelperTest
    {
        [Theory]
        [InlineData(RemotingListenerVersion.V2_1, true)]
        [InlineData(RemotingListenerVersion.V2, false)]
        [InlineData(RemotingListenerVersion.V2 | RemotingListenerVersion.V2_1, true)]
        public void ReturnsWhetherRemotingListenerIncludesV2_1(RemotingListenerVersion remotingListener, bool expected) =>
            Assert.Equal(expected, Helper.IsRemotingV2_1(remotingListener));
    }

    public sealed class IsRemotingV2_RemotingClientVersion : HelperTest
    {
        [Theory]
        [InlineData(RemotingClientVersion.V2, true)]
        [InlineData(RemotingClientVersion.V2_1, false)]
        public void ReturnsWhetherRemotingClientIsV2(RemotingClientVersion remotingClient, bool expected) =>
            Assert.Equal(expected, Helper.IsRemotingV2(remotingClient));
    }

    public sealed class IsRemotingV2_RemotingListenerVersion : HelperTest
    {
        [Theory]
        [InlineData(RemotingListenerVersion.V2, true)]
        [InlineData(RemotingListenerVersion.V2_1, false)]
        [InlineData(RemotingListenerVersion.V2 | RemotingListenerVersion.V2_1, true)]
        public void ReturnsWhetherRemotingListenerIncludesV2(RemotingListenerVersion remotingListener, bool expected) =>
            Assert.Equal(expected, Helper.IsRemotingV2(remotingListener));
    }
}
