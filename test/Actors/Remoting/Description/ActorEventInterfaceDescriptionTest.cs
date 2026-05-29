// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.ServiceFabric.Services.Common;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Description;

public abstract class ActorEventInterfaceDescriptionTest
{
    interface IValidEvent : IActorEvents
    {
        void Notify();
    }

    interface INoBaseInterface
    {
    }

    interface IMultipleBaseInterfaces : IActorEvents, IDisposable
    {
    }

    interface INonActorEventsBaseInterface : IDisposable
    {
    }

    interface INonVoidEvent : IActorEvents
    {
        Task NotifyAsync();
    }

    public sealed class Create : ActorEventInterfaceDescriptionTest
    {
        readonly Type type = typeof(IValidEvent);
        readonly MethodInfo method = typeof(IValidEvent).GetMethod(nameof(IValidEvent.Notify));

        [Fact]
        public void ReturnsDescriptionWithInterfaceType() =>
            Assert.Same(type, ActorEventInterfaceDescription.Create(type).InterfaceType);

        [Fact]
        public void ReturnsDescriptionWithIdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(type), ActorEventInterfaceDescription.Create(type).Id);

        [Fact]
        public void ReturnsDescriptionWithoutV1Id() =>
            Assert.Equal(0, ActorEventInterfaceDescription.Create(type).V1Id);

        [Fact]
        public void ReturnsDescriptionWithMethodDescriptionForEachInterfaceMethod() =>
            Assert.Same(method, Assert.Single(ActorEventInterfaceDescription.Create(type).Methods).MethodInfo);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(method), Assert.Single(ActorEventInterfaceDescription.Create(type).Methods).Id);

        [Fact]
        public void ReturnsDescriptionWithoutMethodV1Id() =>
            Assert.Equal(0, Assert.Single(ActorEventInterfaceDescription.Create(type).Methods).V1Id);

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface), () => ActorEventInterfaceDescription.Create(typeof(INoBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces), () => ActorEventInterfaceDescription.Create(typeof(IMultipleBaseInterfaces)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface), () => ActorEventInterfaceDescription.Create(typeof(INonActorEventsBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodDoesNotReturnVoid() =>
            AssertThrowsForNonVoidEventMethod(() => ActorEventInterfaceDescription.Create(typeof(INonVoidEvent)));
    }

    public sealed class CreateUsingCRCId : ActorEventInterfaceDescriptionTest
    {
        readonly Type type = typeof(IValidEvent);
        readonly MethodInfo method = typeof(IValidEvent).GetMethod(nameof(IValidEvent.Notify));

        [Fact]
        public void ReturnsDescriptionWithInterfaceType() =>
            Assert.Same(type, ActorEventInterfaceDescription.CreateUsingCRCId(type).InterfaceType);

        [Fact]
        public void ReturnsDescriptionWithIdComputedWithCRC() =>
            Assert.Equal(IdUtil.ComputeIdWithCRC(type), ActorEventInterfaceDescription.CreateUsingCRCId(type).Id);

        [Fact]
        public void ReturnsDescriptionWithV1IdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(type), ActorEventInterfaceDescription.CreateUsingCRCId(type).V1Id);

        [Fact]
        public void ReturnsDescriptionWithMethodDescriptionForEachInterfaceMethod() =>
            Assert.Same(method, Assert.Single(ActorEventInterfaceDescription.CreateUsingCRCId(type).Methods).MethodInfo);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithCRC() =>
            Assert.Equal(IdUtil.ComputeIdWithCRC(method), Assert.Single(ActorEventInterfaceDescription.CreateUsingCRCId(type).Methods).Id);

        [Fact]
        public void ReturnsDescriptionWithMethodV1IdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(method), Assert.Single(ActorEventInterfaceDescription.CreateUsingCRCId(type).Methods).V1Id);

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INoBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(IMultipleBaseInterfaces)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INonActorEventsBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodDoesNotReturnVoid() =>
            AssertThrowsForNonVoidEventMethod(() => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INonVoidEvent)));
    }

    static void AssertThrowsForInvalidInterface(Type invalidType, Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal("actorEventInterfaceType", exception.ParamName);
        Assert.Contains(invalidType.FullName, exception.Message);
        Assert.Contains(typeof(IActorEvents).ToString(), exception.Message);
    }

    static void AssertThrowsForNonVoidEventMethod(Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal("actorEventInterfaceType", exception.ParamName);
        Assert.Contains(nameof(INonVoidEvent.NotifyAsync), exception.Message);
        Assert.Contains(typeof(INonVoidEvent).FullName, exception.Message);
        Assert.Contains(typeof(Task).FullName, exception.Message);
        Assert.Contains(typeof(void).ToString(), exception.Message);
    }
}
