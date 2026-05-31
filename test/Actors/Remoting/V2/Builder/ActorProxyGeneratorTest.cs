// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Client;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Client;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorProxyGeneratorTest
{
    readonly ActorProxyGenerator sut;

    // Constructor parameters
    readonly Type proxyInterfaceType = fuzzy.Type();
    readonly Mock<IProxyActivator> proxyActivator = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorProxyGeneratorTest() =>
        sut = new ActorProxyGenerator(proxyInterfaceType, proxyActivator.Object);

    public sealed class Constructor : ActorProxyGeneratorTest
    {
        [Fact(Explicit = true)] // TODO: SUT bug. Missing ArgumentNullException validation for proxyInterfaceType.
        public void ThrowsArgumentNullExceptionWhenProxyInterfaceTypeIsNull()
        {
            // The constructor stores proxyInterfaceType without validation. This test documents the
            // expected constructor-time guard.
            var exception = Assert.Throws<ArgumentNullException>(() => new ActorProxyGenerator(null, proxyActivator.Object));
            Assert.Equal(nameof(proxyInterfaceType), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Missing ArgumentNullException validation for proxyActivator.
        public void ThrowsArgumentNullExceptionWhenProxyActivatorIsNull()
        {
            // The constructor stores proxyActivator without validation; CreateActorProxy() later dereferences
            // it and throws NullReferenceException. This test documents the expected constructor-time guard.
            var exception = Assert.Throws<ArgumentNullException>(() => new ActorProxyGenerator(proxyInterfaceType, null));
            Assert.Equal(nameof(proxyActivator), exception.ParamName);
        }
    }

    public sealed class CreateActorProxy : ActorProxyGeneratorTest
    {
        readonly ActorServicePartitionClient remotingPartitionClient;
        readonly IServiceRemotingMessageBodyFactory remotingMessageBodyFactory = Mock.Of<IServiceRemotingMessageBodyFactory>();

        public CreateActorProxy()
        {
            IServiceRemotingClientFactory clientFactory = new Mock<IServiceRemotingClientFactory> { DefaultValue = DefaultValue.Mock }.Object;
            remotingPartitionClient = new ActorServicePartitionClient(clientFactory, fuzzy.Uri(), fuzzy.ActorId());
        }

        [Fact]
        public void ReturnsInitializedActorProxy()
        {
            var expected = Mock.Of<ActorProxy>();
            _ = proxyActivator.Setup(_ => _.CreateInstance()).Returns(expected);

            ActorProxy actual = sut.CreateActorProxy(remotingPartitionClient, remotingMessageBodyFactory);

            Assert.Same(expected, actual);
            Assert.Same(remotingPartitionClient, expected.ActorServicePartitionClientV2);
            Assert.Same(remotingMessageBodyFactory, expected.ServiceRemotingMessageBodyFactory);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Missing ArgumentNullException validation for remotingPartitionClient.
        public void ThrowsArgumentNullExceptionWhenRemotingPartitionClientIsNull()
        {
            _ = proxyActivator.Setup(_ => _.CreateInstance()).Returns(Mock.Of<ActorProxy>());
            var exception = Assert.Throws<ArgumentNullException>(() => sut.CreateActorProxy(null, remotingMessageBodyFactory));
            Assert.Equal(nameof(remotingPartitionClient), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Missing ArgumentNullException validation for remotingMessageBodyFactory.
        public void ThrowsArgumentNullExceptionWhenRemotingMessageBodyFactoryIsNull()
        {
            _ = proxyActivator.Setup(_ => _.CreateInstance()).Returns(Mock.Of<ActorProxy>());
            var exception = Assert.Throws<ArgumentNullException>(() => sut.CreateActorProxy(remotingPartitionClient, null));
            Assert.Equal(nameof(remotingMessageBodyFactory), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Should throw ArgumentException when proxyActivator returns non-ActorProxy.
        public void ThrowsArgumentExceptionWhenProxyActivatorReturnsNonActorProxy()
        {
            _ = proxyActivator.Setup(_ => _.CreateInstance()).Returns(Mock.Of<ProxyBase>());
            Assert.Throws<ArgumentException>(() => sut.CreateActorProxy(remotingPartitionClient, remotingMessageBodyFactory));
        }
    }

    public sealed class ProxyInterfaceType : ActorProxyGeneratorTest
    {
        [Fact]
        public void ReturnsValueInitializedByConstructor() =>
            Assert.Same(proxyInterfaceType, sut.ProxyInterfaceType);
    }
}
