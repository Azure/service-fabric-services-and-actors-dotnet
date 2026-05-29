// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using Fuzzy;
using Inspector;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderTest
{
    readonly TestCodeBuilder sut;

    // Constructor parameters
    readonly ICodeBuilderNames codeBuilderNames = Mock.Of<ICodeBuilderNames>();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    CodeBuilderTest() =>
        sut = new TestCodeBuilder(codeBuilderNames);

    public sealed class GetOrBuilderMethodDispatcher : CodeBuilderTest
    {
        new readonly ICodeBuilder sut;

        // Method parameters
        readonly Type interfaceType = fuzzy.Type();

        readonly MethodDispatcherBuildResult built = Type<MethodDispatcherBuildResult>.Uninitialized();

        public GetOrBuilderMethodDispatcher()
        {
            sut = base.sut;
            base.sut.OnBuildMethodDispatcher = _ => built;
        }

        [Fact]
        public void ReturnsResultBuiltForGivenInterfaceType()
        {
            MethodDispatcherBuildResult actual = sut.GetOrBuilderMethodDispatcher(interfaceType);

            Assert.Same(built, actual);
            Assert.Same(interfaceType, Assert.Single(base.sut.BuildMethodDispatcherCalls));
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenInterfaceTypeIsNull() =>
            Assert.Throws<ArgumentNullException>(() => sut.GetOrBuilderMethodDispatcher(null));

        [Fact]
        public void CachesResultByInterfaceType()
        {
            MethodDispatcherBuildResult first = sut.GetOrBuilderMethodDispatcher(interfaceType);
            base.sut.OnBuildMethodDispatcher = _ => Type<MethodDispatcherBuildResult>.Uninitialized();

            MethodDispatcherBuildResult second = sut.GetOrBuilderMethodDispatcher(interfaceType);

            Assert.Same(first, second);
            Assert.Same(interfaceType, Assert.Single(base.sut.BuildMethodDispatcherCalls));
        }

        [Fact]
        public void BuildsSeparateResultForEachInterfaceType()
        {
            Type other = fuzzy.Type(interfaceType);
            var otherBuilt = Type<MethodDispatcherBuildResult>.Uninitialized();
            base.sut.OnBuildMethodDispatcher = t => t == interfaceType ? built : otherBuilt;

            Assert.Same(built, sut.GetOrBuilderMethodDispatcher(interfaceType));
            Assert.Same(otherBuilt, sut.GetOrBuilderMethodDispatcher(other));
            Assert.Collection(base.sut.BuildMethodDispatcherCalls,
                x => Assert.Same(interfaceType, x),
                x => Assert.Same(other, x));
        }
    }

    public sealed class GetOrBuildMethodBodyTypes : CodeBuilderTest
    {
        new readonly ICodeBuilder sut;

        // Method parameters
        readonly Type interfaceType = fuzzy.Type();

        readonly MethodBodyTypesBuildResult built = Type<MethodBodyTypesBuildResult>.Uninitialized();

        public GetOrBuildMethodBodyTypes()
        {
            sut = base.sut;
            base.sut.OnBuildMethodBodyTypes = _ => built;
        }

        [Fact]
        public void ReturnsResultBuiltForGivenInterfaceType()
        {
            MethodBodyTypesBuildResult actual = sut.GetOrBuildMethodBodyTypes(interfaceType);

            Assert.Same(built, actual);
            Assert.Same(interfaceType, Assert.Single(base.sut.BuildMethodBodyTypesCalls));
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenInterfaceTypeIsNull() =>
            Assert.Throws<ArgumentNullException>(() => sut.GetOrBuildMethodBodyTypes(null));

        [Fact]
        public void CachesResultByInterfaceType()
        {
            MethodBodyTypesBuildResult first = sut.GetOrBuildMethodBodyTypes(interfaceType);
            base.sut.OnBuildMethodBodyTypes = _ => Type<MethodBodyTypesBuildResult>.Uninitialized();

            MethodBodyTypesBuildResult second = sut.GetOrBuildMethodBodyTypes(interfaceType);

            Assert.Same(first, second);
            Assert.Same(interfaceType, Assert.Single(base.sut.BuildMethodBodyTypesCalls));
        }

        [Fact]
        public void BuildsSeparateResultForEachInterfaceType()
        {
            Type other = fuzzy.Type(interfaceType);
            var otherBuilt = Type<MethodBodyTypesBuildResult>.Uninitialized();
            base.sut.OnBuildMethodBodyTypes = t => t == interfaceType ? built : otherBuilt;

            Assert.Same(built, sut.GetOrBuildMethodBodyTypes(interfaceType));
            Assert.Same(otherBuilt, sut.GetOrBuildMethodBodyTypes(other));
            Assert.Collection(base.sut.BuildMethodBodyTypesCalls,
                x => Assert.Same(interfaceType, x),
                x => Assert.Same(other, x));
        }
    }

    public sealed class GetOrBuildProxyGenerator : CodeBuilderTest
    {
        new readonly ICodeBuilder sut;

        // Method parameters
        readonly Type interfaceType = fuzzy.Type();

        readonly ProxyGeneratorBuildResult built = Type<ProxyGeneratorBuildResult>.Uninitialized();

        public GetOrBuildProxyGenerator()
        {
            sut = base.sut;
            base.sut.OnBuildProxyGenerator = _ => built;
        }

        [Fact]
        public void ReturnsResultBuiltForGivenInterfaceType()
        {
            ProxyGeneratorBuildResult actual = sut.GetOrBuildProxyGenerator(interfaceType);

            Assert.Same(built, actual);
            Assert.Same(interfaceType, Assert.Single(base.sut.BuildProxyGeneratorCalls));
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenInterfaceTypeIsNull() =>
            Assert.Throws<ArgumentNullException>(() => sut.GetOrBuildProxyGenerator(null));

        [Fact]
        public void CachesResultByInterfaceType()
        {
            ProxyGeneratorBuildResult first = sut.GetOrBuildProxyGenerator(interfaceType);
            base.sut.OnBuildProxyGenerator = _ => Type<ProxyGeneratorBuildResult>.Uninitialized();

            ProxyGeneratorBuildResult second = sut.GetOrBuildProxyGenerator(interfaceType);

            Assert.Same(first, second);
            Assert.Same(interfaceType, Assert.Single(base.sut.BuildProxyGeneratorCalls));
        }

        [Fact]
        public void BuildsSeparateResultForEachInterfaceType()
        {
            Type other = fuzzy.Type(interfaceType);
            var otherBuilt = Type<ProxyGeneratorBuildResult>.Uninitialized();
            base.sut.OnBuildProxyGenerator = t => t == interfaceType ? built : otherBuilt;

            Assert.Same(built, sut.GetOrBuildProxyGenerator(interfaceType));
            Assert.Same(otherBuilt, sut.GetOrBuildProxyGenerator(other));
            Assert.Collection(base.sut.BuildProxyGeneratorCalls,
                x => Assert.Same(interfaceType, x),
                x => Assert.Same(other, x));
        }
    }

    public sealed class Names : CodeBuilderTest
    {
        new readonly ICodeBuilder sut;

        public Names() => sut = base.sut;

        [Fact]
        public void ReturnsValuePassedToConstructor() =>
            Assert.Same(codeBuilderNames, sut.Names);
    }

    public sealed class TryGetMethodDispatcher : CodeBuilderTest
    {
        // Method parameters
        readonly Type interfaceType = fuzzy.Type();

        readonly MethodDispatcherBuildResult result = Type<MethodDispatcherBuildResult>.Uninitialized();

        [Fact]
        public void ReturnsTrueAndSetsBuilderMethodDispatcherWhenInterfaceTypeWasAdded()
        {
            sut.UpdateMethodDispatcherBuildMap(interfaceType, result);

            bool actual = sut.TryGetMethodDispatcher(interfaceType, out MethodDispatcherBuildResult builderMethodDispatcher);

            Assert.True(actual);
            Assert.Same(result, builderMethodDispatcher);
        }

        [Fact]
        public void ReturnsFalseAndSetsBuilderMethodDispatcherToNullWhenInterfaceTypeWasNotAdded()
        {
            bool actual = sut.TryGetMethodDispatcher(interfaceType, out MethodDispatcherBuildResult builderMethodDispatcher);

            Assert.False(actual);
            Assert.Null(builderMethodDispatcher);
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenInterfaceTypeIsNull() =>
            Assert.Throws<ArgumentNullException>(() => sut.TryGetMethodDispatcher(null, out _));
    }

    public sealed class TryGetProxyGenerator : CodeBuilderTest
    {
        // Method parameters
        readonly Type interfaceType = fuzzy.Type();

        readonly ProxyGeneratorBuildResult result = Type<ProxyGeneratorBuildResult>.Uninitialized();

        [Fact]
        public void ReturnsTrueAndSetsOrBuildProxyGeneratorWhenInterfaceTypeWasAdded()
        {
            sut.UpdateProxyGeneratorMap(interfaceType, result);

            bool actual = sut.TryGetProxyGenerator(interfaceType, out ProxyGeneratorBuildResult orBuildProxyGenerator);

            Assert.True(actual);
            Assert.Same(result, orBuildProxyGenerator);
        }

        [Fact]
        public void ReturnsFalseAndSetsOrBuildProxyGeneratorToNullWhenInterfaceTypeWasNotAdded()
        {
            bool actual = sut.TryGetProxyGenerator(interfaceType, out ProxyGeneratorBuildResult orBuildProxyGenerator);

            Assert.False(actual);
            Assert.Null(orBuildProxyGenerator);
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenInterfaceTypeIsNull() =>
            Assert.Throws<ArgumentNullException>(() => sut.TryGetProxyGenerator(null, out _));
    }

    public sealed class UpdateMethodDispatcherBuildMap : CodeBuilderTest
    {
        // Method parameters
        readonly Type interfaceType = fuzzy.Type();
        readonly MethodDispatcherBuildResult result = Type<MethodDispatcherBuildResult>.Uninitialized();

        [Fact]
        public void AddsEntryRetrievableByTryGetMethodDispatcher()
        {
            sut.UpdateMethodDispatcherBuildMap(interfaceType, result);

            Assert.True(sut.TryGetMethodDispatcher(interfaceType, out MethodDispatcherBuildResult actual));
            Assert.Same(result, actual);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenInterfaceTypeWasAlreadyAdded()
        {
            sut.UpdateMethodDispatcherBuildMap(interfaceType, result);

            _ = Assert.Throws<ArgumentException>(
                () => sut.UpdateMethodDispatcherBuildMap(interfaceType, Type<MethodDispatcherBuildResult>.Uninitialized()));
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenInterfaceTypeIsNull() =>
            Assert.Throws<ArgumentNullException>(() => sut.UpdateMethodDispatcherBuildMap(null, result));
    }

    public sealed class UpdateProxyGeneratorMap : CodeBuilderTest
    {
        // Method parameters
        readonly Type interfaceType = fuzzy.Type();
        readonly ProxyGeneratorBuildResult result = Type<ProxyGeneratorBuildResult>.Uninitialized();

        [Fact]
        public void AddsEntryRetrievableByTryGetProxyGenerator()
        {
            sut.UpdateProxyGeneratorMap(interfaceType, result);

            Assert.True(sut.TryGetProxyGenerator(interfaceType, out ProxyGeneratorBuildResult actual));
            Assert.Same(result, actual);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenInterfaceTypeWasAlreadyAdded()
        {
            sut.UpdateProxyGeneratorMap(interfaceType, result);

            _ = Assert.Throws<ArgumentException>(
                () => sut.UpdateProxyGeneratorMap(interfaceType, Type<ProxyGeneratorBuildResult>.Uninitialized()));
        }

        [Fact]
        public void ThrowsArgumentNullExceptionWhenInterfaceTypeIsNull() =>
            Assert.Throws<ArgumentNullException>(() => sut.UpdateProxyGeneratorMap(null, result));
    }

    sealed class TestCodeBuilder(ICodeBuilderNames codeBuilderNames) : CodeBuilder(codeBuilderNames)
    {
        internal Func<Type, MethodDispatcherBuildResult> OnBuildMethodDispatcher =
            _ => throw new InvalidOperationException($"{nameof(OnBuildMethodDispatcher)} not set");
        internal Func<Type, MethodBodyTypesBuildResult> OnBuildMethodBodyTypes =
            _ => throw new InvalidOperationException($"{nameof(OnBuildMethodBodyTypes)} not set");
        internal Func<Type, ProxyGeneratorBuildResult> OnBuildProxyGenerator =
            _ => throw new InvalidOperationException($"{nameof(OnBuildProxyGenerator)} not set");

        internal readonly List<Type> BuildMethodDispatcherCalls = [];
        internal readonly List<Type> BuildMethodBodyTypesCalls = [];
        internal readonly List<Type> BuildProxyGeneratorCalls = [];

        internal new bool TryGetMethodDispatcher(Type interfaceType, out MethodDispatcherBuildResult builderMethodDispatcher) =>
            base.TryGetMethodDispatcher(interfaceType, out builderMethodDispatcher);

        internal new void UpdateMethodDispatcherBuildMap(Type interfaceType, MethodDispatcherBuildResult result) =>
            base.UpdateMethodDispatcherBuildMap(interfaceType, result);

        internal new bool TryGetProxyGenerator(Type interfaceType, out ProxyGeneratorBuildResult orBuildProxyGenerator) =>
            base.TryGetProxyGenerator(interfaceType, out orBuildProxyGenerator);

        internal new void UpdateProxyGeneratorMap(Type interfaceType, ProxyGeneratorBuildResult result) =>
            base.UpdateProxyGeneratorMap(interfaceType, result);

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
