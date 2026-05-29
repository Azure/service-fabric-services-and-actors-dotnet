// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Reflection;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderAttributeTest
{
    readonly CodeBuilderAttribute sut = new();

    public sealed class EnableDebugging : CodeBuilderAttributeTest
    {
        [Fact]
        public void ReturnsFalseByDefault() =>
            Assert.False(sut.EnableDebugging);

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

        [Fact]
        public void ReturnsTrueWhenTypeAssemblyHasAttributeWithEnableDebuggingTrue()
        {
            var assembly = new Mock<TestAssembly>();
            Attribute[] attributes = [new CodeBuilderAttribute { EnableDebugging = true }];
            _ = assembly
                .Setup(_ => _.GetCustomAttributes(typeof(CodeBuilderAttribute), It.IsAny<bool>()))
                .Returns(attributes);
            var type = new Mock<Type>();
            _ = type.Setup(_ => _.Assembly).Returns(assembly.Object);

            Assert.True(CodeBuilderAttribute.IsDebuggingEnabled(type.Object));
        }

        sealed class WithoutAttribute
        {
        }

        [CodeBuilder(EnableDebugging = false)]
        sealed class WithDebuggingDisabled
        {
        }

        [CodeBuilder(EnableDebugging = true)]
        abstract class WithDebuggingEnabled
        {
        }

        sealed class DerivedFromWithDebuggingEnabled : WithDebuggingEnabled
        {
        }

        public class TestAssembly : Assembly { }
    }
}
