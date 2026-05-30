// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using Microsoft.ServiceFabric.Services.Common;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;

public abstract class ActorEventSubscriptionTest
{
    public sealed class TypeInitializer : ActorEventSubscriptionTest
    {
        [Fact]
        public void InitializesFields()
        {
            Assert.Equal("IActorEventSubscription", ActorEventSubscription.InterfaceName);
            Assert.Equal("SubscribeAsync", ActorEventSubscription.SubscribeMethodName);
            Assert.Equal("UnSubscribeAsyc", ActorEventSubscription.UnSubscribeMethodName);
            Assert.Equal(IdUtil.ComputeIdWithCRC("IActorEventSubscription"), ActorEventSubscription.InterfaceId);
            Assert.Equal(IdUtil.ComputeIdWithCRC("SubscribeAsync"), ActorEventSubscription.SubscribeMethodId);
            Assert.Equal(IdUtil.ComputeIdWithCRC("UnSubscribeAsyc"), ActorEventSubscription.UnSubscribeMethodId);
        }
    }
}
