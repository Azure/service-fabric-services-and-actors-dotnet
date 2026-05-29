// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System.Threading;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Runtime;

public abstract class CancellationTokenResultTest
{
    readonly CancellationTokenResult sut = new();

    public sealed class CancellationTknSource : CancellationTokenResultTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            using var expected = new CancellationTokenSource();
            sut.CancellationTknSource = expected;
            Assert.Same(expected, sut.CancellationTknSource);
        }
    }

    public sealed class CancellationTokenValid : CancellationTokenResultTest
    {
        [Theory, InlineData(true), InlineData(false)]
        public void IsSetToGivenValue(bool expected)
        {
            sut.CancellationTokenValid = expected;
            Assert.Equal(expected, sut.CancellationTokenValid);
        }
    }
}
