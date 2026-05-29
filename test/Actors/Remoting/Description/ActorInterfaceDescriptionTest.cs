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

public abstract class ActorInterfaceDescriptionTest
{
    readonly ActorInterfaceDescription sut;

    // Constructor parameters
    readonly Type actorInterfaceType = typeof(IValidActor);

    readonly Func<Type, ActorInterfaceDescription> create;

    ActorInterfaceDescriptionTest(Func<Type, ActorInterfaceDescription> create)
    {
        this.create = create;
        sut = create(actorInterfaceType);
    }

    public sealed class Create() : ActorInterfaceDescriptionTest(ActorInterfaceDescription.Create)
    {
        [Fact]
        public void ReturnsDescriptionWithInterfaceType() =>
            Assert.Same(actorInterfaceType, sut.InterfaceType);

        [Fact]
        public void ReturnsDescriptionWithIdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(actorInterfaceType), sut.Id);

        [Fact]
        public void ReturnsDescriptionWithoutV1Id() =>
            Assert.Equal(0, sut.V1Id);

        [Fact]
        public void ReturnsDescriptionWithMethodDescriptionForEachInterfaceMethod() =>
            AssertSameMethodSet(actorInterfaceType.GetMethods(), sut.Methods);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithoutCRC() =>
            Assert.All(sut.Methods, d => Assert.Equal(IdUtil.ComputeId(d.MethodInfo), d.Id));

        [Fact]
        public void ReturnsDescriptionWithoutMethodV1Id() =>
            Assert.All(sut.Methods, d => Assert.Equal(0, d.V1Id));

        [Fact]
        public void AcceptsActorInterfaceTypeDerivedFromAnotherActorInterface()
        {
            ActorInterfaceDescription derived = create(typeof(IDerivedActor));
            Assert.Same(typeof(IDerivedActor), derived.InterfaceType);
            AssertSameMethodSet(typeof(IDerivedActor).GetMethods(), derived.Methods);
        }

