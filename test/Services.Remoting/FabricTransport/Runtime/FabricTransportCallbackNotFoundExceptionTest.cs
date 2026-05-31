// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;

public abstract class FabricTransportCallbackNotFoundExceptionTest
{
    readonly FabricTransportCallbackNotFoundException sut;

    // Constructor parameters
    readonly string message = fuzzy.String();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportCallbackNotFoundExceptionTest() =>
        sut = new FabricTransportCallbackNotFoundException(message);

    public sealed class Constructor : FabricTransportCallbackNotFoundExceptionTest
    {
        [Fact]
        public void InitializesMessage() =>
            Assert.Equal(message, sut.Message);
    }
}
