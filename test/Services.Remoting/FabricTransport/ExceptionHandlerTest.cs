// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.FabricTransport;

public abstract class ExceptionHandlerTest
{
    readonly IExceptionHandler sut = new ExceptionHandler();

    public sealed class TryHandleException : ExceptionHandlerTest
    {
        // Method parameters
        readonly OperationRetrySettings retrySettings = new();

        [Fact]
        public void ReturnsFalseWhenExceptionIsNotFabricException()
        {
            var exceptionInformation = new ExceptionInformation(new InvalidOperationException());

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.False(handled);
            Assert.Null(result);
        }

        [Fact]
        public void ReturnsFalseWhenFabricExceptionIsNotRetriable()
        {
            var exceptionInformation = new ExceptionInformation(new FabricException("not retriable", FabricErrorCode.Unknown));

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.False(handled);
            Assert.Null(result);
        }

        [Fact]
        public void ReturnsNonTransientRetryResultWhenExceptionIsFabricCannotConnectException()
        {
            var exception = new FabricCannotConnectException("cannot connect");
            var exceptionInformation = new ExceptionInformation(exception);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = Assert.IsType<ExceptionHandlingRetryResult>(result);
            Assert.False(retryResult.IsTransient);
            Assert.Equal(exception.GetType().FullName, retryResult.ExceptionId);
            Assert.Equal(retrySettings.DefaultMaxRetryCountForNonTransientErrors, retryResult.MaxRetryCount);
        }

        [Fact]
        public void ReturnsNonTransientRetryResultWhenExceptionIsFabricEndpointNotFoundException()
        {
            var exception = new FabricEndpointNotFoundException("endpoint not found");
            var exceptionInformation = new ExceptionInformation(exception);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = Assert.IsType<ExceptionHandlingRetryResult>(result);
            Assert.False(retryResult.IsTransient);
            Assert.Equal(exception.GetType().FullName, retryResult.ExceptionId);
            Assert.Equal(retrySettings.DefaultMaxRetryCountForNonTransientErrors, retryResult.MaxRetryCount);
        }

        [Fact]
        public void ReturnsTransientRetryResultWhenFabricErrorCodeIsServiceTooBusy()
        {
            var exception = new FabricException("too busy", FabricErrorCode.ServiceTooBusy);
            var exceptionInformation = new ExceptionInformation(exception);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = Assert.IsType<ExceptionHandlingRetryResult>(result);
            Assert.True(retryResult.IsTransient);
            Assert.Equal(exception.GetType().FullName, retryResult.ExceptionId);
            Assert.Equal(int.MaxValue, retryResult.MaxRetryCount);
        }
    }
}