        [Fact]
        public void AcceptsActorInterfaceTypeImplementingActorEventPublisher()
        {
            ActorInterfaceDescription description = create(typeof(IActorWithEventPublisher));
            Assert.Same(typeof(IActorWithEventPublisher), description.InterfaceType);
            AssertSameMethodSet(typeof(IActorWithEventPublisher).GetMethods(), description.Methods);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeIsNotAnInterface() =>
            AssertThrowsForNonInterface(typeof(ActorClass));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeIsIActor() =>
            AssertThrowsForInvalidInterface(typeof(IActor));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeDoesNotDeriveFromIActor() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeDerivesFromNonActorInterface() =>
            AssertThrowsForNonActorParent(typeof(IDerivedFromNonActor), typeof(IDisposable));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeIsGeneric() =>
            AssertThrowsForGenericInterface(typeof(IGenericActor<int>));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorMethodDoesNotReturnTask() =>
            AssertThrowsForNonTaskActorMethod();

        [Fact]
        public void ThrowsArgumentExceptionWhenActorMethodIsGeneric() =>
            AssertThrowsForInvalidActorMethod(typeof(IGenericMethodActor), nameof(IGenericMethodActor.Do));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorMethodIsOverloaded() =>
            AssertThrowsForInvalidActorMethod(typeof(IOverloadedActor), nameof(IOverloadedActor.Do));

        [Fact(Explicit = true)] // TODO: SUT bug. EnsureNotVariableArgs equality check is flawed.
        public void ThrowsArgumentExceptionWhenActorMethodHasVariableArgumentList()
        {
            // EnsureNotVariableArgs compares CallingConvention with == instead of &, so the HasThis flag set on
            // instance methods prevents the equality from ever matching VarArgs.
            AssertThrowsForInvalidActorMethod(typeof(IVarArgsActor), nameof(IVarArgsActor.Do));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. Create doesn't validate actorInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorInterfaceTypeIsNull()
        {
            // EnsureActorInterface dereferences actorInterfaceType.GetTypeInfo() without a null guard,
            // surfacing the defect as a NullReferenceException instead of ArgumentNullException.
            var exception = Assert.Throws<ArgumentNullException>(() => create(null));
            Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        }
    }

    public sealed class CreateUsingCRCId() : ActorInterfaceDescriptionTest(ActorInterfaceDescription.CreateUsingCRCId)
    {
        [Fact]
        public void ReturnsDescriptionWithInterfaceType() =>
            Assert.Same(actorInterfaceType, sut.InterfaceType);

        [Fact]
        public void ReturnsDescriptionWithIdComputedWithCRC() =>
            Assert.Equal(IdUtil.ComputeIdWithCRC(actorInterfaceType), sut.Id);

        [Fact]
        public void ReturnsDescriptionWithV1IdComputedWithoutCRC() =>
            Assert.Equal(IdUtil.ComputeId(actorInterfaceType), sut.V1Id);

        [Fact]
        public void ReturnsDescriptionWithMethodDescriptionForEachInterfaceMethod() =>
            AssertSameMethodSet(actorInterfaceType.GetMethods(), sut.Methods);

        [Fact]
        public void ReturnsDescriptionWithMethodIdComputedWithCRC() =>
            Assert.All(sut.Methods, d => Assert.Equal(IdUtil.ComputeIdWithCRC(d.MethodInfo), d.Id));

        [Fact]
        public void ReturnsDescriptionWithMethodV1IdComputedWithoutCRC() =>
            Assert.All(sut.Methods, d => Assert.Equal(IdUtil.ComputeId(d.MethodInfo), d.V1Id));

        [Fact]
        public void AcceptsActorInterfaceTypeDerivedFromAnotherActorInterface()
        {
            ActorInterfaceDescription derived = create(typeof(IDerivedActor));
            Assert.Same(typeof(IDerivedActor), derived.InterfaceType);
            AssertSameMethodSet(typeof(IDerivedActor).GetMethods(), derived.Methods);
        }

        [Fact]
        public void AcceptsActorInterfaceTypeImplementingActorEventPublisher()
        {
            ActorInterfaceDescription description = create(typeof(IActorWithEventPublisher));
            Assert.Same(typeof(IActorWithEventPublisher), description.InterfaceType);
            AssertSameMethodSet(typeof(IActorWithEventPublisher).GetMethods(), description.Methods);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeIsNotAnInterface() =>
            AssertThrowsForNonInterface(typeof(ActorClass));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeIsIActor() =>
            AssertThrowsForInvalidInterface(typeof(IActor));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeDoesNotDeriveFromIActor() =>
            AssertThrowsForInvalidInterface(typeof(INoBaseInterface));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeDerivesFromNonActorInterface() =>
            AssertThrowsForNonActorParent(typeof(IDerivedFromNonActor), typeof(IDisposable));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorInterfaceTypeIsGeneric() =>
            AssertThrowsForGenericInterface(typeof(IGenericActor<int>));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorMethodDoesNotReturnTask() =>
            AssertThrowsForNonTaskActorMethod();

        [Fact]
        public void ThrowsArgumentExceptionWhenActorMethodIsGeneric() =>
            AssertThrowsForInvalidActorMethod(typeof(IGenericMethodActor), nameof(IGenericMethodActor.Do));

        [Fact]
        public void ThrowsArgumentExceptionWhenActorMethodIsOverloaded() =>
            AssertThrowsForInvalidActorMethod(typeof(IOverloadedActor), nameof(IOverloadedActor.Do));

        [Fact(Explicit = true)] // TODO: SUT bug. EnsureNotVariableArgs equality check is flawed.
        public void ThrowsArgumentExceptionWhenActorMethodHasVariableArgumentList()
        {
            // EnsureNotVariableArgs compares CallingConvention with == instead of &, so the HasThis flag set on
            // instance methods prevents the equality from ever matching VarArgs.
            AssertThrowsForInvalidActorMethod(typeof(IVarArgsActor), nameof(IVarArgsActor.Do));
        }

        [Fact(Explicit = true)] // TODO: SUT bug. CreateUsingCRCId doesn't validate actorInterfaceType.
        public void ThrowsArgumentNullExceptionWhenActorInterfaceTypeIsNull()
        {
            // EnsureActorInterface dereferences actorInterfaceType.GetTypeInfo() without a null guard,
            // surfacing the defect as a NullReferenceException instead of ArgumentNullException.
            var exception = Assert.Throws<ArgumentNullException>(() => create(null));
            Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        }
    }

    static void AssertSameMethodSet(MethodInfo[] expected, MethodDescription[] actual)
    {
        static int ByToken(MethodInfo m) => m.MetadataToken;
        var expectedSorted = (MethodInfo[])expected.Clone();
        Array.Sort(expectedSorted, (a, b) => ByToken(a).CompareTo(ByToken(b)));
        MethodInfo[] actualSorted = Array.ConvertAll(actual, d => d.MethodInfo);
        Array.Sort(actualSorted, (a, b) => ByToken(a).CompareTo(ByToken(b)));
        Assert.Equal(expectedSorted, actualSorted);
    }

    void AssertThrowsForNonInterface(Type nonInterfaceType)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(nonInterfaceType));
        Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        Assert.Contains(nonInterfaceType.FullName, exception.Message);
    }

