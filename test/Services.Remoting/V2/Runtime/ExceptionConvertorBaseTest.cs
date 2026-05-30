// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Microsoft.ServiceFabric.Services.Communication;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;

public abstract class ExceptionConvertorBaseTest
{
    readonly IExceptionConvertor sut = new TestConvertor();

    public sealed class GetInnerExceptions : ExceptionConvertorBaseTest
    {
        [Fact]
        public void ReturnsNullWhenExceptionHasNoInnerException() =>
            Assert.Null(sut.GetInnerExceptions(new Exception("outer")));

        [Fact]
        public void ReturnsArrayContainingInnerExceptionWhenExceptionHasInnerException()
        {
            var inner = new InvalidOperationException("inner");
            var exception = new Exception("outer", inner);

            Exception[] result = sut.GetInnerExceptions(exception);

            Exception actual = Assert.Single(result);
            Assert.Same(inner, actual);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. GetInnerExceptions does not validate exception; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenExceptionIsNull()
        {
            // ExceptionConvertorBase.GetInnerExceptions dereferences the exception argument (exception.InnerException)
            // before validating it, so a null argument surfaces as NullReferenceException rather than ArgumentNullException.
            // This test documents the current observable behavior; fixing the SUT to throw ArgumentNullException is out of scope.
            Assert.Throws<NullReferenceException>(() => sut.GetInnerExceptions(null));
        }
    }

    sealed class TestConvertor : ExceptionConvertorBase
    {
        public override bool TryConvertToServiceException(Exception originalException, out ServiceException serviceException) =>
            throw new NotSupportedException();
    }
}
