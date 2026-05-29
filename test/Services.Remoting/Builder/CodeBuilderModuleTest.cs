// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Inspector;
using Microsoft.ServiceFabric.Services.Remoting.Description;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderModuleTest
{
    readonly TestCodeBuilderModule sut;
    readonly ICodeBuilder codeBuilder = Mock.Of<ICodeBuilder>();

    CodeBuilderModuleTest() =>
        sut = new TestCodeBuilderModule(codeBuilder);

    public sealed class CodeBuilder : CodeBuilderModuleTest
    {
        [Fact]
        public void ReturnsValuePassedToConstructor() =>
            Assert.Same(codeBuilder, sut.CodeBuilder);
    }

    public sealed class Constructor : CodeBuilderModuleTest
    {
        // TODO: SUT bug. Missing argument validation
        [Fact(Explicit = true)]
        public void ThrowsArgumentNullExceptionWhenCodeBuilderIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new TestCodeBuilderModule(null));
            string expected = typeof(CodeBuilderModule).Constructor().Parameter<ICodeBuilder>().Name;
            Assert.Equal(expected, exception.ParamName);
        }
    }

    public sealed class GetMethodNameMap : CodeBuilderModuleTest
    {
        [Fact]
        public void ReturnsDictionaryMappingMethodIdToMethodName()
        {
            var description = ServiceInterfaceDescription.Create(typeof(IDummy));

            IReadOnlyDictionary<int, string> map = TestCodeBuilderModule.GetMethodNameMap(description);

            Assert.Equal(description.Methods.Length, map.Count);
            foreach (MethodDescription method in description.Methods)
                Assert.Equal(method.Name, map[method.Id]);
        }

        // TODO: SUT bug. Missing argument validation
        [Fact(Explicit = true)]
        public void ThrowsArgumentNullExceptionWhenInterfaceDescriptionIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => TestCodeBuilderModule.GetMethodNameMap(null));
            string expected = typeof(CodeBuilderModule)
                .Method<Func<InterfaceDescription, IReadOnlyDictionary<int, string>>>()
                .Parameter<InterfaceDescription>().Name;
            Assert.Equal(expected, exception.ParamName);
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

        internal static new IReadOnlyDictionary<int, string> GetMethodNameMap(InterfaceDescription interfaceDescription) =>
            CodeBuilderModule.GetMethodNameMap(interfaceDescription);
    }
}
