// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Threading;
using System.Threading.Tasks;
using Inspector;
using Microsoft.ServiceFabric.Diagnostics.Metrics;
using Microsoft.ServiceFabric.FabricTransport.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Runtime;

public abstract class FabricTransportServiceRemotingListenerTest
{
    readonly FabricTransportServiceRemotingListener sut = Type<FabricTransportServiceRemotingListener>.Uninitialized();

    readonly IMeterProvider<TimeSpan> meterProvider = Mock.Of<IMeterProvider<TimeSpan>>();
    readonly IFabricTransportListener fabricTransportListener = Mock.Of<IFabricTransportListener>();
    readonly IFabricTransportMessageHandler transportMessageHandler = Mock.Of<IFabricTransportMessageHandler>();

    public FabricTransportServiceRemotingListenerTest()
    {
        sut.Field<IMeterProvider<TimeSpan>>().Set(meterProvider);
        sut.Field<IFabricTransportListener>().Set(fabricTransportListener);
        sut.Field<IFabricTransportMessageHandler>().Set(transportMessageHandler);
    }

    public sealed class Abort : FabricTransportServiceRemotingListenerTest
    {
        [Fact]
        public void AbortsFabricTransportListener()
        {
            sut.Abort();

            Mock.Get(fabricTransportListener).Verify(_ => _.Abort(), Times.Once);
        }

        [Fact]
        public void AbortDisposesAllDisposables()
        {
            sut.Abort();

            Mock.Get(meterProvider).Verify(_ => _.Dispose(), Times.Once);
            Mock.Get(fabricTransportListener).Verify(_ => _.Dispose(), Times.Once);
            Mock.Get(transportMessageHandler).Verify(_ => _.Dispose(), Times.Once);
        }
    }

    public sealed class CloseAsync : FabricTransportServiceRemotingListenerTest
    {
        readonly CancellationToken cancellationToken = new CancellationTokenSource().Token;

        [Fact]
        public async Task ForwardsCancellationTokenToFabricTransportListener()
        {
            await sut.CloseAsync(cancellationToken);

            Mock.Get(fabricTransportListener).Verify(_ => _.CloseAsync(cancellationToken), Times.Once);
        }

        [Fact]
        public async Task DisposesAllDisposables()
        {
            await sut.CloseAsync(cancellationToken);

            Mock.Get(fabricTransportListener).Verify(_ => _.Dispose(), Times.Once);
            Mock.Get(transportMessageHandler).Verify(_ => _.Dispose(), Times.Once);
            Mock.Get(meterProvider).Verify(_ => _.Dispose(), Times.Once);
        }
    }

    public sealed class OpenAsync : FabricTransportServiceRemotingListenerTest
    {
        readonly CancellationToken cancellationToken = new CancellationTokenSource().Token;
        readonly string listenAddress = "net.tcp://listen.example:1234";
        readonly string publishAddress = "net.tcp://publish.example:1234";

        public OpenAsync()
        {
            sut.Field<string>("listenAddress").Set(listenAddress);
            sut.Field<string>("publishAddress").Set(publishAddress);
        }

        [Fact]
        public async Task ForwardsCancellationTokenToFabricTransportListener()
        {
            Mock.Get(fabricTransportListener)
                .Setup(_ => _.OpenAsync(cancellationToken))
                .ReturnsAsync(listenAddress + "/svc");

            await sut.OpenAsync(cancellationToken);

            Mock.Get(fabricTransportListener).Verify(_ => _.OpenAsync(cancellationToken), Times.Once);
        }

        [Fact]
        public async Task ReturnsListenUriWithListenAddressReplacedByPublishAddress()
        {
            Mock.Get(fabricTransportListener)
                .Setup(_ => _.OpenAsync(cancellationToken))
                .ReturnsAsync(listenAddress + "/svc");

            string result = await sut.OpenAsync(cancellationToken);

            Assert.Equal(publishAddress + "/svc", result);
        }
    }
}
