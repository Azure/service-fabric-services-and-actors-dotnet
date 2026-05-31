// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------
using System;
using System.Threading;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Actors.Diagnostics;
using Microsoft.ServiceFabric.Actors.Remoting;
using Microsoft.ServiceFabric.Actors.Remoting.V2;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Diagnostics;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;

public abstract class ActorServiceRemotingDispatcherTest
{
    readonly ActorServiceRemotingDispatcher sut;

    // Constructor parameters
    readonly ActorService actorService;
    readonly IServiceRemotingMessageBodyFactory serviceRemotingRequestMessageBodyFactory = Mock.Of<IServiceRemotingMessageBodyFactory>();

    readonly Mock<IDiagnostics> diagnosticEvents = new();
    readonly IClock clock = Mock.Of<IClock>();

    readonly DateTime startTime = fuzzy.DateTime();

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    private ActorServiceRemotingDispatcherTest()
    {
        _ = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(ITestActor));

        actorService = TestMocksRepository.GetActorService<TestActor>();
        actorService.InitializeInternal(new ActorMethodFriendlyNameBuilder(actorService.ActorTypeInformation));
        _ = Mock.Get(clock).Setup(_ => _.UtcNow).Returns(startTime);
        actorService.Field<IClock>().Set(clock);
        actorService.Field<IDiagnostics>().Set(diagnosticEvents.Object);

