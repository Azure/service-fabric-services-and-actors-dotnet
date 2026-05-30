// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Microsoft.ServiceFabric.Services.Communication;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;

public abstract class ExceptionConvertorBaseTest
{
    readonly ExceptionConvertorBase sut = new TestConvertor();

    public sealed class GetInnerExceptions : ExceptionConvertorBaseTest
    {
        [Fact]
        public void ReturnsNullWhenOriginalExceptionHasNoInnerException() =>
            Assert.Null(sut.GetInnerExceptions(new Exception("outer")));

        [Fact]
        public void ReturnsArrayContainingInnerExceptionWhenOriginalExceptionHasInnerException()
        {
            var inner = new InvalidOperationException("inner");
            var original = new Exception("outer", inner);

            Exception[] result = sut.GetInnerExceptions(original);

            Assert.Equal([inner], result);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. GetInnerExceptions does not validate originalException; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenOriginalExceptionIsNull() =>
            Assert.Throws<NullReferenceException>(() => sut.GetInnerExceptions(null));
    }

    sealed class TestConvertor : ExceptionConvertorBase
    {
        public override bool TryConvertToServiceException(Exception originalException, out ServiceException serviceException) =>
            throw new NotSupportedException();
    }
}
