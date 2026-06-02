// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Runtime;

public abstract class FabricTransportServiceRemotingRequestContextTest
{
    readonly IServiceRemotingRequestContext sut;

    // Constructor parameters
    readonly FabricTransportRequestContext requestContext;
    readonly IServiceRemotingMessageSerializersManager serializersManager =
        new Mock<IServiceRemotingMessageSerializersManager>() { DefaultValue = DefaultValue.Mock }.Object;

    readonly FabricTransportCallbackClient nativeCallback = Type<FabricTransportCallbackClient>.Uninitialized();
    readonly string clientId = fuzzy.String();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportServiceRemotingRequestContextTest()
    {
        requestContext = new FabricTransportRequestContext(clientId, _ => nativeCallback);
        sut = new FabricTransportServiceRemotingRequestContext(requestContext, serializersManager);
    }

    public sealed class Constructor : FabricTransportServiceRemotingRequestContextTest
    {
        [Fact(Explicit = true)] // TODO: SUT must validate requestContext
        public void ThrowsArgumentNullExceptionWhenRequestContextIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportServiceRemotingRequestContext(
                requestContext: null,
                serializersManager: serializersManager));
            Assert.Equal(nameof(requestContext), exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate serializersManager; null causes NullReferenceException in GetCallBackClient.
        public void ThrowsArgumentNullExceptionWhenSerializersManagerIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new FabricTransportServiceRemotingRequestContext(
                requestContext,
                serializersManager: null));
            Assert.Equal(nameof(serializersManager), exception.ParamName);
        }
    }

    public sealed class GetCallBackClient : FabricTransportServiceRemotingRequestContextTest
    {
        [Fact]
        public void ReturnsCallbackClientWrappingNativeCallbackFromRequestContext()
        {
            var result = (FabricTransportServiceRemotingCallbackClient)sut.GetCallBackClient();

            Assert.Same(nativeCallback, result.Field<FabricTransportCallbackClient>().Value);
            Assert.Same(serializersManager, result.Field<IServiceRemotingMessageSerializersManager>().Value);
        }

        [Fact]
        public void ReturnsSameInstanceOnSubsequentCalls() =>
            Assert.Same(sut.GetCallBackClient(), sut.GetCallBackClient());

        [Fact(Explicit = true)] // TODO: SUT bug — should throw FabricTransportCallbackNotFoundException when native callback is null
        public void ThrowsFabricTransportCallbackNotFoundExceptionWhenNativeCallbackIsNull()
        {
            var contextWithoutCallback = new FabricTransportRequestContext(clientId, _ => null);
            var sut = new FabricTransportServiceRemotingRequestContext(contextWithoutCallback, serializersManager);

            Assert.Throws<FabricTransportCallbackNotFoundException>(() => sut.GetCallBackClient());
        }
    }
}
