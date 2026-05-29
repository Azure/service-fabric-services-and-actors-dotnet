// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System.Collections.Generic;
using System.Threading.Tasks;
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
        [Fact]
        public void ReturnsEmptyDictionaryWhenInterfaceHasNoMethods()
        {
            var description = ServiceInterfaceDescription.Create(typeof(IEmpty));

            IReadOnlyDictionary<int, string> map = TestCodeBuilderModule.InvokeGetMethodNameMap(description);

            Assert.Empty(map);
        }

        [Fact]
        public void ReturnsDictionaryMappingMethodIdToMethodName()
        {
            var description = ServiceInterfaceDescription.Create(typeof(IDummy));

            IReadOnlyDictionary<int, string> map = TestCodeBuilderModule.InvokeGetMethodNameMap(description);

            Assert.Equal(description.Methods.Length, map.Count);
            foreach (MethodDescription method in description.Methods)
                Assert.Equal(method.Name, map[method.Id]);
        }

        interface IEmpty : IService
        {
        }

        interface IDummy : IService
        {
            Task First();
            Task Second();
        }
    }

    sealed class TestCodeBuilderModule(ICodeBuilder codeBuilder) : CodeBuilderModule(codeBuilder)
    {
        internal new ICodeBuilder CodeBuilder => base.CodeBuilder;

        internal static IReadOnlyDictionary<int, string> InvokeGetMethodNameMap(InterfaceDescription interfaceDescription) =>
            GetMethodNameMap(interfaceDescription);
    }
}
