// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Fabric;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.FabricTransport.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.FabricTransport.Client;

public abstract class FabricTransportServiceRemotingClientTest
{
    readonly FabricTransportServiceRemotingClient sut;

    // Constructor parameters
    // ServiceRemotingMessageSerializersManager's constructor allocates non-trivial collaborators (header serializer,
    // serialization provider, body serializer cache). Bypass initialization so the shared fixture supplies a non-null
    // instance without that overhead; tests that exercise serialization pin specific behavior on their own instances.
    readonly ServiceRemotingMessageSerializersManager serializersManager = Type<ServiceRemotingMessageSerializersManager>.Uninitialized();
    // FabricTransportClient has a protected default constructor and its public constructor invokes native code. Bypass
    // initialization so tests that don't dispatch through the transport can share a non-null instance via the base fixture.
    readonly FabricTransportClient fabricTransportClient = Type<FabricTransportClient>.Uninitialized();
    readonly FabricTransportRemotingClientEventHandler remotingHandler = new();
    readonly ExceptionDeserializer exceptionDeserializer = new([]);

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    FabricTransportServiceRemotingClientTest() =>
        sut = new(serializersManager, fabricTransportClient, remotingHandler, exceptionDeserializer);

    public sealed class Abort : FabricTransportServiceRemotingClientTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportClient.Abort cannot be intercepted in tests.
        public void SetsIsValidToFalseAndAbortsTransportClient()
        {
            // The SUT depends on the concrete FabricTransportClient and calls its non-virtual Abort() method, which
            // dereferences the private nativeClient field initialized only by the public constructor's native COM call.
            // A test double cannot intercept the call, and an instance bypassing that constructor would throw on Abort().
            // Verifying IsValid transitions to false and the transport client is aborted requires product testability
            // changes (e.g. an interface seam or virtual members) that are out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class ConnectionAddress : FabricTransportServiceRemotingClientTest
    {
        [Fact]
        public void ReturnsConnectionAddressOfTransportClient()
        {
            // FabricTransportClient.ConnectionAddress has a private setter; set the backing field via Inspector.
            string value = fuzzy.String();
            fabricTransportClient.Property<string>().Set(value);

            Assert.Same(value, sut.ConnectionAddress);
        }
    }

    public sealed class Constructor : FabricTransportServiceRemotingClientTest
    {
        [Fact]
        public void InitializesIsValidToTrue() =>
            Assert.True(sut.IsValid);

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor does not validate serializersManager; consuming members dereference it and throw NullReferenceException.
        public void ThrowsArgumentNullExceptionWhenSerializersManagerIsNull()
        {
            // The constructor stores the null reference without validation. RequestResponseAsync later dereferences
            // serializersManager to obtain the header and body serializers, surfacing the bug as a low-level
            // NullReferenceException. This test pins down the desired post-fix behavior: the constructor should throw
            // ArgumentNullException naming the offending parameter.
            var thrown = Assert.Throws<ArgumentNullException>(() =>
                new FabricTransportServiceRemotingClient(null, fabricTransportClient, remotingHandler, exceptionDeserializer));
            Assert.Equal(sut.Constructor().Parameter<ServiceRemotingMessageSerializersManager>().Name, thrown.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor does not validate fabricTransportClient; consuming members dereference it and throw NullReferenceException.
        public void ThrowsArgumentNullExceptionWhenFabricTransportClientIsNull()
        {
            // The constructor stores the null reference without validation. ConnectionAddress, OpenAsync,
            // RequestResponseAsync, and Abort later dereference fabricTransportClient, surfacing the bug as a low-level
            // NullReferenceException. This test pins down the desired post-fix behavior: the constructor should throw
            // ArgumentNullException naming the offending parameter.
            var thrown = Assert.Throws<ArgumentNullException>(() =>
                new FabricTransportServiceRemotingClient(serializersManager, null, remotingHandler, exceptionDeserializer));
            Assert.Equal(sut.Constructor().Parameter<FabricTransportClient>().Name, thrown.ParamName);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor does not validate exceptionDeserializer; RequestResponseAsync dereferences it and throws NullReferenceException.
        public void ThrowsArgumentNullExceptionWhenExceptionDeserializerIsNull()
        {
            // The constructor stores the null reference without validation. RequestResponseAsync later dereferences
            // exceptionDeserializer when the response carries a remote exception header, surfacing the bug as a
            // low-level NullReferenceException. This test pins down the desired post-fix behavior: the constructor
            // should throw ArgumentNullException naming the offending parameter.
            var thrown = Assert.Throws<ArgumentNullException>(() =>
                new FabricTransportServiceRemotingClient(serializersManager, fabricTransportClient, remotingHandler, null));
            Assert.Equal(sut.Constructor().Parameter<ExceptionDeserializer>().Name, thrown.ParamName);
        }
    }

    public sealed class Endpoint : FabricTransportServiceRemotingClientTest
    {
        // System.Fabric.ResolvedServiceEndpoint is sealed with no public constructor; bypass initialization to obtain a unique instance.
        readonly ResolvedServiceEndpoint value = Type<ResolvedServiceEndpoint>.Uninitialized();

        [Fact]
        public void GetterReturnsValueSetBySetter()
        {
            sut.Endpoint = value;
            Assert.Same(value, sut.Endpoint);
        }

        [Fact]
        public void ForwardsValueToRemotingHandler()
        {
            sut.Endpoint = value;
            Assert.Same(value, remotingHandler.Field<FabricTransportServiceRemotingClient>().Value.Endpoint);
        }

        [Fact]
        public void DoesNotThrowWhenRemotingHandlerIsNull() =>
            new FabricTransportServiceRemotingClient(serializersManager, fabricTransportClient, null, exceptionDeserializer).Endpoint = value;
    }

    public sealed class ListenerName : FabricTransportServiceRemotingClientTest
    {
        readonly string value = fuzzy.String();

        [Fact]
        public void GetterReturnsValueSetBySetter()
        {
            sut.ListenerName = value;
            Assert.Same(value, sut.ListenerName);
        }

        [Fact]
        public void ForwardsValueToRemotingHandler()
        {
            sut.ListenerName = value;
            Assert.Same(value, remotingHandler.Field<FabricTransportServiceRemotingClient>().Value.ListenerName);
        }

        [Fact]
        public void DoesNotThrowWhenRemotingHandlerIsNull() =>
            new FabricTransportServiceRemotingClient(serializersManager, fabricTransportClient, null, exceptionDeserializer).ListenerName = value;
    }

    public sealed class OpenAsync : FabricTransportServiceRemotingClientTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. FabricTransportClient.OpenAsync cannot be intercepted in tests.
        public Task DelegatesToTransportClient()
        {
            // OpenAsync forwards directly to FabricTransportClient.OpenAsync, a non-virtual instance method that
            // dereferences the private nativeClient field initialized only by the public constructor's native COM call.
            // A test double cannot intercept the call, and an instance bypassing that constructor would throw on OpenAsync().
            // Exercising this delegation requires product testability changes that are out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }
    }

    public sealed class RequestResponseAsync : FabricTransportServiceRemotingClientTest
    {
        [Fact(Explicit = true)] // TODO: SUT testability limitation. Serializer-getter and transport-send members cannot be intercepted in tests.
        public Task SerializesRequestAndReturnsDeserializedResponse()
        {
            // Happy path: a non-null serialized body is wrapped in a FabricTransportRequestBody carrying the send
            // buffers, dispatched through FabricTransportClient.RequestResponseAsync, and the returned transport
            // response is deserialized into a ServiceRemotingResponseMessage. The SUT depends on the concrete
            // ServiceRemotingMessageSerializersManager (non-virtual GetHeaderSerializer / GetRequestBodySerializer /
            // GetResponseBodySerializer) and FabricTransportClient.RequestResponseAsync, a non-virtual instance
            // method that dereferences the private nativeClient field initialized only by the public constructor's
            // native COM call. Neither dependency can be replaced with a test double, so exercising the
            // serialize/send/deserialize path requires product testability changes that are out of scope for
            // putting this SUT under test.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Request body serializer cannot be intercepted in tests.
        public Task UsesEmptyTransportBodyWhenSerializedRequestBodyIsNull()
        {
            // When IServiceRemotingRequestMessageBodySerializer.Serialize returns null, the SUT constructs a
            // FabricTransportRequestBody with an empty ArraySegment list and no dispose callback instead of
            // dereferencing the null serialized body. Covering this branch requires intercepting the non-virtual
            // ServiceRemotingMessageSerializersManager.GetRequestBodySerializer to return a stub that yields null,
            // and intercepting FabricTransportClient.RequestResponseAsync to capture the resulting transport
            // message. Both members are non-virtual on concrete types that cannot be replaced with test doubles,
            // so this branch requires product testability changes out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Transport-send member cannot be intercepted in tests.
        public Task ReturnsResponseWithNullHeaderWhenTransportResponseIsNull()
        {
            // When FabricTransportClient.RequestResponseAsync returns null (or a message with a null header), the
            // SUT passes a null IncomingMessageHeader to the header deserializer, skips the remote-exception check,
            // and returns a ServiceRemotingResponseMessage whose header reflects whatever the deserializer
            // produced. Exercising this branch requires intercepting FabricTransportClient.RequestResponseAsync to
            // return null, but the method is non-virtual on a concrete type that dereferences a private
            // nativeClient field initialized only by the public constructor's native COM call. This requires
            // product testability changes out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Serializer-getter and transport-send members cannot be intercepted in tests.
        public Task ThrowsRemoteExceptionWhenResponseHeaderHasRemoteExceptionFlag()
        {
            // When the deserialized response header contains the "HasRemoteException" entry, the SUT delegates to
            // ExceptionDeserializer.DeserializeRemoteExceptionAndThrowAsync against the response body stream
            // instead of returning a ServiceRemotingResponseMessage. Covering this branch requires intercepting
            // both ServiceRemotingMessageSerializersManager.GetHeaderSerializer (to yield a header containing the
            // flag) and FabricTransportClient.RequestResponseAsync (to supply the body stream). Both are
            // non-virtual on concrete types that cannot be replaced with test doubles, so this branch requires
            // product testability changes out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT testability limitation. Transport-send member cannot be intercepted in tests.
        public Task ReturnsResponseWithNullBodyWhenTransportResponseBodyIsNull()
        {
            // When the transport response is non-null but its body is null, the SUT skips response body
            // deserialization and returns a ServiceRemotingResponseMessage with a null IServiceRemotingResponseMessageBody.
            // Exercising this branch requires intercepting FabricTransportClient.RequestResponseAsync to return a
            // message with a null body, but the method is non-virtual on a concrete type that dereferences a
            // private nativeClient field initialized only by the public constructor's native COM call. This
            // requires product testability changes out of scope for putting this SUT under test.
            throw new NotImplementedException();
        }

        [Fact(Explicit = true)] // TODO: SUT bug. RequestResponseAsync throws NullReferenceException for null request.
        public async Task ThrowsArgumentNullExceptionWhenRequestMessageIsNull()
        {
            // RequestResponseAsync dereferences remotingRequestRequestMessage to read its header before validating
            // the argument, so a null request currently throws NullReferenceException. This test pins down the
            // desired post-fix behavior: the SUT should throw ArgumentNullException naming the offending parameter.
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => sut.RequestResponseAsync(null));
            Assert.Equal(sut.Method(nameof(sut.RequestResponseAsync)).Parameter<IServiceRemotingRequestMessage>().Name, exception.ParamName);
        }
    }

    public sealed class ResolvedServicePartition : FabricTransportServiceRemotingClientTest
    {
        // System.Fabric.ResolvedServicePartition is sealed with no public constructor; bypass initialization to obtain a unique instance.
        readonly System.Fabric.ResolvedServicePartition value = Type<System.Fabric.ResolvedServicePartition>.Uninitialized();

        [Fact]
        public void GetterReturnsValueSetBySetter()
        {
            sut.ResolvedServicePartition = value;
            Assert.Same(value, sut.ResolvedServicePartition);
        }

        [Fact]
        public void ForwardsValueToRemotingHandler()
        {
            sut.ResolvedServicePartition = value;
            Assert.Same(value, remotingHandler.Field<FabricTransportServiceRemotingClient>().Value.ResolvedServicePartition);
        }

        [Fact]
        public void DoesNotThrowWhenRemotingHandlerIsNull() =>
            new FabricTransportServiceRemotingClient(serializersManager, fabricTransportClient, null, exceptionDeserializer).ResolvedServicePartition = value;
    }

    public sealed class SendOneWay : FabricTransportServiceRemotingClientTest
    {
        readonly IServiceRemotingRequestMessage requestMessage = Mock.Of<IServiceRemotingRequestMessage>();

        [Fact(Explicit = true)] // TODO: SUT bug. SendOneWay throws NotImplementedException instead of sending a one-way message as documented on IServiceRemotingClient.
        public void ThrowsNotImplementedException()
        {
            // IServiceRemotingClient.SendOneWay is documented as "Sends a one-way message to the service", but the
            // FabricTransport implementation unconditionally throws NotImplementedException instead of forwarding the
            // request to the transport client. This test pins down the current broken behavior so the bug stays visible
            // until SendOneWay is implemented to send the message over the transport.
            Assert.Throws<NotImplementedException>(() => sut.SendOneWay(requestMessage));
        }
    }

}
