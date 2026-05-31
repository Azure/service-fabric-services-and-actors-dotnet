// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Communication;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;

public abstract class FabricExceptionConvertorTest
{
    readonly IExceptionConvertor sut = new FabricExceptionConvertor();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class GetInnerExceptions : FabricExceptionConvertorTest
    {
        [Fact]
        public void ReturnsNullWhenFabricExceptionHasNoInnerException() =>
            Assert.Null(sut.GetInnerExceptions(new FabricException(fuzzy.String())));

        [Fact]
        public void ReturnsArrayContainingInnerExceptionWhenFabricExceptionHasInnerException()
        {
            var inner = new InvalidOperationException(fuzzy.String());

            Exception[] result = sut.GetInnerExceptions(new FabricException(fuzzy.String(), inner));

            Exception actual = Assert.Single(result);
            Assert.Same(inner, actual);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. GetInnerExceptions does not validate originalException type; unknown type throws KeyNotFoundException.
        public void ThrowsKeyNotFoundExceptionWhenOriginalExceptionTypeIsNotKnown() =>
            // FabricExceptionConvertor.GetInnerExceptions indexes FabricExceptionKnownTypes.ServiceExceptionConvertors
            // directly without checking for known types, so any exception whose type FullName is not a registered key
            // surfaces as KeyNotFoundException. Fixing the SUT to validate the exception type or to fall back to the
            // base implementation is out of scope.
            Assert.Throws<KeyNotFoundException>(() => sut.GetInnerExceptions(new InvalidOperationException(fuzzy.String())));

        [Fact(Explicit = true)] // TODO: SUT bug. GetInnerExceptions does not validate originalException; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenOriginalExceptionIsNull() =>
            // FabricExceptionConvertor.GetInnerExceptions dereferences originalException.GetType() before validating
            // the argument, so a null argument surfaces as NullReferenceException rather than ArgumentNullException.
            // Fixing the SUT to throw ArgumentNullException is out of scope.
            Assert.Throws<NullReferenceException>(() => sut.GetInnerExceptions(null));
    }

    public sealed class TryConvertToServiceException : FabricExceptionConvertorTest
    {
        // Method parameters
        readonly FabricException originalException = Throw(new FabricException(fuzzy.String(), FabricErrorCode.ServiceTooBusy));

        [Fact]
        public void ReturnsTrueAndBuildsServiceExceptionWhenExceptionTypeIsKnown()
        {
            bool result = sut.TryConvertToServiceException(originalException, out ServiceException serviceException);

            Assert.True(result);
            Assert.Equal(typeof(FabricException).FullName, serviceException.ActualExceptionType);
            Assert.Equal(originalException.Message, serviceException.Message);
            Assert.NotNull(originalException.StackTrace);
            Assert.Equal(originalException.StackTrace, serviceException.ActualExceptionStackTrace);
            Assert.Equal(originalException.HResult.ToString(), serviceException.ActualExceptionData["HResult"]);
            Assert.Equal(((long)originalException.ErrorCode).ToString(), serviceException.ActualExceptionData["FabricErrorCode"]);
        }

        [Fact]
        public void ReturnsFalseAndLeavesServiceExceptionNullWhenExceptionIsFabricExceptionSubclassNotInKnownTypes()
        {
            var unknown = new UnknownFabricException(fuzzy.String());

            bool result = sut.TryConvertToServiceException(unknown, out ServiceException serviceException);

            Assert.False(result);
            Assert.Null(serviceException);
        }

        [Fact]
        public void ReturnsFalseAndLeavesServiceExceptionNullWhenExceptionIsNotFabricException()
        {
            bool result = sut.TryConvertToServiceException(new InvalidOperationException(fuzzy.String()), out ServiceException serviceException);

            Assert.False(result);
            Assert.Null(serviceException);
        }

        [Fact]
        public void ReturnsFalseAndLeavesServiceExceptionNullWhenOriginalExceptionIsNull()
        {
            bool result = sut.TryConvertToServiceException(null, out ServiceException serviceException);

            Assert.False(result);
            Assert.Null(serviceException);
        }

        static FabricException Throw(FabricException e)
        {
            try { throw e; }
            catch (FabricException caught) { return caught; }
        }

        sealed class UnknownFabricException(string message) : FabricException(message)
        {
        }
    }
}
