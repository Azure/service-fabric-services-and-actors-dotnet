// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using System.Threading;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Diagnostics.Metrics;
using Microsoft.ServiceFabric.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Runtime;

public abstract class FabricTransportServiceRemotingListenerTest
{
    readonly IServiceRemotingListener sut = Type<FabricTransportServiceRemotingListener>.Uninitialized();

    // Constructor parameters
    readonly ServiceContext serviceContext = fuzzy.ServiceContext();
    readonly IService serviceImplementation = Mock.Of<IService>();
    readonly IServiceRemotingMessageHandler serviceRemotingMessageHandler = Mock.Of<IServiceRemotingMessageHandler>();

    readonly Mock<IMeterProvider<TimeSpan>> meterProvider = new();
    readonly Mock<IFabricTransportListener> fabricTransportListener = new();
    readonly Mock<IFabricTransportMessageHandler> transportMessageHandler = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportServiceRemotingListenerTest()
    {
        sut.Field<IMeterProvider<TimeSpan>>().Set(meterProvider.Object);
        sut.Field<IFabricTransportListener>().Set(fabricTransportListener.Object);
        sut.Field<IFabricTransportMessageHandler>().Set(transportMessageHandler.Object);
    }

    public sealed class Abort : FabricTransportServiceRemotingListenerTest
    {
        [Fact]
        public void AbortsFabricTransportListener()
        {
            sut.Abort();

            fabricTransportListener.Verify(_ => _.Abort(), Times.Once);
        }

        [Fact]
        public void DisposesDependencies()
        {
            sut.Abort();

            fabricTransportListener.Verify(_ => _.Dispose(), Times.Once);
            transportMessageHandler.Verify(_ => _.Dispose(), Times.Once);
            meterProvider.Verify(_ => _.Dispose(), Times.Once);
        }
    }

    public sealed class CloseAsync : FabricTransportServiceRemotingListenerTest
    {
        readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        [Fact]
        public async Task ForwardsCancellationTokenToFabricTransportListener()
        {
            await sut.CloseAsync(cancellationToken);

            fabricTransportListener.Verify(_ => _.CloseAsync(cancellationToken), Times.Once);
            fabricTransportListener.Verify(_ => _.CloseAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DisposesDependencies()
        {
            await sut.CloseAsync(cancellationToken);

            fabricTransportListener.Verify(_ => _.Dispose(), Times.Once);
            transportMessageHandler.Verify(_ => _.Dispose(), Times.Once);
            meterProvider.Verify(_ => _.Dispose(), Times.Once);
        }
    }

    public sealed class Constructor_ServiceContext_IService : FabricTransportServiceRemotingListenerTest
    {
        [Fact]
        public void ThrowsArgumentNullExceptionWhenServiceContextIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(() => new FabricTransportServiceRemotingListener(
                serviceContext: null,
                serviceImplementation: serviceImplementation));
            Assert.Equal("serviceContext", thrown.ParamName);
        }

        [Fact]
        public void ThrowsNullReferenceExceptionWhenServiceImplementationIsNull() =>
            Assert.Throws<NullReferenceException>(() => new FabricTransportServiceRemotingListener(
                serviceContext: serviceContext,
                serviceImplementation: null));
    }

    public sealed class Constructor_ServiceContext_IServiceRemotingMessageHandler : FabricTransportServiceRemotingListenerTest
    {
        [Fact]
        public void ThrowsArgumentNullExceptionWhenServiceContextIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(() => new FabricTransportServiceRemotingListener(
                serviceContext: null,
                serviceRemotingMessageHandler: serviceRemotingMessageHandler));
            Assert.Equal("serviceContext", thrown.ParamName);
        }
    }

    public sealed class Constructor_ServiceContext_IServiceRemotingMessageHandler_ServiceRemotingMessageSerializersManager : FabricTransportServiceRemotingListenerTest
    {
        [Fact]
        public void ThrowsArgumentNullExceptionWhenServiceContextIsNull()
        {
            var thrown = Assert.Throws<ArgumentNullException>(() => new FabricTransportServiceRemotingListener(
                serviceContext: null,
                serviceRemotingMessageHandler: null,
                serializersManager: null));
            Assert.Equal("serviceContext", thrown.ParamName);
        }
    }

    public sealed class OpenAsync : FabricTransportServiceRemotingListenerTest
    {
        // Method parameters
        readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        readonly string listenAddress = fuzzy.String();
        readonly string publishAddress;
        readonly string endpointSuffix = fuzzy.String();

        public OpenAsync()
        {
            publishAddress = listenAddress + fuzzy.String();
            sut.Field<string>("listenAddress").Set(listenAddress);
            sut.Field<string>("publishAddress").Set(publishAddress);
            _ = fabricTransportListener
                .Setup(_ => _.OpenAsync(cancellationToken))
                .ReturnsAsync(listenAddress + endpointSuffix);
        }

        [Fact]
        public async Task ForwardsCancellationTokenToFabricTransportListener()
        {
            _ = await sut.OpenAsync(cancellationToken);

            fabricTransportListener.Verify(_ => _.OpenAsync(cancellationToken), Times.Once);
            fabricTransportListener.Verify(_ => _.OpenAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ReturnsListenUriWithListenAddressReplacedByPublishAddress()
        {
            string result = await sut.OpenAsync(cancellationToken);

            var listenUri = listenAddress + endpointSuffix;
            Assert.Equal(listenUri.Replace(listenAddress, publishAddress), result);
        }

        [Fact]
        public async Task ForwardsCancellationTokenToTaskRunSoCanceledTokenPreventsInvokingFabricTransportListener()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAsync<TaskCanceledException>(() => sut.OpenAsync(cts.Token));

            fabricTransportListener.Verify(_ => _.OpenAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
