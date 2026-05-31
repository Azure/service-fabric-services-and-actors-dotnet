// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorProxyGeneratorBuilderTest
{
    readonly ActorProxyGeneratorBuilder sut;

    // Constructor parameters
    readonly ICodeBuilder codeBuilder = Mock.Of<ICodeBuilder>();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorProxyGeneratorBuilderTest() =>
        sut = new ActorProxyGeneratorBuilder(codeBuilder);

    public sealed class CreateProxyGenerator : ActorProxyGeneratorBuilderTest
    {
        // Method parameters
        readonly Type proxyInterfaceType = fuzzy.Type();
        readonly Type proxyActivatorType = typeof(TestProxyActivator);

        readonly ActorProxyGenerator result;

        public CreateProxyGenerator() =>
            result = sut.Declared().Method<Func<Type, Type, ActorProxyGenerator>>().Invoke(proxyInterfaceType, proxyActivatorType);

        [Fact]
        public void ReturnsGeneratorWithGivenProxyInterfaceType() =>
            Assert.Same(proxyInterfaceType, result.ProxyInterfaceType);

        [Fact]
        public void ReturnsGeneratorWithActivatorOfGivenType() =>
            Assert.IsType(proxyActivatorType, result.Field<IProxyActivator>().Value);

        sealed class TestProxyActivator : IProxyActivator
        {
            ProxyBase IProxyActivator.CreateInstance() => throw new NotImplementedException();
        }
    }
}
