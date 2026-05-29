// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

#if !NET
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Actors.Runtime;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.Runtime;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Runtime;

public abstract class ActorServiceRemotingListenerTest : IDisposable
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    readonly Mock<ActorRemotingProviderAttribute> provider = new() { CallBase = true };
    readonly Assembly originalEntryAssembly;

    ActorServiceRemotingListenerTest()
    {
        originalEntryAssembly = typeof(ActorRemotingProviderAttribute).Field<Assembly>().Value;

        var entryAssembly = new Mock<TestAssembly>();
        _ = entryAssembly.Setup(_ => _.GetCustomAttributes(typeof(ActorRemotingProviderAttribute), true))
            .Returns(new Attribute[] { provider.Object });
        typeof(ActorRemotingProviderAttribute).Field<Assembly>().Set(entryAssembly.Object);
    }

    void IDisposable.Dispose() =>
        typeof(ActorRemotingProviderAttribute).Field<Assembly>().Set(originalEntryAssembly);

    public sealed class CreateActorServiceRemotingListener : ActorServiceRemotingListenerTest
    {
        // Method parameters
        readonly ActorService actorService = new(fuzzy.StatefulServiceContext(), ActorTypeInformation.Get(typeof(LocalActor)));

        readonly IServiceRemotingListener expected = Mock.Of<IServiceRemotingListener>();
        readonly Dictionary<string, Func<ActorService, IServiceRemotingListener>> listeners = new();

        public CreateActorServiceRemotingListener() =>
            _ = provider.Setup(_ => _.CreateServiceRemotingListeners()).Returns(listeners);

        [Fact]
        public void ReturnsListenerFromFirstFactoryReturnedByProvider()
        {
            ActorService forwarded = null;
            listeners["first"] = service => { forwarded = service; return expected; };
            listeners["second"] = _ => Mock.Of<IServiceRemotingListener>();

            ICommunicationListener result = ActorServiceRemotingListener.CreateActorServiceRemotingListener(actorService);

            Assert.Same(actorService, forwarded);
            Assert.Same(expected, result);
        }
    }

    interface ILocalActor : IActor
    {
        Task LocalMethodAsync();
    }

    sealed class LocalActor : Actor, ILocalActor
    {
        public LocalActor(ActorService actorService, ActorId actorId) : base(actorService, actorId) { }

        Task ILocalActor.LocalMethodAsync() => Task.CompletedTask;
    }

    // Subclass of Assembly to enable mocking on .NET Framework.
    internal abstract class TestAssembly : Assembly { }
}
#endif
