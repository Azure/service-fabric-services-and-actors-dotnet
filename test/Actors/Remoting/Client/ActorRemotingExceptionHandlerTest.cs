// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Client;

public abstract class ActorRemotingExceptionHandlerTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    readonly IExceptionHandler sut = new ActorRemotingExceptionHandler();

    public sealed class TryHandleException : ActorRemotingExceptionHandlerTest, IDisposable
    {
        // Method parameters
        readonly OperationRetrySettings retrySettings;

        readonly TimeSpan retryDelay = fuzzy.TimeSpan();
        readonly TimeSpan nextRetryDelay = fuzzy.TimeSpan();
        readonly int retryAttempt = fuzzy.Int32().Minimum(1);
        readonly int maxRetryCount = fuzzy.Int32().Minimum(1);

        public TryHandleException()
        {
            ActorLogicalCallContext.Clear();

            var retryPolicy = new Mock<IRetryPolicy>();
            _ = retryPolicy.Setup(_ => _.GetNextRetryDelay(It.Is<RetryDelayParameters>(p => p.RetryAttempt == 0 && p.IsTransient))).Returns(retryDelay);
            _ = retryPolicy.Setup(_ => _.GetNextRetryDelay(It.Is<RetryDelayParameters>(p => p.RetryAttempt == retryAttempt && p.IsTransient))).Returns(nextRetryDelay);
            _ = retryPolicy.Setup(_ => _.TotalNumberOfRetries).Returns(maxRetryCount);
            retrySettings = new OperationRetrySettings(retryPolicy.Object);
        }

        void IDisposable.Dispose() =>
            ActorLogicalCallContext.Clear();

        [Fact]
        public void ReturnsFalseAndNullResultWhenExceptionIsNotHandled()
        {
            var exceptionInformation = new ExceptionInformation(new InvalidOperationException());

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.False(handled);
            Assert.Null(result);
        }

        [Fact]
        public void ReturnsTransientRetryResultForActorConcurrencyLockTimeoutExceptionWhenActorLogicalCallContextIsNotPresent()
        {
            var exceptionInformation = new ExceptionInformation(new ActorConcurrencyLockTimeoutException());

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retry = Assert.IsType<ExceptionHandlingRetryResult>(result);
            Assert.True(retry.IsTransient);
            Assert.Equal(typeof(ActorConcurrencyLockTimeoutException).FullName, retry.ExceptionId);
            Assert.Equal(maxRetryCount, retry.MaxRetryCount);
            Assert.Equal(retryDelay, retry.RetryDelay);
            Assert.Equal(nextRetryDelay, retry.GetRetryDelay(retryAttempt));
        }

        [Fact]
        public void ReturnsThrowResultWithSameExceptionForActorConcurrencyLockTimeoutExceptionWhenActorLogicalCallContextIsPresent()
        {
            var exception = new ActorConcurrencyLockTimeoutException();
            var exceptionInformation = new ExceptionInformation(exception);
            ActorLogicalCallContext.Set(fuzzy.String());

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var throwResult = Assert.IsType<ExceptionHandlingThrowResult>(result);
            Assert.Same(exception, throwResult.ExceptionToThrow);
        }

        [Fact]
        public void ReturnsTransientRetryResultWithMaxRetryCountIntMaxValueForDuplicateMessageException()
        {
            var exceptionInformation = new ExceptionInformation(new DuplicateMessageException());

            bool handled = sut.TryHandleException(exceptionInformation, retrySettings, out ExceptionHandlingResult result);

            Assert.True(handled);
            var retry = Assert.IsType<ExceptionHandlingRetryResult>(result);
            Assert.True(retry.IsTransient);
            Assert.Equal(typeof(DuplicateMessageException).FullName, retry.ExceptionId);
            Assert.Equal(int.MaxValue, retry.MaxRetryCount);
            Assert.Equal(retryDelay, retry.RetryDelay);
            Assert.Equal(nextRetryDelay, retry.GetRetryDelay(retryAttempt));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. TryHandleException doesn't validate exceptionInformation.
        public void ThrowsArgumentNullExceptionWhenExceptionInformationIsNull()
        {
            // TryHandleException dereferences exceptionInformation.Exception without validation,
            // surfacing the defect as a NullReferenceException.
            var exception = Assert.Throws<ArgumentNullException>(
                () => sut.TryHandleException(null, retrySettings, out _));
            Assert.Equal("exceptionInformation", exception.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. TryHandleException doesn't validate retrySettings.
        public void ThrowsArgumentNullExceptionWhenRetrySettingsIsNull()
        {
            // The retry branch passes retrySettings into ExceptionHandlingRetryResult's ctor,
            // which dereferences DefaultMaxRetryCountForTransientErrors without validation,
            // surfacing the defect as a NullReferenceException.
            var exceptionInformation = new ExceptionInformation(new ActorConcurrencyLockTimeoutException());
            var exception = Assert.Throws<ArgumentNullException>(
                () => sut.TryHandleException(exceptionInformation, null, out _));
            Assert.Equal(nameof(retrySettings), exception.ParamName);
        }
    }
}
