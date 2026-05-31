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
    readonly IDictionary<string, FabricExceptionKnownTypes.ConvertorFuncs> sut = FabricExceptionKnownTypes.ServiceExceptionConvertors;

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    // Independent expected list. Derived from typeof(T).FullName rather than the SUT dictionary so that
    // removing an entry from the dictionary fails the Keys test instead of silently dropping theory cases.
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

    public static IEnumerable<object[]> KeysData => ExpectedKeys.Select(k => new object[] { k });

    // FabricTransportCallbackNotFoundException's constructor accepts only a message, so the inner exception
    // passed to FromServiceExFunc is discarded.
    static readonly string[] KeysWithMessageOnlyConstructor = [typeof(FabricTransportCallbackNotFoundException).FullName];

    public static IEnumerable<object[]> KeysAcceptingInnerExceptionData =>
        ExpectedKeys.Except(KeysWithMessageOnlyConstructor).Select(k => new object[] { k });

    public static IEnumerable<object[]> KeysWithMessageOnlyConstructorData =>
        KeysWithMessageOnlyConstructor.Select(k => new object[] { k });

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

    public sealed class FromServiceEx : FabricExceptionKnownTypesTest
    {
        [Theory, MemberData(nameof(KeysData))]
        public void ProducesFabricExceptionWhoseTypeFullNameMatchesKey(string key)
        {
            FabricException result = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(key, result.GetType().FullName);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesMessageFromServiceException(string key)
        {
            ServiceException svcEx = NewServiceException(key);

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.Message, result.Message);
        }

        [Theory, MemberData(nameof(KeysAcceptingInnerExceptionData))]
        public void SetsInnerExceptionToFirstInnerExceptionPassed(string key)
        {
            var inner = new InvalidOperationException(fuzzy.String());

            FabricException result = sut[key].FromServiceExFunc(NewServiceException(key), [inner, new InvalidOperationException(fuzzy.String())]);

            Assert.Same(inner, result.InnerException);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesHResultFromActualExceptionDataToRemoteHResult(string key)
        {
            ServiceException svcEx = NewServiceException(key);

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionData["HResult"], result.Data["RemoteHResult"]);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesFabricErrorCodeFromActualExceptionDataToRemoteFabricErrorCode(string key)
        {
            ServiceException svcEx = NewServiceException(key);

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionData["FabricErrorCode"], result.Data["RemoteFabricErrorCode"]);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesActualExceptionStackTraceToRemoteStackTrace(string key)
        {
            ServiceException svcEx = NewServiceException(key);

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionStackTrace, result.Data["RemoteStackTrace"]);
        }
    }

    public sealed class InnerEx : FabricExceptionKnownTypesTest
    {
        [Theory, MemberData(nameof(KeysAcceptingInnerExceptionData))]
        public void ReturnsArrayContainingInnerExceptionOfFabricException(string key)
        {
            var inner = new InvalidOperationException(fuzzy.String());
            var original = new FabricException(fuzzy.String(), inner);

            Exception[] result = sut[key].InnerExFunc(original);

            Assert.Same(inner, Assert.Single(result));
        }

        [Theory, MemberData(nameof(KeysWithMessageOnlyConstructorData))]
        public void ReturnsNullWhenFabricExceptionHasNoInnerException(string key)
        {
            var original = new FabricException(fuzzy.String());

            Exception[] result = sut[key].InnerExFunc(original);

            Assert.Null(result);
        }
    }

    public sealed class Keys : FabricExceptionKnownTypesTest
    {
        [Fact]
        public void ContainExactlyExpectedExceptionTypeFullNames() =>
            Assert.Equal(ExpectedKeys.OrderBy(k => k), sut.Keys.OrderBy(k => k));
    }

    public sealed class ToServiceEx : FabricExceptionKnownTypesTest
    {
        [Theory, MemberData(nameof(KeysData))]
        public void ProducesServiceExceptionWithActualExceptionTypeMatchingKey(string key)
        {
            FabricException original = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(key, result.ActualExceptionType);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesMessageFromFabricException(string key)
        {
            FabricException original = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(original.Message, result.Message);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesStackTraceToActualExceptionStackTrace(string key)
        {
            FabricException original = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(original.StackTrace, result.ActualExceptionStackTrace);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesHResultToActualExceptionData(string key)
        {
            FabricException original = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(original.HResult.ToString(), result.ActualExceptionData["HResult"]);
        }

        [Theory, MemberData(nameof(KeysData))]
        public void CopiesFabricErrorCodeToActualExceptionData(string key)
        {
            FabricException original = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(((long)original.ErrorCode).ToString(), result.ActualExceptionData["FabricErrorCode"]);
        }
    }
}
