// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.Linq;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2;

public abstract class FabricExceptionKnownTypesTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    // Independent expected list. Derived from typeof(T).FullName rather than the SUT dictionary so that
    // removing an entry from the dictionary fails ContainsExactlyExpectedKeys instead of silently dropping theory cases.
    static readonly string[] ExpectedKeys =
    [
        typeof(FabricException).FullName,
        typeof(FabricInsufficientMaxLoadCapacityException).FullName,
        typeof(FabricInvalidPartitionKeyException).FullName,
        typeof(FabricElementAlreadyExistsException).FullName,
        typeof(FabricElementNotFoundException).FullName,
        typeof(FabricNotPrimaryException).FullName,
        typeof(FabricTransientException).FullName,
        typeof(FabricObjectClosedException).FullName,
        typeof(FabricConnectionDeniedException).FullName,
        typeof(FabricServerAuthenticationFailedException).FullName,
        typeof(FabricSkipRestoreOperationException).FullName,
        typeof(FabricInvalidAddressException).FullName,
        typeof(FabricInvalidAtomicGroupException).FullName,
        typeof(FabricMissingFullBackupException).FullName,
        typeof(FabricNotReadableException).FullName,
        typeof(FabricImageStoreException).FullName,
        typeof(FabricBackupInProgressException).FullName,
        typeof(FabricBackupDirectoryNotEmptyException).FullName,
        typeof(FabricBackupNotFoundException).FullName,
        typeof(FabricReplicationOperationTooLargeException).FullName,
        typeof(FabricServiceNotFoundException).FullName,
        typeof(FabricCannotConnectException).FullName,
        typeof(FabricMessageTooLargeException).FullName,
        typeof(FabricEndpointNotFoundException).FullName,
        typeof(FabricDeleteBackupFileFailedException).FullName,
        typeof(FabricInvalidTestCommandStateException).FullName,
        typeof(FabricTestCommandOperationIdAlreadyExistsException).FullName,
        typeof(FabricChaosAlreadyRunningException).FullName,
        typeof(FabricChaosEngineException).FullName,
        typeof(FabricRestoreSafeCheckFailedException).FullName,
        typeof(FabricInvalidPartitionSelectorException).FullName,
        typeof(FabricInvalidReplicaSelectorException).FullName,
        typeof(FabricInvalidForStatefulServicesException).FullName,
        typeof(FabricInvalidForStatelessServicesException).FullName,
        typeof(FabricOnlyValidForStatefulPersistentServicesException).FullName,
        typeof(FabricPeriodicBackupNotEnabledException).FullName,
        typeof(FabricValidationException).FullName,
        typeof(FabricTransportCallbackNotFoundException).FullName,
    ];

    public sealed class ServiceExceptionConvertors : FabricExceptionKnownTypesTest
    {
        public static IEnumerable<object[]> Keys => ExpectedKeys.Select(k => new object[] { k });

        [Fact]
        public void ContainsExactlyExpectedKeys() =>
            Assert.Equal(ExpectedKeys.OrderBy(k => k), FabricExceptionKnownTypes.ServiceExceptionConvertors.Keys.OrderBy(k => k));

        [Theory, MemberData(nameof(Keys))]
        public void FromServiceExFuncProducesFabricExceptionWhoseTypeFullNameMatchesKey(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];

            FabricException result = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(key, result.GetType().FullName);
        }

        [Theory, MemberData(nameof(Keys))]
        public void FromServiceExFuncCopiesMessageFromServiceException(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            ServiceException svcEx = NewServiceException(key);

            FabricException result = funcs.FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.Message, result.Message);
        }

        // FabricTransportCallbackNotFoundException's constructor accepts only a message, so the inner exception
        // passed to FromServiceExFunc is discarded.
        public static IEnumerable<object[]> KeysAcceptingInnerException =>
            ExpectedKeys.Where(k => k != typeof(FabricTransportCallbackNotFoundException).FullName).Select(k => new object[] { k });

        [Theory, MemberData(nameof(KeysAcceptingInnerException))]
        public void FromServiceExFuncSetsInnerExceptionToFirstInnerExceptionPassed(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            var inner = new InvalidOperationException(fuzzy.String());

            FabricException result = funcs.FromServiceExFunc(NewServiceException(key), [inner, new InvalidOperationException(fuzzy.String())]);

            Assert.Same(inner, result.InnerException);
        }

        [Theory, MemberData(nameof(Keys))]
        public void FromServiceExFuncCopiesHResultFromActualExceptionDataToRemoteHResult(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            ServiceException svcEx = NewServiceException(key);

            FabricException result = funcs.FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionData["HResult"], result.Data["RemoteHResult"]);
        }

        [Theory, MemberData(nameof(Keys))]
        public void FromServiceExFuncCopiesFabricErrorCodeFromActualExceptionDataToRemoteFabricErrorCode(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            ServiceException svcEx = NewServiceException(key);

            FabricException result = funcs.FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionData["FabricErrorCode"], result.Data["RemoteFabricErrorCode"]);
        }

        [Theory, MemberData(nameof(Keys))]
        public void FromServiceExFuncCopiesActualExceptionStackTraceToRemoteStackTrace(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            ServiceException svcEx = NewServiceException(key);

            FabricException result = funcs.FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionStackTrace, result.Data["RemoteStackTrace"]);
        }

        [Theory, MemberData(nameof(Keys))]
        public void ToServiceExFuncProducesServiceExceptionWithActualExceptionTypeMatchingKey(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = funcs.ToServiceExFunc(original);

            Assert.Equal(key, result.ActualExceptionType);
        }

        [Theory, MemberData(nameof(Keys))]
        public void ToServiceExFuncCopiesMessageFromFabricException(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = funcs.ToServiceExFunc(original);

            Assert.Equal(original.Message, result.Message);
        }

        [Theory, MemberData(nameof(Keys))]
        public void ToServiceExFuncCopiesStackTraceToActualExceptionStackTrace(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = funcs.ToServiceExFunc(original);

            Assert.Equal(original.StackTrace, result.ActualExceptionStackTrace);
        }

        [Theory, MemberData(nameof(Keys))]
        public void ToServiceExFuncCopiesHResultToActualExceptionData(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = funcs.ToServiceExFunc(original);

            Assert.Equal(original.HResult.ToString(), result.ActualExceptionData["HResult"]);
        }

        [Theory, MemberData(nameof(Keys))]
        public void ToServiceExFuncCopiesFabricErrorCodeToActualExceptionData(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = funcs.ToServiceExFunc(original);

            Assert.Equal(((long)original.ErrorCode).ToString(), result.ActualExceptionData["FabricErrorCode"]);
        }

        [Theory, MemberData(nameof(Keys))]
        public void InnerExFuncReturnsArrayContainingInnerExceptionOfFabricException(string key)
        {
            FabricExceptionKnownTypes.ConvertorFuncs funcs = FabricExceptionKnownTypes.ServiceExceptionConvertors[key];
            var inner = new InvalidOperationException(fuzzy.String());
            FabricException original = funcs.FromServiceExFunc(NewServiceException(key), [inner]);

            Exception[] result = funcs.InnerExFunc(original);

            if (original.InnerException == null)
                Assert.Null(result);
            else
                Assert.Same(original.InnerException, Assert.Single(result));
        }
    }

    static ServiceException NewServiceException(string actualExceptionType) =>
        new(actualExceptionType, fuzzy.String())
        {
            ActualExceptionStackTrace = fuzzy.String(),
            ActualExceptionData = new Dictionary<string, string>
            {
                ["HResult"] = fuzzy.Int32().ToString(),
                ["FabricErrorCode"] = ((long)fuzzy.Enum<FabricErrorCode>()).ToString(),
            },
        };
}
