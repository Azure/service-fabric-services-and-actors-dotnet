// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Communication;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Client;

public abstract class FabricExceptionConvertorTest
{
    readonly IExceptionConvertor sut = new FabricExceptionConvertor();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class TryConvertFromServiceException_ServiceException : FabricExceptionConvertorTest
    {
        // Method parameters
        readonly ServiceException serviceException = NewServiceException(typeof(FabricException).FullName);

        [Fact]
        public void ReturnsTrueAndConvertsServiceExceptionWithoutInnerExceptionWhenTypeIsKnown()
        {
            bool result = sut.TryConvertFromServiceException(serviceException, out Exception actualException);

            Assert.True(result);
            var fabric = (FabricException)actualException;
            Assert.Equal(serviceException.Message, fabric.Message);
            Assert.Null(fabric.InnerException);
        }

        [Fact]
        public void ReturnsFalseAndLeavesActualExceptionNullWhenTypeIsUnknown()
        {
            ServiceException unknown = NewServiceException("not.a.known.type." + fuzzy.String());

            bool result = sut.TryConvertFromServiceException(unknown, out Exception actualException);

            Assert.False(result);
            Assert.Null(actualException);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Does not validate serviceException; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenServiceExceptionIsNull() =>
            // This overload forwards to the (ServiceException, Exception[]) overload, which dereferences
            // serviceException.ActualExceptionType without validation. Fixing the SUT to throw
            // ArgumentNullException is out of scope.
            Assert.Throws<NullReferenceException>(() =>
                sut.TryConvertFromServiceException(null, out _));

        [Fact(Explicit = true)] // TODO: SUT bug. Does not validate serviceException.ActualExceptionType; passes null key to Dictionary.
        public void ThrowsArgumentNullExceptionWhenServiceExceptionActualExceptionTypeIsNull() =>
            // The SUT passes serviceException.ActualExceptionType straight to Dictionary.TryGetValue, which
            // throws a low-level ArgumentNullException (ParamName="key") that does not reference any parameter
            // of the SUT method. Fixing the SUT to validate or surface a meaningful exception is out of scope.
            Assert.Throws<ArgumentNullException>(() =>
                sut.TryConvertFromServiceException(new ServiceException(null, fuzzy.String()), out _));
    }

    public sealed class TryConvertFromServiceException_ServiceException_Exception : FabricExceptionConvertorTest
    {
        // Method parameters
        readonly ServiceException serviceException = NewServiceException(typeof(FabricException).FullName);
        readonly Exception innerException = new InvalidOperationException(fuzzy.String());

        [Fact]
        public void ReturnsTrueAndConvertsServiceExceptionWrappingInnerExceptionWhenTypeIsKnown()
        {
            bool result = sut.TryConvertFromServiceException(serviceException, innerException, out Exception actualException);

            Assert.True(result);
            var fabric = (FabricException)actualException;
            Assert.Equal(serviceException.Message, fabric.Message);
            Assert.Same(innerException, fabric.InnerException);
        }

        [Fact]
        public void ReturnsFalseAndLeavesActualExceptionNullWhenTypeIsUnknown()
        {
            ServiceException unknown = NewServiceException("not.a.known.type." + fuzzy.String());

            bool result = sut.TryConvertFromServiceException(unknown, innerException, out Exception actualException);

            Assert.False(result);
            Assert.Null(actualException);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Does not validate serviceException; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenServiceExceptionIsNull() =>
            // This overload forwards to the (ServiceException, Exception[]) overload, which dereferences
            // serviceException.ActualExceptionType without validation. Fixing the SUT to throw
            // ArgumentNullException is out of scope.
            Assert.Throws<NullReferenceException>(() =>
                sut.TryConvertFromServiceException(null, innerException, out _));

        [Fact(Explicit = true)] // TODO: SUT bug. Does not validate serviceException.ActualExceptionType; passes null key to Dictionary.
        public void ThrowsArgumentNullExceptionWhenServiceExceptionActualExceptionTypeIsNull() =>
            // The SUT passes serviceException.ActualExceptionType straight to Dictionary.TryGetValue, which
            // throws a low-level ArgumentNullException (ParamName="key") that does not reference any parameter
            // of the SUT method. Fixing the SUT to validate or surface a meaningful exception is out of scope.
            Assert.Throws<ArgumentNullException>(() =>
                sut.TryConvertFromServiceException(new ServiceException(null, fuzzy.String()), innerException, out _));
    }

    public sealed class TryConvertFromServiceException_ServiceException_ExceptionArray : FabricExceptionConvertorTest
    {
        // Method parameters
        readonly ServiceException serviceException = NewServiceException(typeof(FabricException).FullName);
        readonly Exception[] innerExceptions =
        [
            new InvalidOperationException(fuzzy.String()),
            new InvalidOperationException(fuzzy.String()),
        ];

        [Fact]
        public void ReturnsTrueAndConvertsServiceExceptionWithFirstInnerExceptionWhenTypeIsKnown()
        {
            bool result = sut.TryConvertFromServiceException(serviceException, innerExceptions, out Exception actualException);

            Assert.True(result);
            var fabric = (FabricException)actualException;
            Assert.Equal(serviceException.Message, fabric.Message);
            Assert.Same(innerExceptions[0], fabric.InnerException);
        }

        [Fact]
        public void ReturnsFalseAndLeavesActualExceptionNullWhenTypeIsUnknown()
        {
            ServiceException unknown = NewServiceException("not.a.known.type." + fuzzy.String());

            bool result = sut.TryConvertFromServiceException(unknown, innerExceptions, out Exception actualException);

            Assert.False(result);
            Assert.Null(actualException);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Does not validate serviceException; null dereference throws NullReferenceException.
        public void ThrowsNullReferenceExceptionWhenServiceExceptionIsNull() =>
            // FabricExceptionConvertor.TryConvertFromServiceException dereferences serviceException.ActualExceptionType
            // before validating the argument, so a null argument surfaces as NullReferenceException rather than
            // ArgumentNullException. Fixing the SUT to throw ArgumentNullException is out of scope.
            Assert.Throws<NullReferenceException>(() =>
                sut.TryConvertFromServiceException(null, innerExceptions, out _));

        [Fact(Explicit = true)] // TODO: SUT bug. Does not validate serviceException.ActualExceptionType; passes null key to Dictionary.
        public void ThrowsArgumentNullExceptionWhenServiceExceptionActualExceptionTypeIsNull() =>
            // The SUT passes serviceException.ActualExceptionType straight to Dictionary.TryGetValue, which
            // throws a low-level ArgumentNullException (ParamName="key") that does not reference any parameter
            // of the SUT method. Fixing the SUT to validate or surface a meaningful exception is out of scope.
            Assert.Throws<ArgumentNullException>(() =>
                sut.TryConvertFromServiceException(new ServiceException(null, fuzzy.String()), innerExceptions, out _));
    }

    static ServiceException NewServiceException(string actualExceptionType) =>
        new(actualExceptionType, fuzzy.String())
        {
            ActualExceptionStackTrace = fuzzy.String(),
            ActualExceptionData = new Dictionary<string, string>
            {
                ["HResult"] = "0",
                ["FabricErrorCode"] = "0",
            },
        };
}
