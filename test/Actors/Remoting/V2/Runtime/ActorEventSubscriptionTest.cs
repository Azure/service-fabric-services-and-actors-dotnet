// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;

public abstract class ActorEventSubscriptionTest
{
    public sealed class StaticConstructor : ActorEventSubscriptionTest
    {
        [Fact]
        public void InitializesFields()
        {
            Assert.Equal("IActorEventSubscription", ActorEventSubscription.InterfaceName);
            Assert.Equal("SubscribeAsync", ActorEventSubscription.SubscribeMethodName);
            Assert.Equal("UnSubscribeAsyc", ActorEventSubscription.UnSubscribeMethodName);
            Assert.Equal(1308965640, ActorEventSubscription.InterfaceId);
            Assert.Equal(1822893473, ActorEventSubscription.SubscribeMethodId);
            Assert.Equal(-1879039, ActorEventSubscription.UnSubscribeMethodId);
        }
    }
}
