// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using Inspector;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class BuildResultTest
{
    readonly BuildResult sut;
    readonly CodeBuilderContext buildContext = Type<CodeBuilderContext>.Uninitialized();

    BuildResultTest() => sut = new TestBuildResult(buildContext);

    public sealed class BuildContext : BuildResultTest
    {
        [Fact]
        public void ReturnsValuePassedToConstructor() =>
            Assert.Same(buildContext, sut.BuildContext);
    }

    sealed class TestBuildResult(CodeBuilderContext buildContext) : BuildResult(buildContext);
}
