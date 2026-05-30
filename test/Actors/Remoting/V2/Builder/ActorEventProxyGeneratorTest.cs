// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorEventProxyGeneratorTest
{
    readonly ActorEventProxyGenerator sut;

    // Constructor parameters
    readonly Type proxyInterfaceType = typeof(IActorEvents);
    readonly Mock<IProxyActivator> proxyActivator = new();

    ActorEventProxyGeneratorTest() =>
        sut = new ActorEventProxyGenerator(proxyInterfaceType, proxyActivator.Object);

    public sealed class Constructor : ActorEventProxyGeneratorTest
    {
        [Fact]
        public void PassesProxyInterfaceTypeToBase() =>
            Assert.Same(proxyInterfaceType, sut.ProxyInterfaceType);
    }

    public sealed class CreateActorEventProxy : ActorEventProxyGeneratorTest
    {
        [Fact]
        public void ReturnsActorEventProxyCreatedByProxyActivator()
        {
            ActorEventProxy expected = new TestActorEventProxy();
            _ = proxyActivator.Setup(_ => _.CreateInstance()).Returns(expected);

            ActorEventProxy actual = sut.CreateActorEventProxy();

            Assert.Same(expected, actual);
            proxyActivator.Verify(_ => _.CreateInstance(), Times.Once);
        }

        sealed class TestActorEventProxy : ActorEventProxy
        {
            protected override object GetReturnValue(int interfaceId, int methodId, object responseBody) => null;
        }
    }
}
