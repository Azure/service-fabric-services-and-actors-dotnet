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

    ActorServiceRemotingDispatcherTest()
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

        [Fact(Explicit = true)] // TODO: SUT bug. Constructor doesn't validate serviceRemotingRequestMessageBodyFactory.
        public void ThrowsArgumentNullExceptionWhenServiceRemotingRequestMessageBodyFactoryIsNull()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new ActorServiceRemotingDispatcher(actorService, null));
            Assert.Equal(sut.Constructor().Parameter<IServiceRemotingMessageBodyFactory>().Name, exception.ParamName);
        }
    }

    public abstract class HandleRequestResponseAsync_IServiceRemotingRequestContext_IServiceRemotingRequestMessage
        : ActorServiceRemotingDispatcherTest
    {
        // Method parameters
        readonly IServiceRemotingRequestContext requestContext = Mock.Of<IServiceRemotingRequestContext>();
        readonly Mock<IServiceRemotingRequestMessage> requestMessage = new();

        public sealed class Default : HandleRequestResponseAsync_IServiceRemotingRequestContext_IServiceRemotingRequestMessage
        {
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
            public async Task CancelsTrackedDispatchWhenCancellationRequested()
            {
                Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(ITestActor).FullName, out var details));
                int interfaceId = details.Id;
                int methodId = details.MethodNames[nameof(ITestActor.TestMethod)];
                string invocationId = fuzzy.String();
                ActorId actorId = fuzzy.ActorId();
                Mock<IActorManager> actorManager = new();
                ReplaceActorManager(actorManager.Object);

                var dispatchHeaders = new Mock<IActorRemotingMessageHeaders>();
                _ = dispatchHeaders.SetupProperty(_ => _.ActorId, actorId);
                _ = dispatchHeaders.SetupProperty(_ => _.InterfaceId, interfaceId);
                _ = dispatchHeaders.SetupProperty(_ => _.MethodId, methodId);
                _ = dispatchHeaders.SetupProperty(_ => _.InvocationId, invocationId);
                var dispatchMessage = new Mock<IServiceRemotingRequestMessage>();
                _ = dispatchMessage.Setup(_ => _.GetHeader()).Returns(dispatchHeaders.Object);
                _ = dispatchMessage.Setup(_ => _.GetBody()).Returns(Mock.Of<IServiceRemotingRequestMessageBody>());

                CancellationToken capturedToken = default;
                var dispatchStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                var dispatchRelease = new TaskCompletionSource<IServiceRemotingResponseMessageBody>(TaskCreationOptions.RunContinuationsAsynchronously);
                _ = actorManager
                    .Setup(_ => _.InvokeAsync(
                        It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                        It.IsAny<IServiceRemotingRequestMessageBody>(), It.IsAny<IServiceRemotingMessageBodyFactory>(),
                        It.IsAny<CancellationToken>()))
                    .Returns((ActorId _, int _, int _, string _, IServiceRemotingRequestMessageBody _, IServiceRemotingMessageBodyFactory _, CancellationToken ct) =>
                    {
                        capturedToken = ct;
                        _ = ct.Register(() => dispatchRelease.TrySetCanceled(ct));
                        dispatchStarted.SetResult(true);
                        return dispatchRelease.Task;
                    });

                try
                {
                    Task<IServiceRemotingResponseMessage> dispatchTask = sut.HandleRequestResponseAsync(requestContext, dispatchMessage.Object);
                    _ = await dispatchStarted.Task;

                    var cancelHeaders = new Mock<IActorRemotingMessageHeaders>();
                    _ = cancelHeaders.SetupProperty(_ => _.ActorId, actorId);
                    _ = cancelHeaders.SetupProperty(_ => _.InterfaceId, interfaceId);
                    _ = cancelHeaders.SetupProperty(_ => _.MethodId, methodId);
                    _ = cancelHeaders.SetupProperty(_ => _.InvocationId, invocationId);
                    byte[] cancellationHeader = null;
                    _ = cancelHeaders.Setup(_ => _.TryGetHeaderValue(ServiceRemotingRequestMessageHeader.CancellationHeaderName, out cancellationHeader)).Returns(true);
                    var cancelMessage = new Mock<IServiceRemotingRequestMessage>();
                    _ = cancelMessage.Setup(_ => _.GetHeader()).Returns(cancelHeaders.Object);
                    _ = cancelMessage.Setup(_ => _.GetBody()).Returns(Mock.Of<IServiceRemotingRequestMessageBody>());

                    Assert.Null(await sut.HandleRequestResponseAsync(requestContext, cancelMessage.Object));
                    Assert.True(capturedToken.IsCancellationRequested);

                    _ = await Assert.ThrowsAsync<TaskCanceledException>(() => dispatchTask);
                }
                finally
                {
                    _ = dispatchRelease.TrySetResult(null);
                }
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

            [Fact(Explicit = true)] // TODO: SUT bug. Subscribe path dereferences requestMessage.GetBody() without null-checking it.
            public async Task ThrowsArgumentNullExceptionWhenRequestMessageBodyIsNullOnSubscribe()
            {
                var headers = new Mock<IActorRemotingMessageHeaders>();
                _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
                _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
                _ = headers.SetupProperty(_ => _.MethodId, ActorEventSubscription.SubscribeMethodId);
                _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
                _ = requestMessage.Setup(_ => _.GetBody()).Returns((IServiceRemotingRequestMessageBody)null);

                var exception = await Assert.ThrowsAsync<ArgumentNullException>(
                    () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));
                Assert.Equal("RequestMessageBody", exception.ParamName);
            }

            [Fact(Explicit = true)] // TODO: SUT bug. Unsubscribe path dereferences requestMessage.GetBody() without null-checking it.
            public async Task ThrowsArgumentNullExceptionWhenRequestMessageBodyIsNullOnUnsubscribe()
            {
                var headers = new Mock<IActorRemotingMessageHeaders>();
                _ = headers.SetupProperty(_ => _.ActorId, fuzzy.ActorId());
                _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
                _ = headers.SetupProperty(_ => _.MethodId, ActorEventSubscription.UnSubscribeMethodId);
                _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
                _ = requestMessage.Setup(_ => _.GetBody()).Returns((IServiceRemotingRequestMessageBody)null);

                var exception = await Assert.ThrowsAsync<ArgumentNullException>(
                    () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));
                Assert.Equal("RequestMessageBody", exception.ParamName);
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

        public abstract class SubscriptionRequest : HandleRequestResponseAsync_IServiceRemotingRequestContext_IServiceRemotingRequestMessage
        {
            readonly ActorId actorId = fuzzy.ActorId();
            readonly EventSubscriptionRequestBody body = new() { EventInterfaceId = fuzzy.Int32(), SubscriptionId = Guid.NewGuid() };
            readonly Mock<IActorManager> actorManager = new();

            SubscriptionRequest(int methodId)
            {
                var headers = new Mock<IActorRemotingMessageHeaders>();
                _ = headers.SetupProperty(_ => _.ActorId, actorId);
                _ = headers.SetupProperty(_ => _.InterfaceId, ActorEventSubscription.InterfaceId);
                _ = headers.SetupProperty(_ => _.MethodId, methodId);
                var requestBody = new Mock<IServiceRemotingRequestMessageBody>();
                _ = requestBody.Setup(_ => _.GetParameter(0, "Value", typeof(EventSubscriptionRequestBody))).Returns(body);
                _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
                _ = requestMessage.Setup(_ => _.GetBody()).Returns(requestBody.Object);
                ReplaceActorManager(actorManager.Object);
            }

            public sealed class Subscribe : SubscriptionRequest
            {
                readonly IServiceRemotingMessageBodyFactory callbackBodyFactory = Mock.Of<IServiceRemotingMessageBodyFactory>();

                public Subscribe() : base(ActorEventSubscription.SubscribeMethodId)
                {
                    var callback = Mock.Of<IServiceRemotingCallbackClient>(c => c.GetRemotingMessageBodyFactory() == callbackBodyFactory);
                    _ = Mock.Get(requestContext).Setup(_ => _.GetCallBackClient()).Returns(callback);
                }

                [Fact]
                public async Task DispatchesToActorManager()
                {
                    IActorEventSubscriberProxy capturedProxy = null;
                    _ = actorManager
                        .Setup(_ => _.SubscribeAsync(actorId, body.EventInterfaceId, It.IsAny<IActorEventSubscriberProxy>()))
                        .Callback<ActorId, int, IActorEventSubscriberProxy>((_, _, p) => capturedProxy = p);

                    IServiceRemotingResponseMessage result = await sut.HandleRequestResponseAsync(requestContext, requestMessage.Object);

                    Assert.Null(result);
                    Assert.Equal(body.SubscriptionId, capturedProxy.Id);
                    Assert.Same(callbackBodyFactory, capturedProxy.GetRemotingMessageBodyFactory());
                    actorManager.Verify(_ => _.SubscribeAsync(It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<IActorEventSubscriberProxy>()), Times.Once);
                }

                [Fact]
                public async Task PropagatesExceptionFromActorManager()
                {
                    var expected = new InvalidOperationException(fuzzy.String());
                    _ = actorManager
                        .Setup(_ => _.SubscribeAsync(actorId, body.EventInterfaceId, It.IsAny<IActorEventSubscriberProxy>()))
                        .Returns(Task.FromException(expected));

                    var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                        () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));

                    Assert.Same(expected, actual);
                }
            }

            public sealed class Unsubscribe : SubscriptionRequest
            {
                public Unsubscribe() : base(ActorEventSubscription.UnSubscribeMethodId) { }

                [Fact]
                public async Task DispatchesToActorManager()
                {
                    IServiceRemotingResponseMessage result = await sut.HandleRequestResponseAsync(requestContext, requestMessage.Object);

                    Assert.Null(result);
                    actorManager.Verify(_ => _.UnsubscribeAsync(actorId, body.EventInterfaceId, body.SubscriptionId), Times.Once);
                    actorManager.Verify(_ => _.UnsubscribeAsync(It.IsAny<ActorId>(), It.IsAny<int>(), It.IsAny<Guid>()), Times.Once);
                }

                [Fact]
                public async Task PropagatesExceptionFromActorManager()
                {
                    var expected = new InvalidOperationException(fuzzy.String());
                    _ = actorManager
                        .Setup(_ => _.UnsubscribeAsync(actorId, body.EventInterfaceId, body.SubscriptionId))
                        .Returns(Task.FromException(expected));

                    var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                        () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));

                    Assert.Same(expected, actual);
                }
            }
        }

        public sealed class TestMethodCall : HandleRequestResponseAsync_IServiceRemotingRequestContext_IServiceRemotingRequestMessage
        {
            readonly int interfaceId;
            readonly int methodId;
            readonly ActorId actorId = fuzzy.ActorId();
            readonly string callContext = fuzzy.String();
            readonly IServiceRemotingRequestMessageBody body = Mock.Of<IServiceRemotingRequestMessageBody>();
            readonly Mock<IActorManager> actorManager = new();

            public TestMethodCall()
            {
                Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(ITestActor).FullName, out var details));
                interfaceId = details.Id;
                methodId = details.MethodNames[nameof(ITestActor.TestMethod)];
                var headers = new Mock<IActorRemotingMessageHeaders>();
                _ = headers.SetupProperty(_ => _.ActorId, actorId);
                _ = headers.SetupProperty(_ => _.InterfaceId, interfaceId);
                _ = headers.SetupProperty(_ => _.MethodId, methodId);
                _ = headers.SetupProperty(_ => _.CallContext, callContext);
                _ = requestMessage.Setup(_ => _.GetHeader()).Returns(headers.Object);
                _ = requestMessage.Setup(_ => _.GetBody()).Returns(body);
                ReplaceActorManager(actorManager.Object);
            }

            [Fact]
            public async Task ForwardsRequestToActorManagerAndReturnsWrappedResponseBody()
            {
                var expected = Mock.Of<IServiceRemotingResponseMessageBody>();
                _ = actorManager
                    .Setup(_ => _.InvokeAsync(actorId, interfaceId, methodId, callContext, body, serviceRemotingRequestMessageBodyFactory, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(expected);

                IServiceRemotingResponseMessage result = await sut.HandleRequestResponseAsync(requestContext, requestMessage.Object);

                _ = (ServiceRemotingResponseMessageHeader)result.GetHeader();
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
                var expected = new InvalidOperationException(fuzzy.String());
                _ = actorManager
                    .Setup(_ => _.InvokeAsync(actorId, interfaceId, methodId, callContext, body, serviceRemotingRequestMessageBodyFactory, It.IsAny<CancellationToken>()))
                    .Returns(Task.FromException<IServiceRemotingResponseMessageBody>(expected));

                var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => sut.HandleRequestResponseAsync(requestContext, requestMessage.Object));

                Assert.Same(expected, actual);
                diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Once);
                diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(startTime), Times.Once);
                diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(It.IsAny<DateTime>()), Times.Once);
            }
        }
    }

    public abstract class HandleRequestResponseAsync_ActorRemotingDispatchHeaders_IServiceRemotingRequestMessageBody_CancellationToken
        : ActorServiceRemotingDispatcherTest
    {
        // Method parameters
        readonly ActorRemotingDispatchHeaders actorDispatchHeaders = new() { ActorId = fuzzy.ActorId() };
        readonly IServiceRemotingRequestMessageBody requestBody = Mock.Of<IServiceRemotingRequestMessageBody>();
        readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        public sealed class Default : HandleRequestResponseAsync_ActorRemotingDispatchHeaders_IServiceRemotingRequestMessageBody_CancellationToken
        {
            [Fact]
            public async Task ThrowsNotSupportedExceptionWhenActorInterfaceNameIsUnknown()
            {
                actorDispatchHeaders.ActorInterfaceName = typeof(ITestActor).FullName + fuzzy.String();
                actorDispatchHeaders.MethodName = nameof(ITestActor.TestMethod);

                _ = await Assert.ThrowsAsync<NotSupportedException>(
                    () => sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken));
                diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Never);
            }

            [Fact]
            public async Task ThrowsNotSupportedExceptionWhenMethodNameIsUnknown()
            {
                actorDispatchHeaders.ActorInterfaceName = typeof(ITestActor).FullName;
                actorDispatchHeaders.MethodName = nameof(ITestActor.TestMethod) + fuzzy.String();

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

        public sealed class TestMethodCall : HandleRequestResponseAsync_ActorRemotingDispatchHeaders_IServiceRemotingRequestMessageBody_CancellationToken
        {
            readonly int interfaceId;
            readonly int methodId;
            readonly Mock<IActorManager> actorManager = new();

            public TestMethodCall()
            {
                Assert.True(ActorCodeBuilder.TryGetKnownTypes(typeof(ITestActor).FullName, out var details));
                interfaceId = details.Id;
                methodId = details.MethodNames[nameof(ITestActor.TestMethod)];
                actorDispatchHeaders.ActorInterfaceName = typeof(ITestActor).FullName;
                actorDispatchHeaders.MethodName = nameof(ITestActor.TestMethod);
                ReplaceActorManager(actorManager.Object);
            }

            [Fact]
            public async Task ForwardsRequestToActorManagerAndReturnsResponseBody()
            {
                actorDispatchHeaders.CallContext = fuzzy.String();
                var expected = Mock.Of<IServiceRemotingResponseMessageBody>();
                _ = actorManager
                    .Setup(_ => _.InvokeAsync(
                        actorDispatchHeaders.ActorId, interfaceId, methodId, actorDispatchHeaders.CallContext,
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
                // Leave actorDispatchHeaders.CallContext unset to exercise the Helper.GetCallContext() branch.
                string capturedCallContext = null;
                _ = actorManager
                    .Setup(_ => _.InvokeAsync(
                        actorDispatchHeaders.ActorId, interfaceId, methodId, It.IsAny<string>(),
                        requestBody, serviceRemotingRequestMessageBodyFactory, cancellationToken))
                    .Callback<ActorId, int, int, string, IServiceRemotingRequestMessageBody, IServiceRemotingMessageBodyFactory, CancellationToken>(
                        (_, _, _, callContext, _, _, _) => capturedCallContext = callContext)
                    .ReturnsAsync(Mock.Of<IServiceRemotingResponseMessageBody>());

                _ = await sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken);

                Assert.True(Guid.TryParse(capturedCallContext, out _), $"Expected a Guid, got '{capturedCallContext}'.");
            }

            [Fact]
            public async Task PropagatesExceptionFromActorManagerInvokeAsync()
            {
                actorDispatchHeaders.CallContext = fuzzy.String();
                var expected = new InvalidOperationException(fuzzy.String());
                _ = actorManager
                    .Setup(_ => _.InvokeAsync(
                        actorDispatchHeaders.ActorId, interfaceId, methodId, actorDispatchHeaders.CallContext,
                        requestBody, serviceRemotingRequestMessageBodyFactory, cancellationToken))
                    .Returns(Task.FromException<IServiceRemotingResponseMessageBody>(expected));

                var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => sut.HandleRequestResponseAsync(actorDispatchHeaders, requestBody, cancellationToken));

                Assert.Same(expected, actual);
                diagnosticEvents.Verify(_ => _.ActorRequestProcessingStart(), Times.Once);
                diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(startTime), Times.Once);
                diagnosticEvents.Verify(_ => _.ActorRequestProcessingFinish(It.IsAny<DateTime>()), Times.Once);
            }
        }
    }

    void ReplaceActorManager(IActorManager manager) =>
        actorService.Field<ActorManagerAdapter>().Value.ActorManager = manager;
}
