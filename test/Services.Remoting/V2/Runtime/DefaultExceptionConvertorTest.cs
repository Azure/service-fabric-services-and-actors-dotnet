// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Communication;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;

public abstract class DefaultExceptionConvertorTest
{
    readonly IExceptionConvertor sut = new DefaultExceptionConvertor();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class GetInnerExceptions : DefaultExceptionConvertorTest
    {
        readonly Exception exception = new(fuzzy.String(), new InvalidOperationException(fuzzy.String()));

        [Fact]
        public void ReturnsNullWhenExceptionHasNoInnerException() =>
            Assert.Null(sut.GetInnerExceptions(new InvalidOperationException(fuzzy.String())));

        [Fact]
        public void ReturnsArrayContainingInnerExceptionWhenExceptionHasInnerException()
        {
            Exception[] result = sut.GetInnerExceptions(exception);

            Exception actual = Assert.Single(result);
            Assert.Same(exception.InnerException, actual);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. GetInnerExceptions does not validate exception; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenExceptionIsNull() =>
            // DefaultExceptionConvertor.GetInnerExceptions dereferences exception.InnerException before validating
            // the argument, so a null argument surfaces as NullReferenceException rather than ArgumentNullException.
            // Fixing the SUT to throw ArgumentNullException is out of scope.
            Assert.Throws<NullReferenceException>(() => sut.GetInnerExceptions(null));
    }

    public sealed class TryConvertToServiceException : DefaultExceptionConvertorTest
    {
        readonly Exception originalException = Throw(new InvalidOperationException(fuzzy.String()));

        [Fact]
        public void ReturnsTrueAndBuildsServiceExceptionFromOriginalException()
        {
            bool result = sut.TryConvertToServiceException(originalException, out ServiceException serviceException);

            Assert.True(result);
            Assert.Equal(typeof(InvalidOperationException).FullName, serviceException.ActualExceptionType);
            Assert.Equal(originalException.Message, serviceException.Message);
            Assert.NotNull(originalException.StackTrace);
            Assert.Equal(originalException.StackTrace, serviceException.ActualExceptionStackTrace);
            Assert.Equal(originalException.HResult.ToString(), serviceException.ActualExceptionData[nameof(Exception.HResult)]);
            Assert.False(serviceException.ActualExceptionData.ContainsKey("FabricErrorCode"));
        }

        [Fact]
        public void IncludesFabricErrorCodeInActualExceptionDataWhenOriginalExceptionIsFabricException()
        {
            var fabricException = new FabricException(fuzzy.String(), fuzzy.Enum<FabricErrorCode>());

            sut.TryConvertToServiceException(fabricException, out ServiceException serviceException);

            Assert.Equal(((long)fabricException.ErrorCode).ToString(), serviceException.ActualExceptionData["FabricErrorCode"]);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. TryConvertToServiceException does not validate originalException; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenOriginalExceptionIsNull() =>
            // DefaultExceptionConvertor.TryConvertToServiceException dereferences originalException.GetType() before
            // validating the argument, so a null argument surfaces as NullReferenceException rather than
            // ArgumentNullException. Fixing the SUT to throw ArgumentNullException is out of scope.
            Assert.Throws<NullReferenceException>(() => sut.TryConvertToServiceException(null, out _));

        static T Throw<T>(T e) where T : Exception
        {
            try { throw e; }
            catch (T caught) { return caught; }
        }
    }
}
