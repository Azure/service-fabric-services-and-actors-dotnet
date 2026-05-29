// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderAttributeTest
{
    readonly CodeBuilderAttribute sut = new();

    public sealed class Constructor : CodeBuilderAttributeTest
    {
        [Fact]
        public void InitializesEnableDebuggingToFalse() =>
            Assert.False(sut.EnableDebugging);
    }

    public sealed class EnableDebugging : CodeBuilderAttributeTest
    {
        [Theory, InlineData(true), InlineData(false)]
        public void IsSetToGivenValue(bool value)
        {
            sut.EnableDebugging = value;
            Assert.Equal(value, sut.EnableDebugging);
        }
    }

    public sealed class IsDebuggingEnabled : CodeBuilderAttributeTest
    {
        [Fact]
        public void ReturnsFalseWhenTypeIsNull() =>
            Assert.False(CodeBuilderAttribute.IsDebuggingEnabled(null));

        [Fact]
        public void ReturnsFalseWhenTypeHasNoAttribute() =>
            Assert.False(CodeBuilderAttribute.IsDebuggingEnabled(typeof(WithoutAttribute)));

        [Fact]
        public void ReturnsFalseWhenAttributeOnTypeHasEnableDebuggingFalse() =>
            Assert.False(CodeBuilderAttribute.IsDebuggingEnabled(typeof(WithDebuggingDisabled)));

        [Fact]
        public void ReturnsTrueWhenAttributeOnTypeHasEnableDebuggingTrue() =>
            Assert.True(CodeBuilderAttribute.IsDebuggingEnabled(typeof(WithDebuggingEnabled)));

        [Fact]
        public void ReturnsTrueWhenAttributeInheritedFromBaseTypeHasEnableDebuggingTrue() =>
            Assert.True(CodeBuilderAttribute.IsDebuggingEnabled(typeof(DerivedFromWithDebuggingEnabled)));

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Cannot substitute Assembly.GetEntryAssembly().
        public void ReturnsTrueWhenEntryAssemblyHasAttributeWithEnableDebuggingTrue() =>
            // The first branch reads the attribute from Assembly.GetEntryAssembly(), which is fixed by the host
            // process. Verifying this branch would require SUT changes to make the entry assembly substitutable.
            throw new NotImplementedException();

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Cannot add [assembly: CodeBuilder] without side effects.
        public void ReturnsTrueWhenTypeAssemblyHasAttributeWithEnableDebuggingTrue() =>
            // Applying [assembly: CodeBuilder(EnableDebugging = true)] to the test assembly is the only way to make
            // type.Assembly.GetCustomAttribute<CodeBuilderAttribute>() return a non-null attribute for a type defined
            // here, but it would change IsDebuggingEnabled results for every other test in this assembly.
            throw new NotImplementedException();

        sealed class WithoutAttribute
        {
        }

        [CodeBuilder]
        sealed class WithDebuggingDisabled
        {
        }

        [CodeBuilder(EnableDebugging = true)]
        class WithDebuggingEnabled
        {
        }

        sealed class DerivedFromWithDebuggingEnabled : WithDebuggingEnabled
        {
        }
    }
}
