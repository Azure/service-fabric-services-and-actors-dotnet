// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2;

public abstract class DataContractRemotingMessageFactoryTest
{
    readonly IServiceRemotingMessageBodyFactory sut = new DataContractRemotingMessageFactory();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class CreateRequest : DataContractRemotingMessageFactoryTest
    {
        // Method parameters
        readonly string interfaceName = fuzzy.String();
        readonly string methodName = fuzzy.String();
        readonly int numberOfParameters = fuzzy.Int32().Between(0, 8);
        readonly object wrappedRequestObject = new();

        [Fact]
        public void ReturnsServiceRemotingRequestMessageBody()
        {
            IServiceRemotingRequestMessageBody actual = sut.CreateRequest(interfaceName, methodName, numberOfParameters, wrappedRequestObject);
            _ = Assert.IsType<ServiceRemotingRequestMessageBody>(actual);
        }

        [Fact]
        public void ReturnsBodyThatStoresAndRetrievesParametersByName()
        {
            string paramName = fuzzy.String();
            object value = new();

            IServiceRemotingRequestMessageBody body = sut.CreateRequest(interfaceName, methodName, numberOfParameters, wrappedRequestObject);
            body.SetParameter(fuzzy.Int32(), paramName, value);

            Assert.Same(value, body.GetParameter(fuzzy.Int32(), paramName, typeof(object)));
        }

        [Fact]
        public void ReturnsNewInstanceOnEachCall()
        {
            IServiceRemotingRequestMessageBody first = sut.CreateRequest(interfaceName, methodName, numberOfParameters, wrappedRequestObject);
            IServiceRemotingRequestMessageBody second = sut.CreateRequest(interfaceName, methodName, numberOfParameters, wrappedRequestObject);
            Assert.NotSame(first, second);
        }
    }

    public sealed class CreateResponse : DataContractRemotingMessageFactoryTest
    {
        // Method parameters
        readonly string interfaceName = fuzzy.String();
        readonly string methodName = fuzzy.String();
        readonly object wrappedResponseObject = new();

        [Fact]
        public void ReturnsServiceRemotingResponseMessageBody()
        {
            IServiceRemotingResponseMessageBody actual = sut.CreateResponse(interfaceName, methodName, wrappedResponseObject);
            _ = Assert.IsType<ServiceRemotingResponseMessageBody>(actual);
        }

        [Fact]
        public void ReturnsBodyThatStoresAndRetrievesResponse()
        {
            object response = new();

            IServiceRemotingResponseMessageBody body = sut.CreateResponse(interfaceName, methodName, wrappedResponseObject);
            body.Set(response);

            Assert.Same(response, body.Get(typeof(object)));
        }

        [Fact]
        public void ReturnsNewInstanceOnEachCall()
        {
            IServiceRemotingResponseMessageBody first = sut.CreateResponse(interfaceName, methodName, wrappedResponseObject);
            IServiceRemotingResponseMessageBody second = sut.CreateResponse(interfaceName, methodName, wrappedResponseObject);
            Assert.NotSame(first, second);
        }
    }
}
