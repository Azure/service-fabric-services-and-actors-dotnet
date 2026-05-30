// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.FabricTransport;

public abstract class ExceptionHandlerTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    readonly IExceptionHandler sut = new ExceptionHandler();

    public sealed class TryHandleException : ExceptionHandlerTest
    {
        // Method parameters
        ExceptionInformation exceptionInformation;
        readonly OperationRetrySettings retrySettings;
        readonly OperationRetrySettings retrySettingsWithStubPolicy;

        // Upper bound excludes int.MaxValue, which the SUT hardcodes as MaxRetryCount for transient errors.
        readonly int maxRetryCountForNonTransientErrors = fuzzy.Int32().Between(1, int.MaxValue - 1);

        readonly TimeSpan expectedRetryDelay = fuzzy.TimeSpan();
        readonly Mock<IRetryPolicy> retryPolicy = new();

        public TryHandleException()
        {
            retrySettings = new OperationRetrySettings(
                fuzzy.TimeSpan(),
                fuzzy.TimeSpan(),
                fuzzy.Int32(),
                maxRetryCountForNonTransientErrors);
            retrySettingsWithStubPolicy = new OperationRetrySettings(retryPolicy.Object);
        }

        [Fact]
        public void ReturnsFalseWhenExceptionIsNotFabricException()
        {
            exceptionInformation = new ExceptionInformation(new InvalidOperationException());

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.False(handled);
            Assert.Null(result);
        }

        [Fact]
        public void ReturnsNonTransientRetryResultWithExpectedRetryDelayWhenExceptionIsFabricCannotConnectException()
        {
            var exception = new FabricCannotConnectException(fuzzy.String());
            exceptionInformation = new ExceptionInformation(exception);
            _ = retryPolicy
                .Setup(_ => _.GetNextRetryDelay(It.Is<RetryDelayParameters>(p => p.RetryAttempt == 0 && !p.IsTransient)))
                .Returns(expectedRetryDelay);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettingsWithStubPolicy, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = (ExceptionHandlingRetryResult)result;
            Assert.False(retryResult.IsTransient);
            Assert.Equal(exception.GetType().FullName, retryResult.ExceptionId);
            Assert.Equal(expectedRetryDelay, retryResult.RetryDelay);
            retryPolicy.Verify(_ => _.GetNextRetryDelay(It.IsAny<RetryDelayParameters>()), Times.Once);
        }

        [Fact]
        public void ReturnsNonTransientRetryResultWithMaxRetryCountFromSettingsWhenExceptionIsFabricCannotConnectException()
        {
            var exception = new FabricCannotConnectException(fuzzy.String());
            exceptionInformation = new ExceptionInformation(exception);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = (ExceptionHandlingRetryResult)result;
            Assert.Equal(maxRetryCountForNonTransientErrors, retryResult.MaxRetryCount);
        }

        [Fact]
        public void ReturnsNonTransientRetryResultWithExpectedRetryDelayWhenExceptionIsFabricEndpointNotFoundException()
        {
            var exception = new FabricEndpointNotFoundException(fuzzy.String());
            exceptionInformation = new ExceptionInformation(exception);
            _ = retryPolicy
                .Setup(_ => _.GetNextRetryDelay(It.Is<RetryDelayParameters>(p => p.RetryAttempt == 0 && !p.IsTransient)))
                .Returns(expectedRetryDelay);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettingsWithStubPolicy, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = (ExceptionHandlingRetryResult)result;
            Assert.False(retryResult.IsTransient);
            Assert.Equal(exception.GetType().FullName, retryResult.ExceptionId);
            Assert.Equal(expectedRetryDelay, retryResult.RetryDelay);
            retryPolicy.Verify(_ => _.GetNextRetryDelay(It.IsAny<RetryDelayParameters>()), Times.Once);
        }

        [Fact]
        public void ReturnsNonTransientRetryResultWithMaxRetryCountFromSettingsWhenExceptionIsFabricEndpointNotFoundException()
        {
            var exception = new FabricEndpointNotFoundException(fuzzy.String());
            exceptionInformation = new ExceptionInformation(exception);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = (ExceptionHandlingRetryResult)result;
            Assert.Equal(maxRetryCountForNonTransientErrors, retryResult.MaxRetryCount);
        }

        [Fact]
        public void ReturnsTransientRetryResultWhenFabricErrorCodeIsServiceTooBusy()
        {
            var exception = new FabricException(fuzzy.String(), FabricErrorCode.ServiceTooBusy);
            exceptionInformation = new ExceptionInformation(exception);
            _ = retryPolicy
                .Setup(_ => _.GetNextRetryDelay(It.Is<RetryDelayParameters>(p => p.RetryAttempt == 0 && p.IsTransient)))
                .Returns(expectedRetryDelay);

            bool handled = sut.TryHandleException(exceptionInformation, retrySettingsWithStubPolicy, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retryResult = (ExceptionHandlingRetryResult)result;
            Assert.True(retryResult.IsTransient);
            Assert.Equal(exception.GetType().FullName, retryResult.ExceptionId);
            Assert.Equal(int.MaxValue, retryResult.MaxRetryCount);
            Assert.Equal(expectedRetryDelay, retryResult.RetryDelay);
            retryPolicy.Verify(_ => _.GetNextRetryDelay(It.IsAny<RetryDelayParameters>()), Times.Once);
        }

        [Fact]
        public void ReturnsFalseWhenFabricExceptionIsNotRetriable()
        {
            exceptionInformation = new ExceptionInformation(new FabricException(fuzzy.String(), FabricErrorCode.Unknown));

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.False(handled);
            Assert.Null(result);
        }
    }
}
