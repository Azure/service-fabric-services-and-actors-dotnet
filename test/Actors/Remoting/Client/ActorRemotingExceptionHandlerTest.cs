// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Client;

public abstract class ActorRemotingExceptionHandlerTest
{
    readonly IExceptionHandler sut = new ActorRemotingExceptionHandler();

    public sealed class TryHandleException : ActorRemotingExceptionHandlerTest, IDisposable
    {
        // Method parameters
        readonly ExceptionInformation exceptionInformation;
        readonly OperationRetrySettings retrySettings = new();

        public TryHandleException()
        {
            ActorLogicalCallContext.Clear();
            exceptionInformation = new ExceptionInformation(new InvalidOperationException());
        }

        void IDisposable.Dispose() =>
            ActorLogicalCallContext.Clear();

        [Fact]
        public void ReturnsFalseAndNullResultWhenExceptionIsNotHandled()
        {
            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.False(handled);
            Assert.Null(result);
        }

        [Fact]
        public void ReturnsTransientRetryResultForActorConcurrencyLockTimeoutExceptionWhenActorLogicalCallContextIsNotPresent()
        {
            var info = new ExceptionInformation(new ActorConcurrencyLockTimeoutException());

            bool handled = sut.TryHandleException(info, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retry = (ExceptionHandlingRetryResult)result;
            Assert.True(retry.IsTransient);
            Assert.Equal(typeof(ActorConcurrencyLockTimeoutException).FullName, retry.ExceptionId);
            Assert.Equal(retrySettings.DefaultMaxRetryCountForTransientErrors, retry.MaxRetryCount);
        }

        [Fact]
        public void ReturnsThrowResultWithSameExceptionForActorConcurrencyLockTimeoutExceptionWhenActorLogicalCallContextIsPresent()
        {
            var exception = new ActorConcurrencyLockTimeoutException();
            var info = new ExceptionInformation(exception);
            ActorLogicalCallContext.Set(Guid.NewGuid().ToString());

            bool handled = sut.TryHandleException(info, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var throwResult = (ExceptionHandlingThrowResult)result;
            Assert.Same(exception, throwResult.ExceptionToThrow);
        }

        [Fact]
        public void ReturnsTransientRetryResultWithMaxRetryCountIntMaxValueForDuplicateMessageException()
        {
            var info = new ExceptionInformation(new DuplicateMessageException());

            bool handled = sut.TryHandleException(info, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retry = (ExceptionHandlingRetryResult)result;
            Assert.True(retry.IsTransient);
            Assert.Equal(typeof(DuplicateMessageException).FullName, retry.ExceptionId);
            Assert.Equal(int.MaxValue, retry.MaxRetryCount);
        }

        [Fact]
        public void IgnoresActorLogicalCallContextForDuplicateMessageException()
        {
            var info = new ExceptionInformation(new DuplicateMessageException());
            ActorLogicalCallContext.Set(Guid.NewGuid().ToString());

            bool handled = sut.TryHandleException(info, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            _ = (ExceptionHandlingRetryResult)result;
        }
    }
}
