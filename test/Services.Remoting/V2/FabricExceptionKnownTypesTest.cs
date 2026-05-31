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

    public sealed class FromServiceExFunc : FabricExceptionKnownTypesTest
    {
        [Theory, MemberData(nameof(KeysData))]
        public void ProducesFabricExceptionWhoseTypeFullNameMatchesKey(string key)
        {
            FabricException result = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(key, result.GetType().FullName);
        }

        // The unconditional tail of FromServiceExFunc that copies Message, HResult, FabricErrorCode, and
        // StackTrace is shared by every key, so one representative key (FabricException) covers the behavior.
        [Fact]
        public void CopiesMessageFromServiceException()
        {
            string key = typeof(FabricException).FullName;
            ServiceException svcEx = NewServiceException(key);

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.Message, result.Message);
        }

        // The three typeof(T) branches that wire innerException all delegate to BCL constructors with the
        // same (message, innerException) signature, so one representative key covers the behavior.
        [Fact]
        public void SetsInnerExceptionToFirstInnerExceptionPassed()
        {
            string key = typeof(FabricException).FullName;
            var inner = new InvalidOperationException(fuzzy.String());

            FabricException result = sut[key].FromServiceExFunc(NewServiceException(key), [inner, new InvalidOperationException(fuzzy.String())]);

            Assert.Same(inner, result.InnerException);
        }

        // Covers the `innerExceptions == null` short-circuit at the top of FromServiceException<T>. That
        // extraction runs unconditionally before any type-specific branching, so one representative key
        // suffices; the empty-array path is covered by SetsErrorCodeFromActualExceptionDataForSelectorBranchWhenInnerOmitted.
        [Fact]
        public void LeavesInnerExceptionNullWhenInnerExceptionsIsNull()
        {
            string key = typeof(FabricException).FullName;

            FabricException result = sut[key].FromServiceExFunc(NewServiceException(key), null);

            Assert.Null(result.InnerException);
        }

        [Fact]
        public void CopiesHResultFromActualExceptionDataToRemoteHResult()
        {
            string key = typeof(FabricException).FullName;
            ServiceException svcEx = NewServiceException(key);

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionData["HResult"], result.Data["RemoteHResult"]);
        }

        [Fact]
        public void CopiesFabricErrorCodeFromActualExceptionDataToRemoteFabricErrorCode()
        {
            string key = typeof(FabricException).FullName;
            ServiceException svcEx = NewServiceException(key);
            // Pin to a non-default value: FabricErrorCode.Unknown == 0 would silently match a regression
            // that hard-coded "0" whenever the fuzzy enum happened to pick Unknown.
            svcEx.ActualExceptionData["FabricErrorCode"] = ((long)FabricErrorCode.ServiceTooBusy).ToString();

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionData["FabricErrorCode"], result.Data["RemoteFabricErrorCode"]);
        }

        [Fact]
        public void CopiesActualExceptionStackTraceToRemoteStackTrace()
        {
            string key = typeof(FabricException).FullName;
            ServiceException svcEx = NewServiceException(key);

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(svcEx.ActualExceptionStackTrace, result.Data["RemoteStackTrace"]);
        }

        // FabricTransportCallbackNotFoundException's constructor takes only a message, so the supplied inner
        // exception must be dropped rather than wired through.
        [Fact]
        public void DropsInnerExceptionForFabricTransportCallbackNotFoundException()
        {
            string key = typeof(FabricTransportCallbackNotFoundException).FullName;

            FabricException result = sut[key].FromServiceExFunc(NewServiceException(key), [new InvalidOperationException(fuzzy.String())]);

            Assert.Null(result.InnerException);
        }

        // Default branch (representative: FabricException) passes FabricErrorCode parsed from ActualExceptionData
        // to the constructor. Verifying ErrorCode (not just the RemoteFabricErrorCode data entry) guards against
        // the parsed value being silently replaced with 0L.
        [Fact]
        public void SetsErrorCodeFromActualExceptionDataForDefaultBranch()
        {
            string key = typeof(FabricException).FullName;
            ServiceException svcEx = NewServiceException(key);
            // Pin to a non-default value: FabricErrorCode.Unknown == 0 is also the ctor default, so a fuzzy
            // value that happens to be Unknown would pass even if the SUT regressed to always using 0L.
            svcEx.ActualExceptionData["FabricErrorCode"] = ((long)FabricErrorCode.ServiceTooBusy).ToString();

            FabricException result = sut[key].FromServiceExFunc(svcEx, [new InvalidOperationException(fuzzy.String())]);

            Assert.Equal(FabricErrorCode.ServiceTooBusy, result.ErrorCode);
        }

        // Selector exceptions use (message, inner) when an inner exception is supplied; ErrorCode is not passed
        // to the constructor and therefore is not set from ActualExceptionData. The type-specific ctor defaults
        // ErrorCode to its own constant (e.g. InvalidPartitionSelector / InvalidReplicaSelector).
        [Theory]
        [InlineData(typeof(FabricInvalidPartitionSelectorException), FabricErrorCode.InvalidPartitionSelector)]
        [InlineData(typeof(FabricInvalidReplicaSelectorException), FabricErrorCode.InvalidReplicaSelector)]
        public void SetsInnerExceptionAndLeavesErrorCodeAtTypeSpecificDefaultForSelectorBranchWhenInnerProvided(Type type, FabricErrorCode expected)
        {
            string key = type.FullName;
            var inner = new InvalidOperationException(fuzzy.String());
            ServiceException svcEx = NewServiceException(key);
            // Force a value distinct from the type-specific ctor default so the assertion below cannot
            // accidentally match if the SUT regressed to passing FabricErrorCode from ActualExceptionData.
            svcEx.ActualExceptionData["FabricErrorCode"] = ((long)FabricErrorCode.ServiceTooBusy).ToString();

            FabricException result = sut[key].FromServiceExFunc(svcEx, [inner]);

            Assert.Same(inner, result.InnerException);
            Assert.Equal(expected, result.ErrorCode);
        }

        // Selector exceptions use (message, FabricErrorCode) when no inner exception is supplied.
        [Theory]
        [InlineData(typeof(FabricInvalidPartitionSelectorException))]
        [InlineData(typeof(FabricInvalidReplicaSelectorException))]
        public void SetsErrorCodeFromActualExceptionDataForSelectorBranchWhenInnerOmitted(Type type)
        {
            string key = type.FullName;
            ServiceException svcEx = NewServiceException(key);
            // Pin to a non-default value: FabricErrorCode.Unknown == 0 is also the ctor default, so a fuzzy
            // value that happens to be Unknown would pass even if the SUT regressed to always using 0L.
            svcEx.ActualExceptionData["FabricErrorCode"] = ((long)FabricErrorCode.ServiceTooBusy).ToString();

            FabricException result = sut[key].FromServiceExFunc(svcEx, []);

            Assert.Null(result.InnerException);
            Assert.Equal(FabricErrorCode.ServiceTooBusy, result.ErrorCode);
        }

        // The 18-type "(message, inner)" branch does not pass FabricErrorCode to the constructor, so
        // ErrorCode must stay at the type-specific ctor default regardless of ActualExceptionData. One
        // representative key (FabricMissingFullBackupException, default ErrorCode == MissingFullBackup)
        // covers the whole branch since all 18 types delegate to BCL ctors with the same signature.
        [Fact]
        public void SetsInnerExceptionAndLeavesErrorCodeAtTypeSpecificDefaultForMessageAndInnerBranch()
        {
            string key = typeof(FabricMissingFullBackupException).FullName;
            var inner = new InvalidOperationException(fuzzy.String());
            ServiceException svcEx = NewServiceException(key);
            // Force a value distinct from the type-specific ctor default so the assertion below cannot
            // accidentally match if the SUT regressed to passing FabricErrorCode from ActualExceptionData.
            svcEx.ActualExceptionData["FabricErrorCode"] = ((long)FabricErrorCode.ServiceTooBusy).ToString();

            FabricException result = sut[key].FromServiceExFunc(svcEx, [inner]);

            Assert.Same(inner, result.InnerException);
            Assert.Equal(FabricErrorCode.MissingFullBackup, result.ErrorCode);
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

    public sealed class InnerExFunc : FabricExceptionKnownTypesTest
    {
        // All keys share the same InnerExFunc helper, so one representative key exercises the behavior.
        [Fact]
        public void ReturnsArrayContainingInnerExceptionOfFabricException()
        {
            string key = typeof(FabricException).FullName;
            var inner = new InvalidOperationException(fuzzy.String());
            var original = new FabricException(fuzzy.String(), inner);

            Exception[] result = sut[key].InnerExFunc(original);

            Assert.Same(inner, Assert.Single(result));
        }

        // All keys share the same InnerExFunc helper, so one representative key exercises the behavior.
        [Fact]
        public void ReturnsNullWhenFabricExceptionHasNoInnerException()
        {
            string key = typeof(FabricException).FullName;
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

    // All keys wire ToServiceExFunc to the same shared helper that reads GetType().FullName, Message,
    // StackTrace, HResult, and ErrorCode from the input. None of these vary by key, so a single
    // representative FabricException constructed directly (without relying on FromServiceExFunc)
    // covers the behavior for every entry.
    public sealed class ToServiceExFunc : FabricExceptionKnownTypesTest
    {
        readonly string key = typeof(FabricException).FullName;

        [Fact]
        public void ProducesServiceExceptionWithActualExceptionTypeMatchingFabricExceptionTypeFullName()
        {
            var original = new FabricException(fuzzy.String());

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(typeof(FabricException).FullName, result.ActualExceptionType);
        }

        [Fact]
        public void CopiesMessageFromFabricException()
        {
            var original = new FabricException(fuzzy.String());

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(original.Message, result.Message);
        }

        [Fact]
        public void CopiesStackTraceToActualExceptionStackTrace()
        {
            FabricException original;
            try { throw new FabricException(fuzzy.String()); } catch (FabricException e) { original = e; }

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(original.StackTrace, result.ActualExceptionStackTrace);
        }

        [Fact]
        public void CopiesHResultToActualExceptionData()
        {
            var original = new FabricException(fuzzy.String()) { HResult = fuzzy.Int32() };

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(original.HResult.ToString(), result.ActualExceptionData["HResult"]);
        }

        [Fact]
        public void CopiesFabricErrorCodeToActualExceptionData()
        {
            var original = new FabricException(fuzzy.String(), FabricErrorCode.ServiceTooBusy);

            ServiceException result = sut[key].ToServiceExFunc(original);

            Assert.Equal(((long)FabricErrorCode.ServiceTooBusy).ToString(), result.ActualExceptionData["FabricErrorCode"]);
        }
    }

    public sealed class Values : FabricExceptionKnownTypesTest
    {
        [Fact]
        public void HavePopulatedConvertorFuncDelegates()
        {
            foreach (var funcs in sut.Values)
            {
                Assert.NotNull(funcs.ToServiceExFunc);
                Assert.NotNull(funcs.FromServiceExFunc);
                Assert.NotNull(funcs.InnerExFunc);
            }
        }
    }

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
}
