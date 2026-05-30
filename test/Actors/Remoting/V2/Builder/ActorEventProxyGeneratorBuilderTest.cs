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

    // Constructor parameters
    readonly ICodeBuilder codeBuilder = new TestActorEventCodeBuilder();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    ActorEventProxyGeneratorBuilderTest() =>
        sut = new ActorEventProxyGeneratorBuilder(codeBuilder);

    public interface ITestEvent : IActorEvents
    {
        void Notify();
    }

    public interface ITestEventWithArg : IActorEvents
    {
        void NotifyWithArg(int value);
    }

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
            Assert.Equal($"{nameof(ITestEventWithArg)}.{nameof(ITestEventWithArg.NotifyWithArg)}", target.Name);
            Assert.Same(typeof(int), target.GetParameters().Single().ParameterType);
        }

        [Fact]
        public void EmitsExplicitMethodThatRaisesEventOnSubscribers()
        {
            InterfaceDescription description = ActorEventInterfaceDescription.CreateUsingCRCId(typeof(ITestEventWithArg));
            ProxyGeneratorBuildResult result = sut.Build(typeof(ITestEventWithArg), new[] { description });
            ActorEventProxy proxy = ((ActorEventProxyGenerator)result.ProxyGenerator).CreateActorEventProxy();
            IServiceRemotingRequestMessageBody expectedBody = Mock.Of<IServiceRemotingRequestMessageBody>();
            string actualInterfaceName = null;
            string actualMethodName = null;
            int actualNumberOfParameters = 0;
            object actualWrappedRequest = null;
            var factory = new Mock<IServiceRemotingMessageBodyFactory>();
            _ = factory.Setup(_ => _.CreateRequest(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<object>()))
                .Callback((string interfaceName, string methodName, int numberOfParameters, object wrappedRequestObject) =>
                {
                    actualInterfaceName = interfaceName;
                    actualMethodName = methodName;
                    actualNumberOfParameters = numberOfParameters;
                    actualWrappedRequest = wrappedRequestObject;
                })
                .Returns(expectedBody);
            var subscriber = new Mock<IActorEventSubscriberProxy>() { DefaultValue = DefaultValue.Mock };
            _ = subscriber.Setup(_ => _.Id).Returns(Guid.NewGuid());
            _ = subscriber.Setup(_ => _.GetRemotingMessageBodyFactory()).Returns(factory.Object);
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
            Assert.Same(expectedBody, actualBody);
            Assert.Equal(typeof(ITestEventWithArg).FullName, actualInterfaceName);
            Assert.Equal(nameof(ITestEventWithArg.NotifyWithArg), actualMethodName);
            Assert.Equal(1, actualNumberOfParameters);
            Assert.Equal(value, actualWrappedRequest.GetType().GetFields().Single().GetValue(actualWrappedRequest));
            subscriber.Verify(
                _ => _.RaiseEvent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IServiceRemotingRequestMessageBody>()),
                Times.Once);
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
            Assert.Same(typeof(ActorEventProxyGenerator), result.ProxyGenerator.GetType());

        [Fact]
        public void ReturnsGeneratorWithGivenProxyInterfaceType() =>
            Assert.Same(proxyInterfaceType, result.ProxyGenerator.ProxyInterfaceType);

        [Fact]
        public void ReturnsGeneratorThatCreatesInstancesOfBuiltProxyType()
        {
            var generator = (ActorEventProxyGenerator)result.ProxyGenerator;
            ActorEventProxy proxy = generator.CreateActorEventProxy();
            Assert.Same(result.ProxyType, proxy.GetType());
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
