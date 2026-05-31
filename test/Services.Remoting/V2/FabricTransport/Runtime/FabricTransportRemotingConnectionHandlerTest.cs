// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.FabricTransport.Runtime;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Runtime;

public abstract class FabricTransportRemotingConnectionHandlerTest
{
    readonly IFabricTransportConnectionHandler sut = new FabricTransportRemotingConnectionHandler();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class ConnectAsync : FabricTransportRemotingConnectionHandlerTest
    {
        // Method parameters
        readonly FabricTransportCallbackClient fabricTransportServiceRemotingCallback = Type<FabricTransportCallbackClient>.Uninitialized();
        readonly TimeSpan timeout = fuzzy.TimeSpan();

        readonly string clientId = fuzzy.String();

        public ConnectAsync() =>
            fabricTransportServiceRemotingCallback.Field<string>().Value = clientId;

        [Fact]
        public void RegistersCallbackRetrievableByClientId()
        {
            sut.ConnectAsync(fabricTransportServiceRemotingCallback, timeout);

            Assert.Same(fabricTransportServiceRemotingCallback, sut.GetCallBack(clientId));
        }

        [Fact]
        public void ReturnsCompletedTaskSynchronously()
        {
            Task task = sut.ConnectAsync(fabricTransportServiceRemotingCallback, timeout);

            Assert.True(task.IsCompletedSuccessfully);
        }

        [Fact(Explicit = true)] // TODO: SUT testability. The SUT does not validate the fabricTransportServiceRemotingCallback argument and
                                // dereferences it in AddCallBackConnection, throwing NullReferenceException instead of ArgumentNullException.
        public async Task ThrowsArgumentNullExceptionWhenFabricTransportServiceRemotingCallbackIsNull()
        {
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => sut.ConnectAsync(null, timeout));
            Assert.Equal(nameof(fabricTransportServiceRemotingCallback), exception.ParamName);
        }
    }

    public sealed class DisconnectAsync : FabricTransportRemotingConnectionHandlerTest
    {
        // Method parameters
        readonly string clientId = fuzzy.String();
        readonly TimeSpan timeout = fuzzy.TimeSpan();

        [Fact]
        public void DoesNotThrowWhenClientIdIsNotRegistered() =>
            sut.DisconnectAsync(clientId, timeout);

        [Fact]
        public async Task ReturnsCompletedTaskWhenClientIdIsNotRegistered()
        {
            Task task = sut.DisconnectAsync(clientId, timeout);

            await task;
            Assert.True(task.IsCompletedSuccessfully);
        }

        [Fact(Explicit = true)] // TODO: SUT testability. RemoveCallBackConnection disposes the FabricTransportCallbackClient, which calls
                                // nativeClientConnection.FinalReleaseComObject() on the COM interop field. An Inspector-uninitialized
                                // instance has a null nativeClientConnection, so Dispose throws NullReferenceException.
        public void RemovesRegisteredCallback()
        {
            FabricTransportCallbackClient callback = Type<FabricTransportCallbackClient>.Uninitialized();
            callback.Field<string>().Value = clientId;
            sut.ConnectAsync(callback, timeout);

            sut.DisconnectAsync(clientId, timeout);

            Assert.Null(sut.GetCallBack(clientId));
        }

        [Fact(Explicit = true)] // TODO: SUT testability. The SUT does not validate the clientId argument and forwards it to
                                // ConcurrentDictionary.TryRemove, which throws ArgumentNullException with ParamName "key" instead of "clientId".
        public async Task ThrowsArgumentNullExceptionWhenClientIdIsNull()
        {
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => sut.DisconnectAsync(null, timeout));
            Assert.Equal(nameof(clientId), exception.ParamName);
        }
    }

    public sealed class GetCallBack : FabricTransportRemotingConnectionHandlerTest
    {
        // Method parameters
        readonly string clientId = fuzzy.String();

        [Fact]
        public void ReturnsNullWhenClientIdIsNotRegistered() =>
            Assert.Null(sut.GetCallBack(clientId));

        [Fact]
        public void ReturnsRegisteredCallback()
        {
            FabricTransportCallbackClient callback = Type<FabricTransportCallbackClient>.Uninitialized();
            callback.Field<string>().Value = clientId;
            sut.ConnectAsync(callback, fuzzy.TimeSpan());

            Assert.Same(callback, sut.GetCallBack(clientId));
        }

        [Fact(Explicit = true)] // TODO: SUT testability. The SUT does not validate the clientId argument and forwards it to
                                // ConcurrentDictionary.TryGetValue, which throws ArgumentNullException with ParamName "key" instead of "clientId".
        public void ThrowsArgumentNullExceptionWhenClientIdIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => sut.GetCallBack(null));
            Assert.Equal(nameof(clientId), exception.ParamName);
        }
    }
}
