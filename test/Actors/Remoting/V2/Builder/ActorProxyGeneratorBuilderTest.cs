// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Threading.Tasks;
using Inspector;
using Microsoft.ServiceFabric.Actors.Remoting.Builder;
using Microsoft.ServiceFabric.Actors.Remoting.Description;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Microsoft.ServiceFabric.Services.Remoting.V2.Builder;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorProxyGeneratorBuilderTest
{
    readonly ActorProxyGeneratorBuilder sut;
    readonly ICodeBuilder codeBuilder = new TestActorCodeBuilder();

    ActorProxyGeneratorBuilderTest() =>
        sut = new ActorProxyGeneratorBuilder(codeBuilder);

    public sealed class CreateProxyGenerator : ActorProxyGeneratorBuilderTest
    {
        readonly Type proxyInterfaceType = typeof(ITestActor);
        readonly Type proxyActivatorType = typeof(TestProxyActivator);
        readonly ActorProxyGenerator result;

        public CreateProxyGenerator() =>
            result = sut.Declared().Method<Func<Type, Type, ActorProxyGenerator>>().Invoke(proxyInterfaceType, proxyActivatorType);

        [Fact]
        public void ReturnsActorProxyGenerator() =>
            Assert.NotNull(result);

        [Fact]
        public void ReturnsGeneratorWithGivenProxyInterfaceType() =>
            Assert.Same(proxyInterfaceType, result.ProxyInterfaceType);

        [Fact]
        public void ReturnsGeneratorWithActivatorOfGivenType() =>
            Assert.IsType(proxyActivatorType, result.Field<IProxyActivator>().Value);

        sealed class TestProxyActivator : IProxyActivator
        {
            public ProxyBase CreateInstance() => throw new NotImplementedException();
        }
    }

    public interface ITestActor : IActor
    {
        Task TestAsync();
    }

    sealed class TestActorCodeBuilder : CodeBuilder
    {
        readonly MethodBodyTypesBuilder methodBodyTypesBuilder;
        readonly MethodDispatcherBuilder<ActorMethodDispatcherBase> methodDispatcherBuilder;

        public TestActorCodeBuilder()
            : base(new ActorCodeBuilderNames("V2Test"))
        {
            methodBodyTypesBuilder = new MethodBodyTypesBuilder(this);
            methodDispatcherBuilder = new MethodDispatcherBuilder<ActorMethodDispatcherBase>(this);
        }

        protected override MethodDispatcherBuildResult BuildMethodDispatcher(Type interfaceType) =>
            methodDispatcherBuilder.Build(ActorInterfaceDescription.CreateUsingCRCId(interfaceType));

        protected override MethodBodyTypesBuildResult BuildMethodBodyTypes(Type interfaceType) =>
            methodBodyTypesBuilder.Build(ActorInterfaceDescription.CreateUsingCRCId(interfaceType));

        protected override ProxyGeneratorBuildResult BuildProxyGenerator(Type interfaceType) =>
            throw new NotSupportedException();
    }
}
