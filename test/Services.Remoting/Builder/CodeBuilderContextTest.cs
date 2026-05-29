// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderContextTest
{
    readonly CodeBuilderContext sut;

    // Constructor parameters
    readonly string assemblyName = fuzzy.String().LettersOrDigits();
    readonly string assemblyNamespace = fuzzy.String().LettersOrDigits();
    readonly bool enableDebugging = fuzzy.Boolean();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    CodeBuilderContextTest() =>
        sut = new CodeBuilderContext(assemblyName, assemblyNamespace, enableDebugging);

    public sealed class AssemblyBuilder : CodeBuilderContextTest
    {
        [Fact]
        public void ReturnsAssemblyBuilderCreatedWithGivenAssemblyName() =>
            Assert.Equal(assemblyName, sut.AssemblyBuilder.GetName().Name);
    }

    public sealed class AssemblyNamespace : CodeBuilderContextTest
    {
        [Fact]
        public void ReturnsValuePassedToConstructor() =>
            Assert.Equal(assemblyNamespace, sut.AssemblyNamespace);
    }

    public sealed class Complete : CodeBuilderContextTest
    {
        [Fact]
        public void DoesNothingOnDotNet() =>
            sut.Complete();
    }

    public sealed class ModuleBuilder : CodeBuilderContextTest
    {
        [Fact]
        public void ReturnsModuleBuilderCreatedInAssemblyBuilder() =>
            Assert.Same(sut.AssemblyBuilder, sut.ModuleBuilder.Assembly);
    }
}
