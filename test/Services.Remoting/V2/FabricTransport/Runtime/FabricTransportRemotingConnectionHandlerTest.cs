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
            _ = sut.ConnectAsync(fabricTransportServiceRemotingCallback, timeout);

            Assert.Same(fabricTransportServiceRemotingCallback, sut.GetCallBack(clientId));
        }

        [Fact]
        public void ReturnsCompletedTaskSynchronously()
        {
            Task task = sut.ConnectAsync(fabricTransportServiceRemotingCallback, timeout);

            Assert.True(task.IsCompletedSuccessfully);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. ConnectAsync does not validate fabricTransportServiceRemotingCallback.
        public async Task ThrowsArgumentNullExceptionWhenFabricTransportServiceRemotingCallbackIsNull()
        {
            // SUT dereferences the argument in AddCallBackConnection.GetClientId(),
            // throwing NullReferenceException instead of ArgumentNullException.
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
        public void ReturnsCompletedTaskSynchronouslyWhenClientIdIsNotRegistered()
        {
            Task task = sut.DisconnectAsync(clientId, timeout);

            Assert.True(task.IsCompletedSuccessfully);
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportCallbackClient.Dispose dereferences COM interop field.
        public void RemovesRegisteredCallback() =>
            // RemoveCallBackConnection disposes the FabricTransportCallbackClient, which calls
            // nativeClientConnection.FinalReleaseComObject() on the COM interop field. An Inspector-uninitialized
            // instance has a null nativeClientConnection, so Dispose throws NullReferenceException, preventing
            // this test from observing that the callback was removed from the registry.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT bug. DisconnectAsync does not validate clientId.
        public async Task ThrowsArgumentNullExceptionWhenClientIdIsNull()
        {
            // SUT forwards the argument to ConcurrentDictionary.TryRemove, which throws
            // ArgumentNullException with ParamName "key" instead of "clientId".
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

        [Fact(Explicit = true)] // TODO: SUT bug. GetCallBack does not validate clientId.
        public void ThrowsArgumentNullExceptionWhenClientIdIsNull()
        {
            // SUT forwards the argument to ConcurrentDictionary.TryGetValue, which throws
            // ArgumentNullException with ParamName "key" instead of "clientId".
            var exception = Assert.Throws<ArgumentNullException>(() => sut.GetCallBack(null));
            Assert.Equal(nameof(clientId), exception.ParamName);
        }
    }
}
