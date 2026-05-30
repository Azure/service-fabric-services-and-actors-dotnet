// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Remoting.Builder;
using Microsoft.ServiceFabric.Actors.Remoting.Description;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Client;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Microsoft.ServiceFabric.Services.Remoting.Description;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Builder;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;

public abstract class ActorEventProxyGeneratorBuilderTest
{
    readonly ActorEventProxyGeneratorBuilder sut;
    readonly ICodeBuilder codeBuilder = new TestActorEventCodeBuilder();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorEventProxyGeneratorBuilderTest() =>
        sut = new ActorEventProxyGeneratorBuilder(codeBuilder);

    public sealed class AddInterfaceImplementations : ActorEventProxyGeneratorBuilderTest
    {
        readonly Type proxyInterfaceType = typeof(ITestEvent);
        readonly ProxyGeneratorBuildResult result;

        public AddInterfaceImplementations() =>
            result = sut.Build(proxyInterfaceType, new[] { (InterfaceDescription)ActorEventInterfaceDescription.CreateUsingCRCId(proxyInterfaceType) });

        [Fact]
        public void BuildsProxyTypeThatImplementsGivenInterface() =>
            Assert.Contains(proxyInterfaceType, result.ProxyType.GetInterfaces());

        [Fact]
        public void BuildsProxyTypeThatDerivesFromActorEventProxy() =>
            Assert.True(typeof(ActorEventProxy).IsAssignableFrom(result.ProxyType));

        [Fact]
        public void BuildsProxyTypeWithExplicitImplementationOfVoidInterfaceMethods()
        {
            InterfaceMapping mapping = result.ProxyType.GetInterfaceMap(typeof(ITestEvent));
            MethodInfo target = mapping.TargetMethods[Array.IndexOf(mapping.InterfaceMethods, typeof(ITestEvent).GetMethod(nameof(ITestEvent.Notify)))];
            Assert.Equal($"{nameof(ITestEvent)}.{nameof(ITestEvent.Notify)}", target.Name);
        }

        [Fact]
        public void BuildsProxyTypeWithExplicitImplementationOfVoidInterfaceMethodsWithArguments()
        {
            ProxyGeneratorBuildResult result = sut.Build(
                typeof(ITestEventWithArg),
                new[] { (InterfaceDescription)ActorEventInterfaceDescription.CreateUsingCRCId(typeof(ITestEventWithArg)) });
            InterfaceMapping mapping = result.ProxyType.GetInterfaceMap(typeof(ITestEventWithArg));
            MethodInfo target = mapping.TargetMethods[Array.IndexOf(mapping.InterfaceMethods, typeof(ITestEventWithArg).GetMethod(nameof(ITestEventWithArg.NotifyWithArg)))];
            Assert.Equal(typeof(int), target.GetParameters().Single().ParameterType);
        }

        public interface ITestEvent : IActorEvents
        {
            void Notify();
        }

        public interface ITestEventWithArg : IActorEvents
        {
            void NotifyWithArg(int value);
        }
    }

    public sealed class CreateProxyGenerator : ActorEventProxyGeneratorBuilderTest
    {
        readonly Type proxyInterfaceType = typeof(ITestEvent);
        readonly ProxyGeneratorBuildResult result;

        public CreateProxyGenerator() =>
            result = sut.Build(proxyInterfaceType, new[] { (InterfaceDescription)ActorEventInterfaceDescription.CreateUsingCRCId(proxyInterfaceType) });

        [Fact]
        public void ReturnsActorEventProxyGenerator() =>
            Assert.Equal(typeof(ActorEventProxyGenerator), result.ProxyGenerator.GetType());

        [Fact]
        public void ReturnsGeneratorWithGivenProxyInterfaceType() =>
            Assert.Same(proxyInterfaceType, result.ProxyGenerator.ProxyInterfaceType);

