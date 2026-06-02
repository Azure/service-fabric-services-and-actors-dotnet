// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Remoting.Builder;
using Microsoft.ServiceFabric.Services.Remoting.Description;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Builder;

public abstract class InterfaceDetailsStoreTest
{
    readonly InterfaceDetailsStore sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class TryGetKnownTypes_Int32 : InterfaceDetailsStoreTest
    {
        [Fact]
        public void ReturnsTrueAndDetailsPreviouslyStoredForInterfaceId()
        {
            InterfaceDescription desc = ServiceInterfaceDescription.Create(typeof(IDummy));
            sut.UpdateKnownTypeDetail(desc, NewBuildResult());

            Assert.True(sut.TryGetKnownTypes(desc.Id, out InterfaceDetails details));
            Assert.NotNull(details);
        }

        [Fact]
        public void ReturnsFalseAndNullDetailsWhenInterfaceIdIsUnknown()
        {
            Assert.False(sut.TryGetKnownTypes(fuzzy.Int32(), out InterfaceDetails details));
            Assert.Null(details);
        }
    }

    public sealed class TryGetKnownTypes_String : InterfaceDetailsStoreTest
    {
        [Fact]
        public void ReturnsTrueAndDetailsPreviouslyStoredForInterfaceName()
        {
            InterfaceDescription desc = ServiceInterfaceDescription.Create(typeof(IDummy));
            sut.UpdateKnownTypeDetail(desc, NewBuildResult());

            Assert.True(sut.TryGetKnownTypes(desc.InterfaceType.FullName, out InterfaceDetails details));
            Assert.NotNull(details);
        }

        [Fact]
        public void ReturnsFalseAndNullDetailsWhenInterfaceNameIsUnknown()
        {
            Assert.False(sut.TryGetKnownTypes(fuzzy.String(), out InterfaceDetails details));
            Assert.Null(details);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. TryGetKnownTypes dereferences interfaceName without validation.
        public void ThrowsArgumentNullExceptionWhenInterfaceNameIsNull()
        {
            var actual = Assert.Throws<ArgumentNullException>(() => sut.TryGetKnownTypes(null, out _));
            Assert.Equal("interfaceName", actual.ParamName);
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
        public void InitializesResponseKnownTypesWithDeduplicatedGenericTaskArguments()
        {
            InterfaceDescription desc = ServiceInterfaceDescription.Create(typeof(IDuplicateGenericTaskReturnTypes));
            sut.UpdateKnownTypeDetail(desc, NewBuildResult());
            sut.TryGetKnownTypes(desc.Id, out InterfaceDetails details);
            Assert.Equal(new[] { typeof(string) }, details.ResponseKnownTypes);
        }

        [Fact]
        public void InitializesResponseKnownTypesByIgnoringNonGenericTaskMethods()
        {
            InterfaceDescription desc = ServiceInterfaceDescription.Create(typeof(INonGenericTaskReturnType));
            sut.UpdateKnownTypeDetail(desc, NewBuildResult());
            sut.TryGetKnownTypes(desc.Id, out InterfaceDetails details);
            Assert.Empty(details.ResponseKnownTypes);
        }

        [Fact]
        public void InitializesRequestWrappedKnownTypesFromMethodBodyTypesBuildResult() =>
            Assert.Equal(new[] { typeof(RequestBody) }, Act().RequestWrappedKnownTypes);

        [Fact]
        public void InitializesResponseWrappedKnownTypesFromMethodBodyTypesBuildResult() =>
            Assert.Equal(new[] { typeof(ResponseBody) }, Act().ResponseWrappedKnownTypes);

        [Fact(Explicit = true)] // TODO: SUT bug. UpdateKnownTypeDetail dereferences interfaceDescription without validation.
        public void ThrowsArgumentNullExceptionWhenInterfaceDescriptionIsNull()
        {
            var actual = Assert.Throws<ArgumentNullException>(() => sut.UpdateKnownTypeDetail(null, methodBodyTypesBuildResult));
            Assert.Equal("interfaceDescription", actual.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. UpdateKnownTypeDetail dereferences methodBodyTypesBuildResult without validation.
        public void ThrowsArgumentNullExceptionWhenMethodBodyTypesBuildResultIsNull()
        {
            var actual = Assert.Throws<ArgumentNullException>(() => sut.UpdateKnownTypeDetail(interfaceDescription, null));
            Assert.Equal("methodBodyTypesBuildResult", actual.ParamName);
        }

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

        InterfaceDetails Act()
        {
            sut.UpdateKnownTypeDetail(interfaceDescription, methodBodyTypesBuildResult);
            sut.TryGetKnownTypes(interfaceDescription.Id, out InterfaceDetails details);
            return details;
        }

        class RequestBody { }

        class ResponseBody { }

        interface IDuplicateGenericTaskReturnTypes : IService
        {
            Task<string> FirstAsync();

            Task<string> SecondAsync();
        }

        interface INonGenericTaskReturnType : IService
        {
            Task FirstAsync();
        }
    }

    static MethodBodyTypesBuildResult NewBuildResult(IDictionary<string, MethodBodyTypes> map = null) =>
        new(new CodeBuilderContext(FuzzyAssemblyName(), FuzzyAssemblyName())) { MethodBodyTypesMap = map };

    // AssemblyName on net472 rejects strings with characters like '/', '\', ':', ' ', etc., so constrain the random
    // portion to letters and digits and prefix with a stable letter to avoid leading digits.
    static string FuzzyAssemblyName() => "A" + fuzzy.String().LettersOrDigits();

    interface IDummy : IService
    {
        Task<string> FirstAsync(int a, long b);

        Task SecondAsync(int c);

        Task<string> ThirdAsync();
    }
}
