// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Tasks;
using Fuzzy;
using Microsoft.ServiceFabric.Services.Common;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Description;

public abstract class InterfaceDescriptionTest
{
    readonly InterfaceDescription sut;

    // Constructor parameters
    readonly string remotedInterfaceKindName = fuzzy.String();
    readonly Type remotedInterfaceType = typeof(IRemotedInterface);
    readonly bool useCRCIdGeneration = fuzzy.Boolean();
    readonly MethodReturnCheck methodReturnCheck = MethodReturnCheck.EnsureReturnsTask;

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    InterfaceDescriptionTest() =>
        sut = new TestInterfaceDescription(remotedInterfaceKindName, remotedInterfaceType, useCRCIdGeneration, methodReturnCheck);

    public sealed class Constructor : InterfaceDescriptionTest
    {
        readonly string expectedParamName;

        public Constructor() => expectedParamName = remotedInterfaceKindName + "InterfaceType";

        [Fact]
        public void InitializesInterfaceType() =>
            Assert.Same(remotedInterfaceType, sut.InterfaceType);

        [Fact]
        public void InitializesMethodsFromInterfaceMethods()
        {
            string[] expected = remotedInterfaceType.GetMethods().Select(m => m.Name).ToArray();
            string[] actual = sut.Methods.Select(m => m.Name).ToArray();
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void InitializesIdAndV1IdWhenUseCRCIdGenerationIsFalse()
        {
            var noCrc = new TestInterfaceDescription(remotedInterfaceKindName, remotedInterfaceType, useCRCIdGeneration: false);
            Assert.Equal(IdUtil.ComputeId(remotedInterfaceType), noCrc.Id);
            Assert.Equal(0, noCrc.V1Id);
        }

        [Fact]
        public void InitializesIdAndV1IdWhenUseCRCIdGenerationIsTrue()
        {
            var crc = new TestInterfaceDescription(remotedInterfaceKindName, remotedInterfaceType, useCRCIdGeneration: true);
            Assert.Equal(IdUtil.ComputeIdWithCRC(remotedInterfaceType), crc.Id);
            Assert.Equal(IdUtil.ComputeId(remotedInterfaceType), crc.V1Id);
        }

        [Fact]
        public void DoesNotThrowWhenRemotedInterfaceTypeMethodReturnsVoidAndMethodReturnCheckIsEnsureReturnsVoid() =>
            _ = new TestInterfaceDescription(remotedInterfaceKindName, typeof(IVoid), useCRCIdGeneration, MethodReturnCheck.EnsureReturnsVoid);

        [Fact]
        public void DoesNotThrowWhenRemotedInterfaceTypeMethodReturnsTaskAndMethodReturnCheckIsEnsureReturnsTask() =>
            _ = new TestInterfaceDescription(remotedInterfaceKindName, typeof(IGenericTask), useCRCIdGeneration);

        [Fact(Explicit = true)] // TODO: SUT bug. Missing argument validation.
        public void ThrowsArgumentNullExceptionWhenRemotedInterfaceTypeIsNull()
        {
            // InterfaceDescription's EnsureNotGeneric runs before any null check and calls
            // remotedInterfaceType.GetTypeInfo(), so ArgumentNullException.ParamName is "type"
            // instead of the kind-derived name.
            var exception = Assert.Throws<ArgumentNullException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, null, useCRCIdGeneration));
            Assert.Equal(nameof(remotedInterfaceType), exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenRemotedInterfaceTypeIsOpenGeneric()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, typeof(IGeneric<>), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenRemotedInterfaceTypeIsClosedGeneric()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, typeof(IGeneric<int>), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenRemotedInterfaceTypeHasOverloadedMethods()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, typeof(IOverloaded), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenRemotedInterfaceTypeHasGenericMethod()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, typeof(IGenericMethod), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenRemotedInterfaceTypeHasVariableArgsMethod()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, BuildInterfaceWithVarArgsMethod(), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenMethodDoesNotReturnTaskAndMethodReturnCheckIsEnsureReturnsTask()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, typeof(INonTask), useCRCIdGeneration));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        [Fact]
        public void ThrowsArgumentExceptionWhenMethodDoesNotReturnVoidAndMethodReturnCheckIsEnsureReturnsVoid()
        {
            var exception = Assert.Throws<ArgumentException>(
                () => new TestInterfaceDescription(remotedInterfaceKindName, typeof(IRemotedInterface), useCRCIdGeneration, MethodReturnCheck.EnsureReturnsVoid));
            Assert.Equal(expectedParamName, exception.ParamName);
        }

        static Type BuildInterfaceWithVarArgsMethod()
        {
            // C# does not allow declaring varargs methods on interfaces, so emit one via Reflection.Emit.
            // The varargs validation checks CallingConvention == CallingConventions.VarArgs (no HasThis flag),
            // so the emitted method must be static to omit HasThis.
            var assembly = AssemblyBuilder.DefineDynamicAssembly(
                new AssemblyName(nameof(BuildInterfaceWithVarArgsMethod)), AssemblyBuilderAccess.Run);
            ModuleBuilder module = assembly.DefineDynamicModule("M");
            TypeBuilder type = module.DefineType(
                "IVarArgs",
                TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract);
            MethodBuilder method = type.DefineMethod(
                "DoAsync",
                MethodAttributes.Public | MethodAttributes.Static,
                CallingConventions.VarArgs,
                typeof(Task),
                Type.EmptyTypes);
            ILGenerator il = method.GetILGenerator();
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ret);
            return type.CreateType();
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

        interface IGenericTask
        {
            Task<string> DoAsync();
        }
    }

    interface IRemotedInterface
    {
        Task FirstAsync();
        Task SecondAsync();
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
