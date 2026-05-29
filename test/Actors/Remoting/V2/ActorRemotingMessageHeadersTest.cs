// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Fabric;
using Fuzzy;
using Microsoft.ServiceFabric.Actors.Tests;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2;

public abstract class ActorRemotingMessageHeadersTest
{
    readonly ActorRemotingMessageHeaders sut = new();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class ActorId : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            Actors.ActorId value = fuzzy.ActorId();
            sut.ActorId = value;
            Assert.Same(value, sut.ActorId);
        }
    }

    public sealed class AddHeader : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void StoresHeaderValueUnderGivenName()
        {
            string name = fuzzy.String();
            byte[] value = fuzzy.Array(fuzzy.Byte);
            sut.AddHeader(name, value);
            Assert.True(sut.TryGetHeaderValue(name, out byte[] actual));
            Assert.Same(value, actual);
        }

        [Fact]
        public void ThrowsFabricElementAlreadyExistsExceptionWhenHeaderNameAlreadyAdded()
        {
            string name = fuzzy.String();
            sut.AddHeader(name, fuzzy.Array(fuzzy.Byte));
            Assert.Throws<FabricElementAlreadyExistsException>(() => sut.AddHeader(name, fuzzy.Array(fuzzy.Byte)));
        }
    }

    public sealed class CallContext : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            string value = fuzzy.String();
            sut.CallContext = value;
            Assert.Same(value, sut.CallContext);
        }
    }

    public sealed class InterfaceId : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            int value = fuzzy.Int32();
            sut.InterfaceId = value;
            Assert.Equal(value, sut.InterfaceId);
        }
    }

    public sealed class InvocationId : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            string value = fuzzy.String();
            sut.InvocationId = value;
            Assert.Same(value, sut.InvocationId);
        }
    }

    public sealed class MethodId : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            int value = fuzzy.Int32();
            sut.MethodId = value;
            Assert.Equal(value, sut.MethodId);
        }
    }

    public sealed class MethodName : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            string value = fuzzy.String();
            sut.MethodName = value;
            Assert.Same(value, sut.MethodName);
        }
    }

    public sealed class RequestId : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void IsSetToGivenValue()
        {
            Guid value = Guid.NewGuid();
            sut.RequestId = value;
            Assert.Equal(value, sut.RequestId);
        }
    }

    public sealed class TryGetHeaderValue : ActorRemotingMessageHeadersTest
    {
        [Fact]
        public void ReturnsFalseAndNullWhenHeaderNameWasNotAdded()
        {
            Assert.False(sut.TryGetHeaderValue(fuzzy.String(), out byte[] actual));
            Assert.Null(actual);
        }

        [Fact]
        public void ReturnsTrueAndValueWhenHeaderNameWasAdded()
        {
            string name = fuzzy.String();
            byte[] value = fuzzy.Array(fuzzy.Byte);
            sut.AddHeader(name, value);
            Assert.True(sut.TryGetHeaderValue(name, out byte[] actual));
            Assert.Same(value, actual);
        }
    }
}
