// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Linq;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Common;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Description;

public abstract class InterfaceDescriptionTest
{
    readonly InterfaceDescription sut;

    // Constructor parameters
    readonly string kindName = fuzzy.String().LettersOrDigits();
    readonly Type interfaceType = typeof(IRemotedInterface);
    readonly bool useCRCIdGeneration = false;

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    InterfaceDescriptionTest() =>
        sut = new TestInterfaceDescription(kindName, interfaceType, useCRCIdGeneration);

    public sealed class Constructor : InterfaceDescriptionTest
    {
        const string knownKind = "service";
        const string expectedParamName = knownKind + "InterfaceType";

        [Fact]
        public void ThrowsArgumentExceptionWhenInterfaceTypeIsOpenGeneric()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(knownKind, typeof(IGeneric<>), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenInterfaceTypeIsClosedGeneric()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(knownKind, typeof(IGeneric<int>), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenInterfaceHasOverloadedMethods()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(knownKind, typeof(IOverloaded), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenInterfaceHasGenericMethod()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(knownKind, typeof(IGenericMethod), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenMethodDoesNotReturnTaskAndReturnCheckIsEnsureReturnsTask()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(knownKind, typeof(INonTask), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenMethodDoesNotReturnVoidAndReturnCheckIsEnsureReturnsVoid()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(knownKind, typeof(IRemotedInterface), useCRCIdGeneration, MethodReturnCheck.EnsureReturnsVoid));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void AcceptsVoidReturningMethodWhenReturnCheckIsEnsureReturnsVoid()
        {
            var description = new TestInterfaceDescription(knownKind, typeof(IVoid), useCRCIdGeneration, MethodReturnCheck.EnsureReturnsVoid);
            Assert.Same(typeof(IVoid), description.InterfaceType);
        }
    }

    public sealed class Id : InterfaceDescriptionTest
    {
        [Fact]
        public void ReturnsNonCRCIdWhenUseCRCIdGenerationIsFalse() =>
            Assert.Equal(IdUtil.ComputeId(interfaceType), sut.Id);

        [Fact]
        public void ReturnsCRCIdWhenUseCRCIdGenerationIsTrue()
        {
            var crc = new TestInterfaceDescription(kindName, interfaceType, useCRCIdGeneration: true);
            Assert.Equal(IdUtil.ComputeIdWithCRC(interfaceType), crc.Id);
        }
    }

    public sealed class InterfaceType : InterfaceDescriptionTest
    {
        [Fact]
        public void ReturnsTypePassedToConstructor() =>
            Assert.Same(interfaceType, sut.InterfaceType);
    }

    public sealed class Methods : InterfaceDescriptionTest
    {
        [Fact]
        public void ReturnsDescriptionForEachInterfaceMethod()
        {
            var expected = interfaceType.GetMethods().Select(m => m.Name).ToArray();
            var actual = sut.Methods.Select(m => m.Name).ToArray();
            Assert.Equal(expected, actual);
        }
    }

    public sealed class V1Id : InterfaceDescriptionTest
    {
        [Fact]
        public void IsZeroWhenUseCRCIdGenerationIsFalse() =>
            Assert.Equal(0, sut.V1Id);

        [Fact]
        public void ReturnsNonCRCIdWhenUseCRCIdGenerationIsTrue()
        {
            var crc = new TestInterfaceDescription(kindName, interfaceType, useCRCIdGeneration: true);
            Assert.Equal(IdUtil.ComputeId(interfaceType), crc.V1Id);
        }
    }

    interface IRemotedInterface
    {
        Task FirstAsync();
        Task SecondAsync();
    }

    interface IGeneric<T>
    {
        Task DoAsync(T value);
    }

    interface IOverloaded
    {
        Task DoAsync();
        Task DoAsync(int value);
    }

    interface IGenericMethod
    {
        Task DoAsync<T>(T value);
    }

    interface INonTask
    {
        int DoAsync();
    }

    interface IVoid
    {
        void Do();
    }

    sealed class TestInterfaceDescription : InterfaceDescription
    {
        public TestInterfaceDescription(
            string remotedInterfaceKindName,
            Type remotedInterfaceType,
            bool useCRCIdGeneration,
            MethodReturnCheck methodReturnCheck = MethodReturnCheck.EnsureReturnsTask)
            : base(remotedInterfaceKindName, remotedInterfaceType, useCRCIdGeneration, methodReturnCheck)
        {
        }
    }
}
