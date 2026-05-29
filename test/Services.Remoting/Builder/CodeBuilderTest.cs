// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using Inspector;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderTest
{
    readonly TestCodeBuilder sut;
    readonly ICodeBuilder it;

    readonly ICodeBuilderNames codeBuilderNames = Mock.Of<ICodeBuilderNames>();

    CodeBuilderTest()
    {
        sut = new TestCodeBuilder(codeBuilderNames);
        it = sut;
    }

    public sealed class Names : CodeBuilderTest
    {
        [Fact]
        public void ReturnsValuePassedToConstructor() =>
            Assert.Same(codeBuilderNames, it.Names);
    }

    public sealed class GetOrBuilderMethodDispatcher : CodeBuilderTest
    {
        readonly Type interfaceType = typeof(IDisposable);

        readonly MethodDispatcherBuildResult built = new(Type<CodeBuilderContext>.Uninitialized());

        public GetOrBuilderMethodDispatcher() =>
            sut.OnBuildMethodDispatcher = _ => built;

        [Fact]
        public void ReturnsResultBuiltForGivenInterfaceType()
        {
            MethodDispatcherBuildResult actual = it.GetOrBuilderMethodDispatcher(interfaceType);

            Assert.Same(built, actual);
            Assert.Equal(new[] { interfaceType }, sut.BuildMethodDispatcherCalls);
        }

        [Fact]
        public void CachesResultByInterfaceType()
        {
            MethodDispatcherBuildResult first = it.GetOrBuilderMethodDispatcher(interfaceType);
            sut.OnBuildMethodDispatcher = _ => new MethodDispatcherBuildResult(Type<CodeBuilderContext>.Uninitialized());

            MethodDispatcherBuildResult second = it.GetOrBuilderMethodDispatcher(interfaceType);

            Assert.Same(first, second);
            Assert.Equal(new[] { interfaceType }, sut.BuildMethodDispatcherCalls);
        }

        [Fact]
        public void BuildsSeparateResultForEachInterfaceType()
        {
            var other = typeof(IComparable);
            var otherBuilt = new MethodDispatcherBuildResult(Type<CodeBuilderContext>.Uninitialized());
            sut.OnBuildMethodDispatcher = t => t == interfaceType ? built : otherBuilt;

            Assert.Same(built, it.GetOrBuilderMethodDispatcher(interfaceType));
            Assert.Same(otherBuilt, it.GetOrBuilderMethodDispatcher(other));
            Assert.Equal(new[] { interfaceType, other }, sut.BuildMethodDispatcherCalls);
        }
    }

    public sealed class GetOrBuildMethodBodyTypes : CodeBuilderTest
    {
        readonly Type interfaceType = typeof(IDisposable);

        readonly MethodBodyTypesBuildResult built = new(Type<CodeBuilderContext>.Uninitialized());

        public GetOrBuildMethodBodyTypes() =>
            sut.OnBuildMethodBodyTypes = _ => built;

        [Fact]
        public void ReturnsResultBuiltForGivenInterfaceType()
        {
            MethodBodyTypesBuildResult actual = it.GetOrBuildMethodBodyTypes(interfaceType);

            Assert.Same(built, actual);
            Assert.Equal(new[] { interfaceType }, sut.BuildMethodBodyTypesCalls);
        }

        [Fact]
        public void CachesResultByInterfaceType()
        {
            MethodBodyTypesBuildResult first = it.GetOrBuildMethodBodyTypes(interfaceType);
            sut.OnBuildMethodBodyTypes = _ => new MethodBodyTypesBuildResult(Type<CodeBuilderContext>.Uninitialized());

            MethodBodyTypesBuildResult second = it.GetOrBuildMethodBodyTypes(interfaceType);

            Assert.Same(first, second);
            Assert.Equal(new[] { interfaceType }, sut.BuildMethodBodyTypesCalls);
        }

        [Fact]
        public void BuildsSeparateResultForEachInterfaceType()
        {
            var other = typeof(IComparable);
            var otherBuilt = new MethodBodyTypesBuildResult(Type<CodeBuilderContext>.Uninitialized());
            sut.OnBuildMethodBodyTypes = t => t == interfaceType ? built : otherBuilt;

            Assert.Same(built, it.GetOrBuildMethodBodyTypes(interfaceType));
            Assert.Same(otherBuilt, it.GetOrBuildMethodBodyTypes(other));
            Assert.Equal(new[] { interfaceType, other }, sut.BuildMethodBodyTypesCalls);
        }
    }

    public sealed class GetOrBuildProxyGenerator : CodeBuilderTest
    {
        readonly Type interfaceType = typeof(IDisposable);

        readonly ProxyGeneratorBuildResult built = new(Type<CodeBuilderContext>.Uninitialized());

        public GetOrBuildProxyGenerator() =>
            sut.OnBuildProxyGenerator = _ => built;

        [Fact]
        public void ReturnsResultBuiltForGivenInterfaceType()
        {
            ProxyGeneratorBuildResult actual = it.GetOrBuildProxyGenerator(interfaceType);

            Assert.Same(built, actual);
            Assert.Equal(new[] { interfaceType }, sut.BuildProxyGeneratorCalls);
        }

        [Fact]
        public void CachesResultByInterfaceType()
        {
            ProxyGeneratorBuildResult first = it.GetOrBuildProxyGenerator(interfaceType);
            sut.OnBuildProxyGenerator = _ => new ProxyGeneratorBuildResult(Type<CodeBuilderContext>.Uninitialized());

            ProxyGeneratorBuildResult second = it.GetOrBuildProxyGenerator(interfaceType);

            Assert.Same(first, second);
            Assert.Equal(new[] { interfaceType }, sut.BuildProxyGeneratorCalls);
        }

        [Fact]
        public void BuildsSeparateResultForEachInterfaceType()
        {
            var other = typeof(IComparable);
            var otherBuilt = new ProxyGeneratorBuildResult(Type<CodeBuilderContext>.Uninitialized());
            sut.OnBuildProxyGenerator = t => t == interfaceType ? built : otherBuilt;

            Assert.Same(built, it.GetOrBuildProxyGenerator(interfaceType));
            Assert.Same(otherBuilt, it.GetOrBuildProxyGenerator(other));
            Assert.Equal(new[] { interfaceType, other }, sut.BuildProxyGeneratorCalls);
        }
    }

    sealed class TestCodeBuilder(ICodeBuilderNames codeBuilderNames) : CodeBuilder(codeBuilderNames)
    {
        internal Func<Type, MethodDispatcherBuildResult> OnBuildMethodDispatcher;
        internal Func<Type, MethodBodyTypesBuildResult> OnBuildMethodBodyTypes;
        internal Func<Type, ProxyGeneratorBuildResult> OnBuildProxyGenerator;

        internal readonly List<Type> BuildMethodDispatcherCalls = [];
        internal readonly List<Type> BuildMethodBodyTypesCalls = [];
        internal readonly List<Type> BuildProxyGeneratorCalls = [];

        protected override MethodDispatcherBuildResult BuildMethodDispatcher(Type interfaceType)
        {
            BuildMethodDispatcherCalls.Add(interfaceType);
            return OnBuildMethodDispatcher(interfaceType);
        }

        protected override MethodBodyTypesBuildResult BuildMethodBodyTypes(Type interfaceType)
        {
            BuildMethodBodyTypesCalls.Add(interfaceType);
            return OnBuildMethodBodyTypes(interfaceType);
        }

        protected override ProxyGeneratorBuildResult BuildProxyGenerator(Type interfaceType)
        {
            BuildProxyGeneratorCalls.Add(interfaceType);
            return OnBuildProxyGenerator(interfaceType);
        }
    }
}
