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
    readonly ActorEventInterfaceDescription sut;

    // Constructor parameters
    readonly Type actorEventInterfaceType = typeof(IValidEvent);

    readonly MethodInfo method = typeof(IValidEvent).GetMethod(nameof(IValidEvent.Notify));

    ActorEventInterfaceDescriptionTest(Func<Type, ActorEventInterfaceDescription> create) =>
        sut = create(actorEventInterfaceType);

    public sealed class Create : ActorEventInterfaceDescriptionTest
    {
        public Create() : base(ActorEventInterfaceDescription.Create) { }

        [Fact]
        public void ReturnsDescriptionWithInterfaceType() =>
            Assert.Same(actorEventInterfaceType, sut.InterfaceType);

        [Fact]
        public void ReturnsDescriptionWithIdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(actorEventInterfaceType), sut.Id);

        [Fact]
        public void ReturnsDescriptionWithoutV1Id() =>
            Assert.Equal(0, sut.V1Id);

        [Fact]
        public void ReturnsDescriptionWithMethodDescriptionForEachInterfaceMethod() =>
            Assert.Same(method, Assert.Single(sut.Methods).MethodInfo);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(method), Assert.Single(sut.Methods).Id);

        [Fact]
        public void ReturnsDescriptionWithoutMethodV1Id() =>
            Assert.Equal(0, Assert.Single(sut.Methods).V1Id);

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface), () => ActorEventInterfaceDescription.Create(typeof(INoBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces), () => ActorEventInterfaceDescription.Create(typeof(IMultipleBaseInterfaces)));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface), () => ActorEventInterfaceDescription.Create(typeof(INonActorEventsBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodDoesNotReturnVoid() =>
            AssertThrowsForNonVoidEventMethod(() => ActorEventInterfaceDescription.Create(typeof(INonVoidEvent)));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeIsGeneric() =>
            AssertThrowsForGenericInterface(typeof(IGenericEvent<int>), () => ActorEventInterfaceDescription.Create(typeof(IGenericEvent<int>)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsGeneric() =>
            AssertThrowsForGenericEventMethod(() => ActorEventInterfaceDescription.Create(typeof(IGenericMethodEvent)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsOverloaded() =>
            AssertThrowsForOverloadedEventMethod(() => ActorEventInterfaceDescription.Create(typeof(IOverloadedEvent)));

        [Fact(Explicit = true)] // TODO: SUT bug. EnsureNotVariableArgs equality check is flawed.
        public void ThrowsArgumentExceptionWhenEventMethodHasVariableArgumentList()
        {
            // EnsureNotVariableArgs compares CallingConvention with == instead of &, so the HasThis flag set on
            // instance methods prevents the equality from ever matching VarArgs.
            AssertThrowsForVarArgsEventMethod(() => ActorEventInterfaceDescription.Create(typeof(IVarArgsEvent)));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Create doesn't validate actorEventInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorEventInterfaceTypeIsNull()
        {
            // EnsureActorEventInterface dereferences actorEventInterfaceType.GetInterfaces() without a null
            // guard, surfacing the defect as a NullReferenceException instead of ArgumentNullException.
            var exception = Assert.Throws<ArgumentNullException>(() => ActorEventInterfaceDescription.Create(null));
            Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        }
    }

    public sealed class CreateUsingCRCId : ActorEventInterfaceDescriptionTest
    {
        public CreateUsingCRCId() : base(ActorEventInterfaceDescription.CreateUsingCRCId) { }

        [Fact]
        public void ReturnsDescriptionWithInterfaceType() =>
            Assert.Same(actorEventInterfaceType, sut.InterfaceType);

        [Fact]
        public void ReturnsDescriptionWithIdComputedWithCRC() =>
            Assert.Equal(IdUtil.ComputeIdWithCRC(actorEventInterfaceType), sut.Id);

        [Fact]
        public void ReturnsDescriptionWithV1IdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(actorEventInterfaceType), sut.V1Id);

        [Fact]
        public void ReturnsDescriptionWithMethodDescriptionForEachInterfaceMethod() =>
            Assert.Same(method, Assert.Single(sut.Methods).MethodInfo);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithCRC() =>
            Assert.Equal(IdUtil.ComputeIdWithCRC(method), Assert.Single(sut.Methods).Id);

        [Fact]
        public void ReturnsDescriptionWithMethodV1IdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(method), Assert.Single(sut.Methods).V1Id);

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INoBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(IMultipleBaseInterfaces)));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INonActorEventsBaseInterface)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodDoesNotReturnVoid() =>
            AssertThrowsForNonVoidEventMethod(() => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(INonVoidEvent)));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeIsGeneric() =>
            AssertThrowsForGenericInterface(typeof(IGenericEvent<int>), () => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(IGenericEvent<int>)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsGeneric() =>
            AssertThrowsForGenericEventMethod(() => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(IGenericMethodEvent)));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsOverloaded() =>
            AssertThrowsForOverloadedEventMethod(() => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(IOverloadedEvent)));

        [Fact(Explicit = true)] // TODO: SUT bug. EnsureNotVariableArgs equality check is flawed.
        public void ThrowsArgumentExceptionWhenEventMethodHasVariableArgumentList()
        {
            // EnsureNotVariableArgs compares CallingConvention with == instead of &, so the HasThis flag set on
            // instance methods prevents the equality from ever matching VarArgs.
            AssertThrowsForVarArgsEventMethod(() => ActorEventInterfaceDescription.CreateUsingCRCId(typeof(IVarArgsEvent)));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. CreateUsingCRCId doesn't validate actorEventInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorEventInterfaceTypeIsNull()
        {
            // EnsureActorEventInterface dereferences actorEventInterfaceType.GetInterfaces() without a null
            // guard, surfacing the defect as a NullReferenceException instead of ArgumentNullException.
            var exception = Assert.Throws<ArgumentNullException>(() => ActorEventInterfaceDescription.CreateUsingCRCId(null));
            Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        }
    }

    static void AssertThrowsForInvalidInterface(Type invalidType, Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(invalidType.FullName, exception.Message);
        Assert.Contains(typeof(IActorEvents).ToString(), exception.Message);
    }

    static void AssertThrowsForGenericInterface(Type genericType, Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(genericType.FullName, exception.Message);
    }

    static void AssertThrowsForNonVoidEventMethod(Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(nameof(INonVoidEvent.Notify), exception.Message);
        Assert.Contains(typeof(INonVoidEvent).FullName, exception.Message);
        Assert.Contains(typeof(Task).FullName, exception.Message);
        Assert.Contains(typeof(void).ToString(), exception.Message);
    }

    static void AssertThrowsForOverloadedEventMethod(Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(nameof(IOverloadedEvent.Notify), exception.Message);
        Assert.Contains(typeof(IOverloadedEvent).FullName, exception.Message);
    }

    static void AssertThrowsForGenericEventMethod(Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(nameof(IGenericMethodEvent.Notify), exception.Message);
        Assert.Contains(typeof(IGenericMethodEvent).FullName, exception.Message);
    }

    static void AssertThrowsForVarArgsEventMethod(Action act)
    {
        var exception = Assert.Throws<ArgumentException>(act);
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(nameof(IVarArgsEvent.Notify), exception.Message);
        Assert.Contains(typeof(IVarArgsEvent).FullName, exception.Message);
    }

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
        Task Notify();
    }

    interface IGenericEvent<T> : IActorEvents
    {
        void Notify(T value);
    }

    interface IGenericMethodEvent : IActorEvents
    {
        void Notify<T>(T value);
    }

    interface IOverloadedEvent : IActorEvents
    {
        void Notify();

        void Notify(int value);
    }

    interface IVarArgsEvent : IActorEvents
    {
        void Notify(__arglist);
    }
}
