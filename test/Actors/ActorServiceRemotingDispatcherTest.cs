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
using Microsoft.ServiceFabric.Actors.Remoting.V2;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Builder;
using Microsoft.ServiceFabric.Actors.Remoting.V2.Runtime;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Actors.Tests;
using Microsoft.ServiceFabric.Diagnostics;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors
{
    public abstract class ActorServiceRemotingDispatcherTest
    {
        static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

        readonly internal ActorServiceRemotingDispatcher sut;

        readonly internal IDiagnostics diagnosticEvents = Mock.Of<IDiagnostics>();
        readonly internal IClock clock = Mock.Of<IClock>();

        readonly DateTime startTime = fuzzy.DateTime();

        private ActorServiceRemotingDispatcherTest()
        {
            _ = ActorCodeBuilder.GetOrCreateMethodDispatcher(typeof(ITestActor));

            ActorService actorService = TestMocksRepository.GetActorService<TestActor>();
            actorService.InitializeInternal(new ActorMethodFriendlyNameBuilder(actorService.ActorTypeInformation));
            _ = Mock.Get(clock).Setup(_ => _.UtcNow).Returns(startTime);
            actorService.Field<IClock>().Set(clock);
            actorService.Field<IDiagnostics>().Set(diagnosticEvents);

            sut = new ActorServiceRemotingDispatcher(actorService, Mock.Of<IServiceRemotingMessageBodyFactory>());
        }

        public sealed class HandleRequestResponseAsync : ActorServiceRemotingDispatcherTest
        {
            [Fact]
            public async Task EmitsActorRequestProcessingStartAndFinishEvents()
            {
                var headers = new ActorRemotingDispatchHeaders
                {
                    ActorId = ActorId.CreateRandom(),
                    ActorInterfaceName = typeof(ITestActor).FullName,
                    MethodName = nameof(ITestActor.TestMethod),
                };
                IServiceRemotingRequestMessageBody body = Mock.Of<IServiceRemotingRequestMessageBody>();

                await sut.HandleRequestResponseAsync(headers, body, TestContext.Current.CancellationToken);

                Mock.Get(diagnosticEvents).Verify(d => d.ActorRequestProcessingStart(), Times.Once);
                Mock.Get(diagnosticEvents).Verify(d => d.ActorRequestProcessingFinish(startTime), Times.Once);
                Mock.Get(diagnosticEvents).Verify(d => d.ActorRequestProcessingFinish(It.IsAny<DateTime>()), Times.Once);
            }
        }
    }
}
