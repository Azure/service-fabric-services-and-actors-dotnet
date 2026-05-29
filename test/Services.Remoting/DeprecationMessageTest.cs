// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting;

public abstract class DeprecationMessageTest
{
    public sealed class RemotingV1 : DeprecationMessageTest
    {
        [Fact]
        public void AnnouncesRemotingV1DeprecationAndLinksToReleaseNotes() => Assert.Equal(
            "Service Remoting V1 is deprecated. Please use Service Remoting V2 instead. " +
            "Please refer to the release notes for more details: https://github.com/microsoft/service-fabric/blob/master/release_notes/Deprecated/RemotingV1.md",
            DeprecationMessage.RemotingV1);
    }
}
