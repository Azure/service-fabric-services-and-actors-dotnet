// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System.Collections.Generic;
using System.Reflection;
using Inspector;
using Microsoft.ServiceFabric.Services.Remoting.Description;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderModuleTest
{
    readonly TestCodeBuilderModule sut;

    // Constructor parameters
    readonly ICodeBuilder codeBuilder = Mock.Of<ICodeBuilder>();

    CodeBuilderModuleTest() =>
        sut = new TestCodeBuilderModule(codeBuilder);

    public sealed class CodeBuilder : CodeBuilderModuleTest
    {
        [Fact]
        public void ReturnsValuePassedToConstructor() =>
            Assert.Same(codeBuilder, sut.CodeBuilder);
    }

    public sealed class GetMethodNameMap : CodeBuilderModuleTest
    {
        readonly InterfaceDescription interfaceDescription = Type<ServiceInterfaceDescription>.Uninitialized();

        [Fact]
        public void ReturnsEmptyDictionaryWhenInterfaceHasNoMethods()
        {
            SetMethods();

            IReadOnlyDictionary<int, string> map = TestCodeBuilderModule.InvokeGetMethodNameMap(interfaceDescription);

            Assert.Empty(map);
        }

        [Fact]
        public void ReturnsDictionaryMappingMethodIdToMethodName()
        {
            MethodInfo first = typeof(IDummy).GetMethod(nameof(IDummy.First));
            MethodInfo second = typeof(IDummy).GetMethod(nameof(IDummy.Second));
            SetMethods(NewMethod(first, 1), NewMethod(second, 2));

            IReadOnlyDictionary<int, string> map = TestCodeBuilderModule.InvokeGetMethodNameMap(interfaceDescription);

            Assert.Equal(2, map.Count);
            Assert.Equal(first.Name, map[1]);
            Assert.Equal(second.Name, map[2]);
        }

        void SetMethods(params MethodDescription[] methods) =>
            interfaceDescription.Field<MethodDescription[]>().Set(methods);

        static MethodDescription NewMethod(MethodInfo methodInfo, int id)
        {
            MethodDescription method = Type<MethodDescription>.Uninitialized();
            method.Field<MethodInfo>().Set(methodInfo);
            method.Field<int>("methodId").Set(id);
            return method;
        }

        interface IDummy
        {
            void First();
            void Second();
        }
    }

    sealed class TestCodeBuilderModule(ICodeBuilder codeBuilder) : CodeBuilderModule(codeBuilder)
    {
        internal new ICodeBuilder CodeBuilder => base.CodeBuilder;

        internal static IReadOnlyDictionary<int, string> InvokeGetMethodNameMap(InterfaceDescription interfaceDescription) =>
            GetMethodNameMap(interfaceDescription);
    }
}