        [Fact]
        public void ReturnsGeneratorThatCreatesInstancesOfBuiltProxyType()
        {
            var generator = (ActorEventProxyGenerator)result.ProxyGenerator;
            ActorEventProxy proxy = generator.CreateActorEventProxy();
            Assert.Equal(result.ProxyType, proxy.GetType());
        }

        public interface ITestEvent : IActorEvents
        {
            void Notify();
        }
    }

    public sealed class InvokeNotifiesSubscribers : ActorEventProxyGeneratorBuilderTest
    {
        static readonly InterfaceDescription description = ActorEventInterfaceDescription.CreateUsingCRCId(typeof(ITestEventWithArg));

        readonly ActorEventProxy proxy;
        readonly Mock<IActorEventSubscriberProxy> subscriber = new() { DefaultValue = DefaultValue.Mock };

        public InvokeNotifiesSubscribers()
        {
            ProxyGeneratorBuildResult result = sut.Build(typeof(ITestEventWithArg), new[] { (InterfaceDescription)description });
            proxy = ((ActorEventProxyGenerator)result.ProxyGenerator).CreateActorEventProxy();
            _ = subscriber.Setup(_ => _.Id).Returns(Guid.NewGuid());
            _ = subscriber.Setup(_ => _.GetRemotingMessageBodyFactory()).Returns(new WrappedRequestMessageFactory());
        }

        [Fact]
        public void RaisesEventOnSubscriberWithInterfaceMethodIdsAndBodyCarryingArgument()
        {
            int actualInterfaceId = 0;
            int actualMethodId = 0;
            IServiceRemotingRequestMessageBody actualBody = null;
            _ = subscriber.Setup(_ => _.RaiseEvent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IServiceRemotingRequestMessageBody>()))
                .Callback((int interfaceId, int methodId, IServiceRemotingRequestMessageBody body) =>
                {
                    actualInterfaceId = interfaceId;
                    actualMethodId = methodId;
                    actualBody = body;
                });
            proxy.AddSubscriber(subscriber.Object);
            int value = fuzzy.Int32();

            ((ITestEventWithArg)proxy).NotifyWithArg(value);

            Assert.Equal(description.Id, actualInterfaceId);
            Assert.Equal(description.Methods.Single().Id, actualMethodId);
            var actualWrappedBody = (WrappedRemotingMessageBody)actualBody;
            object wrappedRequest = actualWrappedBody.Value;
            Assert.Equal(value, wrappedRequest.GetType().GetFields().Single().GetValue(wrappedRequest));
            subscriber.Verify(
                _ => _.RaiseEvent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IServiceRemotingRequestMessageBody>()),
                Times.Once);
        }

        public interface ITestEventWithArg : IActorEvents
        {
            void NotifyWithArg(int value);
        }
    }

    sealed class TestActorEventCodeBuilder : CodeBuilder
    {
        readonly MethodBodyTypesBuilder methodBodyTypesBuilder;
        readonly MethodDispatcherBuilder<ActorMethodDispatcherBase> methodDispatcherBuilder;

        public TestActorEventCodeBuilder()
            : base(new ActorEventCodeBuilderNames("V2Test"))
        {
            methodBodyTypesBuilder = new MethodBodyTypesBuilder(this);
            methodDispatcherBuilder = new MethodDispatcherBuilder<ActorMethodDispatcherBase>(this);
        }

        protected override MethodDispatcherBuildResult BuildMethodDispatcher(Type interfaceType) =>
            methodDispatcherBuilder.Build(ActorEventInterfaceDescription.CreateUsingCRCId(interfaceType));

        protected override MethodBodyTypesBuildResult BuildMethodBodyTypes(Type interfaceType) =>
            methodBodyTypesBuilder.Build(ActorEventInterfaceDescription.CreateUsingCRCId(interfaceType));

        protected override ProxyGeneratorBuildResult BuildProxyGenerator(Type interfaceType) =>
            throw new NotSupportedException();
    }
}
