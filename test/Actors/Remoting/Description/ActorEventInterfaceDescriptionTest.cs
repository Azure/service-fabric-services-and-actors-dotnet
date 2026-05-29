// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.ServiceFabric.Services.Common;
using Microsoft.ServiceFabric.Services.Remoting.Description;
using Xunit;

namespace Microsoft.ServiceFabric.Actors.Remoting.Description;

public abstract class ActorEventInterfaceDescriptionTest
{
    readonly ActorEventInterfaceDescription sut;

    // Constructor parameters
    readonly Type actorEventInterfaceType = typeof(IValidEvent);

    readonly Func<Type, ActorEventInterfaceDescription> create;
    readonly MethodInfo[] methods;

    ActorEventInterfaceDescriptionTest(Func<Type, ActorEventInterfaceDescription> create)
    {
        this.create = create;
        methods = actorEventInterfaceType.GetMethods();
        sut = create(actorEventInterfaceType);
    }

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
            AssertSameMethodSet(methods, sut.Methods);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithoutCRC() =>
            Assert.All(sut.Methods, d => Assert.Equal(IdUtil.ComputeId(d.MethodInfo), d.Id));

        [Fact]
        public void ReturnsDescriptionWithoutMethodV1Id() =>
            Assert.All(sut.Methods, d => Assert.Equal(0, d.V1Id));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodDoesNotReturnVoid() =>
            AssertThrowsForNonVoidEventMethod();

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeIsGeneric() =>
            AssertThrowsForGenericInterface(typeof(IGenericEvent<int>));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsGeneric() =>
            AssertThrowsForInvalidEventMethod(typeof(IGenericMethodEvent), nameof(IGenericMethodEvent.Notify));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsOverloaded() =>
            AssertThrowsForInvalidEventMethod(typeof(IOverloadedEvent), nameof(IOverloadedEvent.Notify));

        [Fact(Explicit = true)] // TODO: SUT bug. EnsureNotVariableArgs equality check is flawed.
        public void ThrowsArgumentExceptionWhenEventMethodHasVariableArgumentList()
        {
            // EnsureNotVariableArgs compares CallingConvention with == instead of &, so the HasThis flag set on
            // instance methods prevents the equality from ever matching VarArgs.
            AssertThrowsForInvalidEventMethod(typeof(IVarArgsEvent), nameof(IVarArgsEvent.Notify));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Create doesn't validate actorEventInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorEventInterfaceTypeIsNull()
        {
            // EnsureActorEventInterface dereferences actorEventInterfaceType.GetInterfaces() without a null
            // guard, surfacing the defect as a NullReferenceException instead of ArgumentNullException.
            var exception = Assert.Throws<ArgumentNullException>(() => create(null));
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
            AssertSameMethodSet(methods, sut.Methods);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithCRC() =>
            Assert.All(sut.Methods, d => Assert.Equal(IdUtil.ComputeIdWithCRC(d.MethodInfo), d.Id));

        [Fact]
        public void ReturnsDescriptionWithMethodV1IdComputedWithoutCRC() =>
            Assert.All(sut.Methods, d => Assert.Equal(IdUtil.ComputeId(d.MethodInfo), d.V1Id));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasNoBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeHasMultipleBaseInterfaces() =>
            AssertThrowsForInvalidInterface(typeof(IMultipleBaseInterfaces));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeDoesNotDeriveFromIActorEvents() =>
            AssertThrowsForInvalidInterface(typeof(INonActorEventsBaseInterface));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodDoesNotReturnVoid() =>
            AssertThrowsForNonVoidEventMethod();

        [Fact]
        public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeIsGeneric() =>
            AssertThrowsForGenericInterface(typeof(IGenericEvent<int>));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsGeneric() =>
            AssertThrowsForInvalidEventMethod(typeof(IGenericMethodEvent), nameof(IGenericMethodEvent.Notify));

        [Fact]
        public void ThrowsArgumentExceptionWhenEventMethodIsOverloaded() =>
            AssertThrowsForInvalidEventMethod(typeof(IOverloadedEvent), nameof(IOverloadedEvent.Notify));

        [Fact(Explicit = true)] // TODO: SUT bug. EnsureNotVariableArgs equality check is flawed.
        public void ThrowsArgumentExceptionWhenEventMethodHasVariableArgumentList()
        {
            // EnsureNotVariableArgs compares CallingConvention with == instead of &, so the HasThis flag set on
            // instance methods prevents the equality from ever matching VarArgs.
            AssertThrowsForInvalidEventMethod(typeof(IVarArgsEvent), nameof(IVarArgsEvent.Notify));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. CreateUsingCRCId doesn't validate actorEventInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorEventInterfaceTypeIsNull()
        {
            // EnsureActorEventInterface dereferences actorEventInterfaceType.GetInterfaces() without a null
            // guard, surfacing the defect as a NullReferenceException instead of ArgumentNullException.
            var exception = Assert.Throws<ArgumentNullException>(() => create(null));
            Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        }
    }

    static void AssertSameMethodSet(MethodInfo[] expected, MethodDescription[] actual)
    {
        static int ByToken(MethodInfo m) => m.MetadataToken;
        var expectedSorted = (MethodInfo[])expected.Clone();
        Array.Sort(expectedSorted, (a, b) => ByToken(a).CompareTo(ByToken(b)));
        var actualSorted = Array.ConvertAll(actual, d => d.MethodInfo);
        Array.Sort(actualSorted, (a, b) => ByToken(a).CompareTo(ByToken(b)));
        Assert.Equal(expectedSorted, actualSorted);
    }

    void AssertThrowsForInvalidInterface(Type invalidType)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(invalidType));
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(invalidType.FullName, exception.Message);
        Assert.Contains(typeof(IActorEvents).ToString(), exception.Message);
    }

    void AssertThrowsForGenericInterface(Type genericType)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(genericType));
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(genericType.FullName, exception.Message);
    }

    void AssertThrowsForNonVoidEventMethod()
    {
        var exception = Assert.Throws<ArgumentException>(() => create(typeof(INonVoidEvent)));
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(nameof(INonVoidEvent.Notify), exception.Message);
        Assert.Contains(typeof(INonVoidEvent).FullName, exception.Message);
        Assert.Contains(typeof(Task).FullName, exception.Message);
        Assert.Contains(typeof(void).FullName, exception.Message);
    }

    void AssertThrowsForInvalidEventMethod(Type invalidEventType, string invalidMethodName)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(invalidEventType));
        Assert.Equal(nameof(actorEventInterfaceType), exception.ParamName);
        Assert.Contains(invalidMethodName, exception.Message);
        Assert.Contains(invalidEventType.FullName, exception.Message);
    }

    interface IValidEvent : IActorEvents
    {
        void Notify();

        void Notify2();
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
