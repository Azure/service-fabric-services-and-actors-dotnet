// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using Microsoft.ServiceFabric.Services.Common;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Description;

public abstract class ActorEventInterfaceDescriptionTest
{
    public interface IValidEvent : IActorEvents
    {
        void Notify();
    }

    public interface INoBaseInterface
    {
    }

    public interface IMultipleBaseInterfaces : IActorEvents, IDisposable
    {
    }

    public interface INonActorEventsBaseInterface : IDisposable
    {
    }

    public sealed class Create : ActorEventInterfaceDescriptionTest
    {
        readonly Type type = typeof(IValidEvent);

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
        public void ThrowsArgumentExceptionWhenTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface), () => ActorEventInterfaceDescription.Create(typeof(INoBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces), () => ActorEventInterfaceDescription.Create(typeof(IMultipleBaseInterfaces)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface), () => ActorEventInterfaceDescription.Create(typeof(INonActorEventsBaseInterface)));
    }

    public sealed class CreateUsingCRCId : ActorEventInterfaceDescriptionTest
    {
        readonly Type type = typeof(IValidEvent);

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
        public void ThrowsArgumentExceptionWhenTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INoBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(IMultipleBaseInterfaces)));

        [Fact]
        public void ThrowsArgumentExceptionWhenTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INonActorEventsBaseInterface)));
    }

    static void AssertThrowsForInvalidInterface(Type invalidType, Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal("actorEventInterfaceType", exception.ParamName);
        Assert.Contains(invalidType.FullName, exception.Message);
        Assert.Contains(typeof(IActorEvents).ToString(), exception.Message);
    }
}
