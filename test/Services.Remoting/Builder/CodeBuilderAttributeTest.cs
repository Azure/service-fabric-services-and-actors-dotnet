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
        Type type;

        [Fact]
        public void ReturnsFalseWhenTypeIsNull() =>
            Assert.False(CodeBuilderAttribute.IsDebuggingEnabled(type));

        [Fact]
        public void ReturnsFalseWhenTypeHasNoAttribute()
        {
            type = typeof(WithoutAttribute);
            Assert.False(CodeBuilderAttribute.IsDebuggingEnabled(type));
        }

        [Fact]
        public void ReturnsFalseWhenAttributeOnTypeHasEnableDebuggingFalse()
        {
            type = typeof(WithDebuggingDisabled);
            Assert.False(CodeBuilderAttribute.IsDebuggingEnabled(type));
        }

        [Fact]
        public void ReturnsTrueWhenAttributeOnTypeHasEnableDebuggingTrue()
        {
            type = typeof(WithDebuggingEnabled);
            Assert.True(CodeBuilderAttribute.IsDebuggingEnabled(type));
        }

        [Fact]
        public void ReturnsTrueWhenAttributeInheritedFromBaseTypeHasEnableDebuggingTrue()
        {
            type = typeof(DerivedFromWithDebuggingEnabled);
            Assert.True(CodeBuilderAttribute.IsDebuggingEnabled(type));
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Cannot substitute Assembly.GetEntryAssembly().
        public void ReturnsTrueWhenEntryAssemblyHasAttributeWithEnableDebuggingTrue() =>
            // The first branch reads the attribute from Assembly.GetEntryAssembly(), which is fixed by the host
            // process. Verifying this branch would require SUT changes to make the entry assembly substitutable.
            throw new NotImplementedException();

        [Fact]
        public void ReturnsTrueWhenTypeAssemblyHasAttributeWithEnableDebuggingTrue()
        {
            var assembly = new Mock<Assembly>();
            Attribute[] attributes = [new CodeBuilderAttribute { EnableDebugging = true }];
            _ = assembly
                .Setup(_ => _.GetCustomAttributes(typeof(CodeBuilderAttribute), true))
                .Returns(attributes);
            var typeMock = new Mock<Type>();
            _ = typeMock.Setup(_ => _.Assembly).Returns(assembly.Object);
            type = typeMock.Object;

            Assert.True(CodeBuilderAttribute.IsDebuggingEnabled(type));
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
    }
}
