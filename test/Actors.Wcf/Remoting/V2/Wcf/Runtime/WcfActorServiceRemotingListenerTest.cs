// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Fabric;
using System.Fabric.Description;
using System.ServiceModel.Channels;
using Inspector;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Wcf.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Wcf.Runtime;

public abstract class WcfActorServiceRemotingListenerTest
{
    readonly WcfActorServiceRemotingListener sut;

    // Constructor parameters
    readonly ActorService actorService;
    readonly Binding listenerBinding = null;
    readonly bool useWrappedMessage = false;
    readonly IEnumerable<IExceptionConvertor> exceptionConvertors = new List<IExceptionConvertor> { new SystemExceptionConvertor() };
    readonly WcfRemotingListenerSettings settings = new() { RemotingExceptionDepth = 4 };

    WcfActorServiceRemotingListenerTest()
    {
        var endpoints = Mock.Of<KeyedCollection<string, EndpointResourceDescription>>();
        var activationContext = Mock.Of<ICodePackageActivationContext>();
        Mock.Get(activationContext).Setup(c => c.GetEndpoints()).Returns(endpoints);
        Mock.Get(activationContext).Setup(c => c.ApplicationName).Returns("fabric:/DummyApp");
        Mock.Get(activationContext).Setup(c => c.ApplicationTypeName).Returns("fabric:/DummyApp");

        var serviceContext = new StatefulServiceContext(
            new NodeContext("NodeName", new NodeId(0, 1), 0, "NodeType", "127.0.0.1"),
            activationContext,
            "DummyServiceType",
            new Uri("fabric:/DummyApp/DummyService"),
            null,
            Guid.NewGuid(),
            1L);

        actorService = new ActorService(
            serviceContext,
            ActorTypeInformation.Get(typeof(DummyActor)),
            null,
            null,
            null,
            new ActorServiceSettings());

        sut = new WcfActorServiceRemotingListener(
            actorService,
            listenerBinding,
            useWrappedMessage,
            exceptionConvertors,
            settings);
    }

    public sealed class Constructor_ActorService_Binding_Boolean_IEnumerableOfIExceptionConvertor_WcfRemotingListenerSettings : WcfActorServiceRemotingListenerTest
    {
        [Fact]
        public void PrependsGivenExceptionConvertorsToDefaultConvertors()
        {
            WcfRemotingService wcfRemotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = wcfRemotingService.Field<ExceptionSerializer>().Value;
            var actual = new List<IExceptionConvertor>(serializer.Field<IEnumerable<IExceptionConvertor>>().Value);

            Assert.Equal(5, actual.Count);
            Assert.Same(((List<IExceptionConvertor>)exceptionConvertors)[0], actual[0]);
            _ = (FabricActorExceptionConvertor)actual[1];
            _ = (SystemExceptionConvertor)actual[2];
            _ = (FabricExceptionConvertor)actual[3];
            _ = (DefaultExceptionConvertor)actual[4];
        }

        [Fact]
        public void PassesGivenSettingsToExceptionSerializer()
        {
            WcfRemotingService wcfRemotingService = sut.Field<WcfRemotingService>().Value;
            ExceptionSerializer serializer = wcfRemotingService.Field<ExceptionSerializer>().Value;

            Assert.Same(settings, serializer.Field<IExceptionSerializerSettings>().Value);
        }
    }
}

public interface IDummyActor : IActor { }

class DummyActor : Actor, IDummyActor
{
    public DummyActor(ActorService service, ActorId id) : base(service, id) { }
}
