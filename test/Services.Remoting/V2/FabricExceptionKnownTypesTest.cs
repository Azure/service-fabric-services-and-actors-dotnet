// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.Linq;
using Microsoft.ServiceFabric.Services.Communication;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2;

public abstract class FabricExceptionKnownTypesTest
{
    public sealed class ServiceExceptionConvertors : FabricExceptionKnownTypesTest
    {
        public static IEnumerable<object[]> Keys =>
            FabricExceptionKnownTypes.ServiceExceptionConvertors.Keys.Select(k => new object[] { k });

        [Theory, MemberData(nameof(Keys))]
        public void FromServiceExFuncProducesFabricExceptionWhoseTypeFullNameMatchesKey(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];

            FabricException result = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException("inner")]);

            Assert.Equal(key, result.GetType().FullName);
        }

        [Theory, MemberData(nameof(Keys))]
        public void ToServiceExFuncProducesServiceExceptionWithActualExceptionTypeMatchingKey(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException("inner")]);

            ServiceException result = funcs.ToServiceExFunc(original);

            Assert.Equal(key, result.ActualExceptionType);
        }

        [Theory, MemberData(nameof(Keys))]
        public void InnerExFuncReturnsArrayContainingInnerExceptionOfFabricException(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            var inner = new InvalidOperationException("inner");
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [inner]);

            Exception[] result = funcs.InnerExFunc(original);

            if (original.InnerException == null)
                Assert.Null(result);
            else
                Assert.Same(original.InnerException, Assert.Single(result));
        }
    }

    static ServiceException NewServiceException(string actualExceptionType) =>
        new(actualExceptionType, "message")
        {
            ActualExceptionStackTrace = "stack",
            ActualExceptionData = new Dictionary<string, string>
            {
                ["HResult"] = "0",
                ["FabricErrorCode"] = "0",
            },
        };
}