        sut = new ActorServiceRemotingDispatcher(actorService, serviceRemotingRequestMessageBodyFactory);
    }

    public sealed class Constructor : ActorServiceRemotingDispatcherTest
    {
        [Fact]
        public void ThrowsArgumentNullExceptionWhenActorServiceIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new ActorServiceRemotingDispatcher(null, serviceRemotingRequestMessageBodyFactory));
            Assert.Equal(sut.Constructor().Parameter<ActorService>().Name, exception.ParamName);
        }
    }

    public sealed class HandleRequestResponseAsync_IServiceRemotingRequestContext_IServiceRemotingRequestMessage
        : ActorServiceRemotingDispatcherTest
    {
        // Method parameters
        readonly IServiceRemotingRequestContext requestContext = Mock.Of<IServiceRemotingRequestContext>();
        readonly Mock<IServiceRemotingRequestMessage> requestMessage = new();

        [Fact]
        public async Task ForwardsRequestToActorManagerAndReturnsWrappedResponseBody()
        {
            Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(ITestActor).FullName, out var details));
            int methodId = details.MethodNames[nameof(ITestActor.TestMethod)];
            ActorId actorId = fuzzy.ActorId();
            string callContext = fuzzy.String();
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, actorId);
            _ = headers.SetupProperty(_ => _.InterfaceId, details.Id);
            _ = headers.SetupProperty(_ => _.MethodId, methodId);
            _ = headers.SetupProperty(_ => _.CallContext, callContext);
            var body = Mock.Of<IServiceRemotingRequestMessageBody>();
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(body);
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            var expected = Mock.Of<IServiceRemotingResponseMessageBody>();
            _ = actorManager
                .Setup(_ => _.InvokeAsync(actorId, details.Id, methodId, callContext, body, serviceRemotingRequestMessageBodyFactory, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);

            IServiceRemotingResponseMessage result = await sut.HandleRequestResponseAsync(requestContext, requestMessage.Object);

            Assert.IsType<ServiceRemotingResponseMessageHeader>(result.GetHeader());
            Assert.Same(expected, result.GetBody());
            actorManager.Verify(
                _ => _.InvokeAsync(
                    It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                    It.IsAny<IServiceRemotingRequestMessageBody>(), It.IsAny<IServiceRemotingMessageBodyFactory>(), It.IsAny<CancellationToken>()),
                Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(startTime), Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(It.IsAny<DateTime>()), Times.Once);
        }

        [Fact]
        public async Task PropagatesExceptionFromActorManagerInvokeAsync()
        {
            Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(ITestActor).FullName, out var details));
            int methodId = details.MethodNames[nameof(ITestActor.TestMethod)];
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
            _ = headers.SetupProperty(_ => _.InterfaceId, details.Id);
            _ = headers.SetupProperty(_ => _.MethodId, methodId);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(Mock.Of<IServiceRemotingRequestMessageBody>());
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            var expected = new InvalidOperationException(fuzzy.String());
            _ = actorManager
                .Setup(_ => _.InvokeAsync(
                    It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                    It.IsAny<IServiceRemotingRequestMessageBody>(), It.IsAny<IServiceRemotingMessageBodyFactory>(), It.IsAny<CancellationToken>()))
                .Returns(Task.FromException<IServiceRemotingResponseMessageBody>(expected));

            var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));

            Assert.Same(expected, actual);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(startTime), Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(It.IsAny<DateTime>()), Times.Once);
        }

        [Fact]
        public async Task ReturnsNullWithoutDispatchingWhenCancellationRequested()
        {
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
            _ = headers.SetupProperty(_ => _.InterfaceId, fuzzy.Int32());
            _ = headers.SetupProperty(_ => _.MethodId, fuzzy.Int32());
            _ = headers.SetupProperty(_ => _.InvocationId, fuzzy.String());
            byte[] cancellationHeader = null;
            _ = headers.Setup(_ => _.TryGetHeaderValue(ServiceRemotingRequestMessageHeader.CancellationHeaderName, out cancellationHeader)).Returns(true);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(Mock.Of<IServiceRemotingRequestMessageBody>());

            IServiceRemotingResponseMessage result = await sut.HandleRequestResponseAsync(requestContext, requestMessage.Object);

            Assert.Null(result);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Never);
            actorManager.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ThrowsArgumentNullExceptionWhenRequestMessageIsNull()
        {
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(
                () => sut.HandleRequestResponseAsync(requestContext, null));
            Assert.Equal(
                sut.Declared().Method<Func<IServiceRemotingRequestContext, IServiceRemotingRequestMessage, Task<IServiceRemotingResponseMessage>>>()
                    .Parameter<IServiceRemotingRequestMessage>().Name,
                exception.ParamName);
        }

        [Fact]
        public async Task ThrowsArgumentNullExceptionWhenRequestMessageHeaderIsNull()
        {
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns((IServiceRemotingRequestMessageHeader)null);

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(
                () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));
            Assert.Equal("RequestMessageHeader", exception.ParamName);
        }

        [Fact]
        public async Task DispatchesSubscribeRequestToActorManager()
        {
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            ActorId actorId = fuzzy.ActorId();
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, actorId);
            _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
            _ = headers.SetupProperty(_ => _.MethodId, ActorEventSubscription.SubscribeMethodId);
            var body = new EventSubscriptionRequestBody
            {
                EventInterfaceId = fuzzy.Int32(),
                SubscriptionId = Guid.NewGuid(),
            };
            var requestBody = new Mock<IServiceRemotingRequestMessageBody>();
            _ = requestBody.Setup(_ => _.GetParameter(0, "Value", typeof(EventSubscriptionRequestBody))).Returns(body);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(requestBody.Object);
            var callbackBodyFactory = Mock.Of<IServiceRemotingMessageBodyFactory>();
            var callback = Mock.Of<IServiceRemotingCallbackClient>(c => c.GetRemotingMessageBodyFactory() == callbackBodyFactory);
            _ = Mock.Get(requestContext).Setup(_ => _.GetCallBackClient()).Returns(callback);

            IServiceRemotingResponseMessage result = await sut.HandleRequestResponseAsync(requestContext, requestMessage.Object);

            Assert.Null(result);
            actorManager.Verify(
                _ => _.SubscribeAsync(
                    actorId,
                    body.EventInterfaceId,
                    It.Is<IActorEventSubscriberProxy>(p => p.Id == body.SubscriptionId && p.GetRemotingMessageBodyFactory() == callbackBodyFactory)),
                Times.Once);
            actorManager.Verify(_ => _.SubscribeAsync(It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<IActorEventSubscriberProxy>()), Times.Once);
        }

        [Fact]
        public async Task PropagatesExceptionFromActorManagerSubscribeAsync()
        {
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
            _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
            _ = headers.SetupProperty(_ => _.MethodId, ActorEventSubscription.SubscribeMethodId);
            var body = new EventSubscriptionRequestBody { EventInterfaceId = fuzzy.Int32(), SubscriptionId = Guid.NewGuid() };
            var requestBody = new Mock<IServiceRemotingRequestMessageBody>();
            _ = requestBody.Setup(_ => _.GetParameter(0, "Value", typeof(EventSubscriptionRequestBody))).Returns(body);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(requestBody.Object);
            var callback = Mock.Of<IServiceRemotingCallbackClient>(c => c.GetRemotingMessageBodyFactory() == Mock.Of<IServiceRemotingMessageBodyFactory>());
            _ = Mock.Get(requestContext).Setup(_ => _.GetCallBackClient()).Returns(callback);
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            var expected = new InvalidOperationException(fuzzy.String());
            _ = actorManager
                .Setup(_ => _.SubscribeAsync(It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<IActorEventSubscriberProxy>()))
                .Returns(Task.FromException(expected));

            var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));

            Assert.Same(expected, actual);
        }

        [Fact]
        public async Task DispatchesUnsubscribeRequestToActorManager()
        {
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            ActorId actorId = fuzzy.ActorId();
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, actorId);
            _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
            _ = headers.SetupProperty(_ => _.MethodId, ActorEventSubscription.UnSubscribeMethodId);
            var body = new EventSubscriptionRequestBody
            {
                EventInterfaceId = fuzzy.Int32(),
                SubscriptionId = Guid.NewGuid(),
            };
            var requestBody = new Mock<IServiceRemotingRequestMessageBody>();
            _ = requestBody.Setup(_ => _.GetParameter(0, "Value", typeof(EventSubscriptionRequestBody))).Returns(body);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(requestBody.Object);

            IServiceRemotingResponseMessage result = await sut.HandleRequestResponseAsync(requestContext, requestMessage.Object);

            Assert.Null(result);
            actorManager.Verify(_ => _.UnsubscribeAsync(actorId, body.EventInterfaceId, body.SubscriptionId), Times.Once);
            actorManager.Verify(_ => _.UnsubscribeAsync(It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<Guid>()), Times.Once);
        }

        [Fact]
        public async Task PropagatesExceptionFromActorManagerUnsubscribeAsync()
        {
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
            _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
            _ = headers.SetupProperty(_ => _.MethodId, ActorEventSubscription.UnSubscribeMethodId);
            var body = new EventSubscriptionRequestBody { EventInterfaceId = fuzzy.Int32(), SubscriptionId = Guid.NewGuid() };
            var requestBody = new Mock<IServiceRemotingRequestMessageBody>();
            _ = requestBody.Setup(_ => _.GetParameter(0, "Value", typeof(EventSubscriptionRequestBody))).Returns(body);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(requestBody.Object);
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            var expected = new InvalidOperationException(fuzzy.String());
            _ = actorManager
                .Setup(_ => _.UnsubscribeAsync(It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<Guid>()))
                .Returns(Task.FromException(expected));

            var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));

            Assert.Same(expected, actual);
        }

        [Fact]
        public async Task ThrowsMissingMethodExceptionWhenSubscriptionMethodIdIsUnknown()
        {
            int methodId = ActorEventSubscription.SubscribeMethodId + fuzzy.SByte().Between(1, 5);
            if (methodId == ActorEventSubscription.UnSubscribeMethodId) methodId++;
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
            _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
            _ = headers.SetupProperty(_ => _.MethodId, methodId);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(Mock.Of<IServiceRemotingRequestMessageBody>());

            _ = await Assert.ThrowsAsync<MissingMethodException>(
                () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Subscribe path dereferences requestContext without null-checking it.
        public async Task ThrowsArgumentNullExceptionWhenRequestContextIsNullOnSubscribe()
        {
            var headers = new Mock<IActorRemotingMessageHeaders>();
            _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
            _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
            _ = headers.SetupProperty(_ => _.MethodId, ActorEventSubscription.SubscribeMethodId);
            var body = new EventSubscriptionRequestBody
            {
                EventInterfaceId = fuzzy.Int32(),
                SubscriptionId = Guid.NewGuid(),
            };
            var requestBody = new Mock<IServiceRemotingRequestMessageBody>();
            _ = requestBody.Setup(_ => _.GetParameter(0, "Value", typeof(EventSubscriptionRequestBody))).Returns(body);
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(requestBody.Object);

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(
                () => sut.HandleRequestResponseAsync(null, requestMessage.Object));
            Assert.Equal(
                sut.Declared().Method<Func<IServiceRemotingRequestContext, IServiceRemotingRequestMessage, Task<IServiceRemotingResponseMessage>>>()
                    .Parameter<IServiceRemotingRequestContext>().Name,
                exception.ParamName);
        }

        [Fact]
        public async Task DelegatesToBaseWhenHeaderIsNotActorRemotingMessageHeaders()
        {
            // Base ServiceRemotingMessageDispatcher.OnDispatch throws NotImplementedException for an
            // unknown InterfaceId, confirming the request reached the base path instead of the actor pipeline.
            _ = requestMessage.Setup(_ => _.GetHeader()).Returns(Mock.Of<IServiceRemotingRequestMessageHeader>());
            _ = requestMessage.Setup(_ => _.GetBody()).Returns(Mock.Of<IServiceRemotingRequestMessageBody>());

            _ = await Assert.ThrowsAsync<NotImplementedException>(
                () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Never);
        }
    }

    public sealed class HandleRequestResponseAsync_ActorRemotingDispatchHeaders_IServiceRemotingRequestMessageBody_CancellationToken
        : ActorServiceRemotingDispatcherTest
    {
        // Method parameters
        readonly ActorRemotingDispatchHeaders actorDispatchHeaders = new() { ActorId = fuzzy.ActorId() };
        readonly IServiceRemotingRequestMessageBody requestBody = Mock.Of<IServiceRemotingRequestMessageBody>();
        readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        [Fact]
        public async Task ForwardsRequestToActorManagerAndReturnsResponseBody()
        {
            Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(ITestActor).FullName, out var details));
            int methodId = details.MethodNames[nameof(ITestActor.TestMethod)];
            actorDispatchHeaders.ActorInterfaceName = typeof(ITestActor).FullName;
            actorDispatchHeaders.MethodName = nameof(ITestActor.TestMethod);
            actorDispatchHeaders.CallContext = fuzzy.String();
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            var expected = Mock.Of<IServiceRemotingResponseMessageBody>();
            _ = actorManager
                .Setup(_ => _.InvokeAsync(
                    actorDispatchHeaders.ActorId, details.Id, methodId, actorDispatchHeaders.CallContext,
                    requestBody, serviceRemotingRequestMessageBodyFactory, cancellationToken))
                .ReturnsAsync(expected);

            IServiceRemotingResponseMessageBody actual = await sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken);

            Assert.Same(expected, actual);
            actorManager.Verify(
                _ => _.InvokeAsync(
                    It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                    It.IsAny<IServiceRemotingRequestMessageBody>(), It.IsAny<IServiceRemotingMessageBodyFactory>(), It.IsAny<CancellationToken>()),
                Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(startTime), Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(It.IsAny<DateTime>()), Times.Once);
        }

        [Fact]
        public async Task GeneratesCallContextWhenHeaderCallContextIsEmpty()
        {
            Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(ITestActor).FullName, out var details));
            int methodId = details.MethodNames[nameof(ITestActor.TestMethod)];
            actorDispatchHeaders.ActorInterfaceName = typeof(ITestActor).FullName;
            actorDispatchHeaders.MethodName = nameof(ITestActor.TestMethod);
            // Leave actorDispatchHeaders.CallContext unset to exercise the Helper.GetCallContext() branch.
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            string capturedCallContext = null;
            _ = actorManager
                .Setup(_ => _.InvokeAsync(
                    actorDispatchHeaders.ActorId, details.Id, methodId, It.IsAny<string>(),
                    requestBody, serviceRemotingRequestMessageBodyFactory, cancellationToken))
                .Callback<ActorId, int, int, string, IServiceRemotingRequestMessageBody, IServiceRemotingMessageBodyFactory, CancellationToken>(
                    (_, _, _, callContext, _, _, _) => capturedCallContext = callContext)
                .ReturnsAsync(Mock.Of<IServiceRemotingResponseMessageBody>());

            _ = await sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken);

            Assert.NotEmpty(capturedCallContext);
        }

        [Fact]
        public async Task PropagatesExceptionFromActorManagerInvokeAsync()
        {
            actorDispatchHeaders.ActorInterfaceName = typeof(ITestActor).FullName;
            actorDispatchHeaders.MethodName = nameof(ITestActor.TestMethod);
            Mock<IActorManager> actorManager = new();
            ReplaceActorManager(actorManager.Object);
            var expected = new InvalidOperationException(fuzzy.String());
            _ = actorManager
                .Setup(_ => _.InvokeAsync(
                    It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                    It.IsAny<IServiceRemotingRequestMessageBody>(), It.IsAny<IServiceRemotingMessageBodyFactory>(), It.IsAny<CancellationToken>()))
                .Returns(Task.FromException<IServiceRemotingResponseMessageBody>(expected));

            var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken));

            Assert.Same(expected, actual);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(startTime), Times.Once);
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(It.IsAny<DateTime>()), Times.Once);
        }

        [Fact]
        public async Task ThrowsNotSupportedExceptionWhenActorInterfaceNameIsUnknown()
        {
            actorDispatchHeaders.ActorInterfaceName = fuzzy.String();
            actorDispatchHeaders.MethodName = nameof(ITestActor.TestMethod);

            _ = await Assert.ThrowsAsync<NotSupportedException>(
                () => sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken));
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Never);
        }

        [Fact]
        public async Task ThrowsNotSupportedExceptionWhenMethodNameIsUnknown()
        {
            actorDispatchHeaders.ActorInterfaceName = typeof(ITestActor).FullName;
            actorDispatchHeaders.MethodName = fuzzy.String();

            _ = await Assert.ThrowsAsync<NotSupportedException>(
                () => sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken));
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Never);
        }

        [Fact]
        public async Task DelegatesToBaseWhenServiceInterfaceNameIsSpecified()
        {
            // Base CreateServiceRemotingRequestMessageHeader throws NotSupportedException for an unknown
            // ServiceInterfaceName, confirming the request reached the base path instead of CreateActorHeader.
            actorDispatchHeaders.ServiceInterfaceName = fuzzy.String();
            actorDispatchHeaders.MethodName = fuzzy.String();

            _ = await Assert.ThrowsAsync<NotSupportedException>(
                () => sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken));
            diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Never);
        }

        [Fact(Explicit = true)] // TODO: SUT bug. HandleRequestResponseAsync doesn't validate actorDispatchHeaders.
        public async Task ThrowsArgumentNullExceptionWhenActorDispatchHeadersIsNull()
        {
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(
                () => sut.HandleRequestResponseAsync(null, requestBody, cancellationToken));
            Assert.Equal(
                sut.Method<Func<ActorRemotingDispatchHeaders, IServiceRemotingRequestMessageBody, CancellationToken, Task<IServiceRemotingResponseMessageBody>>>()
                    .Parameter<ActorRemotingDispatchHeaders>().Name,
                exception.ParamName);
        }
    }

    void ReplaceActorManager(IActorManager manager) =>
        actorService.Field<ActorManagerAdapter>().Value.ActorManager = manager;
}
