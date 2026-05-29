// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System.Runtime.CompilerServices;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class BuildResultTest
{
    readonly BuildResult sut;

    // Constructor parameters
    readonly CodeBuilderContext buildContext = (CodeBuilderContext)RuntimeHelpers.GetUninitializedObject(typeof(CodeBuilderContext));

    BuildResultTest() => sut = new TestBuildResult(buildContext);

    public sealed class BuildContext : BuildResultTest
    {
        [Fact]
        public void ReturnsValuePassedToConstructor() =>
            Assert.Same(buildContext, sut.BuildContext);
    }

    sealed class TestBuildResult(CodeBuilderContext buildContext) : BuildResult(buildContext);
}
