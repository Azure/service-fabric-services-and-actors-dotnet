// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Microsoft.ServiceFabric.Services.Remoting.Description;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Builder;

public abstract class InterfaceDetailsStoreTest
{
    readonly InterfaceDetailsStore sut = new();

    static MethodBodyTypesBuildResult NewBuildResult(IDictionary<string, MethodBodyTypes> map = null) =>
        new(new CodeBuilderContext("TestAssembly", "TestNamespace")) { MethodBodyTypesMap = map };

    public sealed class TryGetKnownTypes_Int32 : InterfaceDetailsStoreTest
    {
        [Fact]
        public void ReturnsFalseAndNullDetailsWhenInterfaceIdIsUnknown()
        {
            Assert.False(sut.TryGetKnownTypes(42, out InterfaceDetails details));
            Assert.Null(details);
        }

        [Fact]
        public void ReturnsTrueAndDetailsPreviouslyStoredForInterfaceId()
        {
            InterfaceDescription desc = ServiceInterfaceDescription.Create(typeof(IDummy));
            sut.UpdateKnownTypeDetail(desc, NewBuildResult());

            Assert.True(sut.TryGetKnownTypes(desc.Id, out InterfaceDetails details));
            Assert.Same(desc.InterfaceType, details.ServiceInterfaceType);
        }
    }

    public sealed class TryGetKnownTypes_String : InterfaceDetailsStoreTest
    {
        [Fact]
        public void ReturnsFalseAndNullDetailsWhenInterfaceNameIsUnknown()
        {
            Assert.False(sut.TryGetKnownTypes("Missing", out InterfaceDetails details));
            Assert.Null(details);
        }

        [Fact]
        public void ReturnsTrueAndDetailsPreviouslyStoredForInterfaceTypeFullName()
        {
            InterfaceDescription desc = ServiceInterfaceDescription.Create(typeof(IDummy));
            sut.UpdateKnownTypeDetail(desc, NewBuildResult());

            Assert.True(sut.TryGetKnownTypes(desc.InterfaceType.FullName, out InterfaceDetails details));
            Assert.Equal(desc.Id, details.Id);
        }
    }

    public sealed class UpdateKnownTypeDetail : InterfaceDetailsStoreTest
    {
        readonly InterfaceDescription interfaceDescription = ServiceInterfaceDescription.Create(typeof(IDummy));
        readonly MethodBodyTypesBuildResult methodBodyTypesBuildResult = NewBuildResult(new Dictionary<string, MethodBodyTypes>
        {
            ["FirstAsync"] = new() { RequestBodyType = typeof(RequestBody), ResponseBodyType = typeof(ResponseBody) },
            ["SecondAsync"] = new() { RequestBodyType = null, ResponseBodyType = null },
        });

        InterfaceDetails Act()
        {
            sut.UpdateKnownTypeDetail(interfaceDescription, methodBodyTypesBuildResult);
            sut.TryGetKnownTypes(interfaceDescription.Id, out InterfaceDetails details);
            return details;
        }

        [Fact]
        public void StoresInterfaceDetailsAccessibleByInterfaceId()
        {
            sut.UpdateKnownTypeDetail(interfaceDescription, methodBodyTypesBuildResult);

            Assert.True(sut.TryGetKnownTypes(interfaceDescription.Id, out InterfaceDetails details));
            Assert.NotNull(details);
        }

        [Fact]
        public void StoresInterfaceDetailsAccessibleByInterfaceTypeFullName()
        {
            sut.UpdateKnownTypeDetail(interfaceDescription, methodBodyTypesBuildResult);

            Assert.True(sut.TryGetKnownTypes(interfaceDescription.InterfaceType.FullName, out InterfaceDetails details));
            Assert.NotNull(details);
        }

        [Fact]
        public void InitializesIdFromInterfaceDescription() =>
            Assert.Equal(interfaceDescription.Id, Act().Id);

        [Fact]
        public void InitializesServiceInterfaceTypeFromInterfaceDescription() =>
            Assert.Same(interfaceDescription.InterfaceType, Act().ServiceInterfaceType);

        [Fact]
        public void InitializesMethodNamesMappingFromInterfaceDescriptionMethods()
        {
            Dictionary<string, int> expected = interfaceDescription.Methods.ToDictionary(m => m.Name, m => m.Id);
            Assert.Equal(expected, Act().MethodNames);
        }

        [Fact]
        public void InitializesRequestKnownTypesWithDeduplicatedParameterTypes() =>
            Assert.Equal(new[] { typeof(int), typeof(long) }, Act().RequestKnownTypes);

        [Fact]
        public void InitializesResponseKnownTypesWithDeduplicatedGenericTaskArgumentsAndIgnoresNonGenericTaskMethods() =>
            Assert.Equal(new[] { typeof(string) }, Act().ResponseKnownTypes);

        [Fact]
        public void InitializesRequestWrappedKnownTypesFromMethodBodyTypesBuildResult() =>
            Assert.Equal(new[] { typeof(RequestBody) }, Act().RequestWrappedKnownTypes);

        [Fact]
        public void InitializesResponseWrappedKnownTypesFromMethodBodyTypesBuildResult() =>
            Assert.Equal(new[] { typeof(ResponseBody) }, Act().ResponseWrappedKnownTypes);

        [Fact]
        public void DoesNotOverwriteInterfaceDetailsWhenInterfaceIdAlreadyExists()
        {
            InterfaceDetails first = Act();

            sut.UpdateKnownTypeDetail(interfaceDescription, NewBuildResult(new Dictionary<string, MethodBodyTypes>
            {
                ["FirstAsync"] = new() { RequestBodyType = typeof(string) },
            }));

            sut.TryGetKnownTypes(interfaceDescription.Id, out InterfaceDetails actual);
            Assert.Same(first, actual);
        }

        class RequestBody { }

        class ResponseBody { }
    }

    interface IDummy : IService
    {
        Task<string> FirstAsync(int a, long b);

        Task SecondAsync(int c);

        Task<string> ThirdAsync();
    }
}