    void AssertThrowsForInvalidInterface(Type invalidType)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(invalidType));
        Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        Assert.Contains(invalidType.FullName, exception.Message);
        Assert.Contains(typeof(IActor).FullName, exception.Message);
    }

    void AssertThrowsForNonActorParent(Type invalidType, Type nonActorParent)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(invalidType));
        Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        Assert.Contains(invalidType.FullName, exception.Message);
        Assert.Contains(nonActorParent.FullName, exception.Message);
        Assert.Contains(typeof(IActor).FullName, exception.Message);
    }

    void AssertThrowsForGenericInterface(Type genericType)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(genericType));
        Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        Assert.Contains(genericType.FullName, exception.Message);
    }

    void AssertThrowsForNonTaskActorMethod()
    {
        var exception = Assert.Throws<ArgumentException>(() => create(typeof(INonTaskActor)));
        Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        Assert.Contains(nameof(INonTaskActor.Do), exception.Message);
        Assert.Contains(typeof(INonTaskActor).FullName, exception.Message);
        Assert.Contains("Task", exception.Message);
    }

    void AssertThrowsForInvalidActorMethod(Type invalidActorType, string invalidMethodName)
    {
        var exception = Assert.Throws<ArgumentException>(() => create(invalidActorType));
        Assert.Equal(nameof(actorInterfaceType), exception.ParamName);
        Assert.Contains(invalidMethodName, exception.Message);
        Assert.Contains(invalidActorType.FullName, exception.Message);
    }

    interface IValidActor : IActor
    {
        Task Do();

        Task Do2();

        Task<int> DoT();
    }

    interface IDerivedActor : IValidActor
    {
        Task DoMore();
    }

    interface IActorEvent : IActorEvents
    {
        void Notify();
    }

    interface IActorWithEventPublisher : IActor, IActorEventPublisher<IActorEvent>
    {
        Task Do();
    }

    interface INoBaseInterface
    {
        Task Do();
    }

    interface IDerivedFromNonActor : IActor, IDisposable
    {
        Task Do();
    }

    interface IGenericActor<T> : IActor
    {
        Task Do(T value);
    }

    interface INonTaskActor : IActor
    {
        void Do();
    }

    interface IGenericMethodActor : IActor
    {
        Task Do<T>(T value);
    }

    interface IOverloadedActor : IActor
    {
        Task Do();

        Task Do(int value);
    }

    interface IVarArgsActor : IActor
    {
        Task Do(__arglist);
    }

    class ActorClass : IActor
    {
    }
}
