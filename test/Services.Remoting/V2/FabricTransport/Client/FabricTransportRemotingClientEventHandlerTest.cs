// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using System.Runtime.CompilerServices;
using Fuzzy;
using Microsoft.ServiceFabric.FabricTransport.Client;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class FabricTransportRemotingClientEventHandlerTest
{
    readonly FabricTransportRemotingClientEventHandler sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class Endpoint : FabricTransportRemotingClientEventHandlerTest
    {
        // System.Fabric.ResolvedServiceEndpoint is sealed with no public constructor; bypass initialization to obtain a unique instance.
        readonly ResolvedServiceEndpoint value = (ResolvedServiceEndpoint)RuntimeHelpers.GetUninitializedObject(typeof(ResolvedServiceEndpoint));

        [Fact]
        public void ForwardsValueToClientPublishedByConnectionEvents()
        {
            sut.Endpoint = value;
            Assert.Same(value, RaiseOnConnected(sut).Endpoint);
        }
    }

    public sealed class ListenerName : FabricTransportRemotingClientEventHandlerTest
    {
        readonly string value = fuzzy.String();

        [Fact]
        public void ForwardsValueToClientPublishedByConnectionEvents()
        {
            sut.ListenerName = value;
            Assert.Equal(value, RaiseOnConnected(sut).ListenerName);
        }
    }

    public sealed class OnConnected : FabricTransportRemotingClientEventHandlerTest
    {
        new readonly IFabricTransportClientEventHandler sut;

        public OnConnected() => sut = base.sut;

        [Fact]
        public void RaisesClientConnectedWithSelfAsSenderAndInternalClientInArgs()
        {
            object actualSender = null;
            CommunicationClientEventArgs<FabricTransportServiceRemotingClient> actualArgs = null;
            base.sut.ClientConnected += (s, e) => { actualSender = s; actualArgs = e; };

            sut.OnConnected();

            Assert.Same(base.sut, actualSender);
            Assert.NotNull(actualArgs);
            Assert.NotNull(actualArgs.Client);
        }

        [Fact]
        public void RaisesSameClientInstanceOnEveryInvocation()
        {
            FabricTransportServiceRemotingClient first = null;
            FabricTransportServiceRemotingClient second = null;
            base.sut.ClientConnected += (_, e) => { first ??= e.Client; second = e.Client; };

            sut.OnConnected();
            sut.OnConnected();

            Assert.Same(first, second);
        }

        [Fact]
        public void DoesNotThrowWhenClientConnectedHasNoSubscribers() =>
            sut.OnConnected();
    }

    public sealed class OnDisconnected : FabricTransportRemotingClientEventHandlerTest
    {
        new readonly IFabricTransportClientEventHandler sut;

        public OnDisconnected() => sut = base.sut;

        [Fact]
        public void RaisesClientDisconnectedWithSelfAsSenderAndInternalClientInArgs()
        {
            object actualSender = null;
            CommunicationClientEventArgs<FabricTransportServiceRemotingClient> actualArgs = null;
            base.sut.ClientDisconnected += (s, e) => { actualSender = s; actualArgs = e; };

            sut.OnDisconnected();

            Assert.Same(base.sut, actualSender);
            Assert.NotNull(actualArgs);
            Assert.NotNull(actualArgs.Client);
        }

        [Fact]
        public void RaisesSameClientInstanceAsClientConnected()
        {
            FabricTransportServiceRemotingClient connected = null;
            FabricTransportServiceRemotingClient disconnected = null;
            base.sut.ClientConnected += (_, e) => connected = e.Client;
            base.sut.ClientDisconnected += (_, e) => disconnected = e.Client;

            sut.OnConnected();
            sut.OnDisconnected();

            Assert.Same(connected, disconnected);
        }

        [Fact]
        public void DoesNotThrowWhenClientDisconnectedHasNoSubscribers() =>
            sut.OnDisconnected();
    }

    public sealed class ResolvedServicePartition : FabricTransportRemotingClientEventHandlerTest
    {
        // System.Fabric.ResolvedServicePartition is sealed with no public constructor; bypass initialization to obtain a unique instance.
        readonly System.Fabric.ResolvedServicePartition value =
            (System.Fabric.ResolvedServicePartition)RuntimeHelpers.GetUninitializedObject(typeof(System.Fabric.ResolvedServicePartition));

        [Fact]
        public void ForwardsValueToClientPublishedByConnectionEvents()
        {
            sut.ResolvedServicePartition = value;
            Assert.Same(value, RaiseOnConnected(sut).ResolvedServicePartition);
        }
    }

    static FabricTransportServiceRemotingClient RaiseOnConnected(FabricTransportRemotingClientEventHandler sut)
    {
        FabricTransportServiceRemotingClient client = null;
        sut.ClientConnected += (_, e) => client = e.Client;
        ((IFabricTransportClientEventHandler)sut).OnConnected();
        return client;
    }
}
