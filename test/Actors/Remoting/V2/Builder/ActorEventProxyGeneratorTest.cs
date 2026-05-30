// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorEventProxyGeneratorTest
{
    readonly ActorEventProxyGenerator sut;

    // Constructor parameters
    readonly Type proxyInterfaceType = fuzzy.Type();
    readonly Mock<IProxyActivator> proxyActivator = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorEventProxyGeneratorTest() =>
        sut = new ActorEventProxyGenerator(proxyInterfaceType, proxyActivator.Object);

    public sealed class Constructor : ActorEventProxyGeneratorTest
    {
        [Fact]
        public void InitializesProxyInterfaceType() =>
            Assert.Same(proxyInterfaceType, sut.ProxyInterfaceType);

        [Fact(Explicit = true)] // TODO: SUT bug. Missing ArgumentNullException validation for proxyActivator.
        public void ThrowsArgumentNullExceptionWhenProxyActivatorIsNull()
        {
            // The constructor stores proxyActivator without validation; CreateActorEventProxy() later dereferences
            // it and throws NullReferenceException. This test documents the expected constructor-time guard.
            var exception = Assert.Throws<ArgumentNullException>(() => new ActorEventProxyGenerator(proxyInterfaceType, null));
            Assert.Equal(nameof(proxyActivator), exception.ParamName);
        }
    }

    public sealed class CreateActorEventProxy : ActorEventProxyGeneratorTest
    {
        [Fact]
        public void ReturnsActorEventProxyCreatedByProxyActivator()
        {
            ActorEventProxy expected = Mock.Of<ActorEventProxy>();
            _ = proxyActivator.Setup(_ => _.CreateInstance()).Returns(expected);

            ActorEventProxy actual = sut.CreateActorEventProxy();

            Assert.Same(expected, actual);
            proxyActivator.Verify(_ => _.CreateInstance(), Times.Once);
        }
    }
}
