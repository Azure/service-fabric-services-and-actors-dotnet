// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderUtilsTest
{
    readonly ModuleBuilder module =
        CodeBuilderUtils.CreateModuleBuilder(CodeBuilderUtils.CreateAssemblyBuilder(NewName()), NewName());

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    public sealed class AddDataMemberField : CodeBuilderUtilsTest
    {
        readonly TypeBuilder dcTypeBuilder;

        // Method parameters
        readonly Type fieldType = typeof(int);
        readonly string fieldName = NewName();

        public AddDataMemberField() =>
            dcTypeBuilder = CodeBuilderUtils.CreateDataContractTypeBuilder(module, NewName(), NewName());

        [Fact]
        public void AddsPublicFieldWithGivenNameAndTypeMarkedWithNonRequiredDataMemberAttribute()
        {
            CodeBuilderUtils.AddDataMemberField(dcTypeBuilder, fieldType, fieldName);
            FieldInfo field = dcTypeBuilder.CreateType().GetField(fieldName);
            Assert.NotNull(field);
            Assert.True(field.IsPublic);
            Assert.Same(fieldType, field.FieldType);
            DataMemberAttribute attribute = field.GetCustomAttribute<DataMemberAttribute>();
            Assert.NotNull(attribute);
            Assert.False(attribute.IsRequired);
        }
    }

    public sealed class CreateAssemblyBuilder : CodeBuilderUtilsTest
    {
        // Method parameters
        readonly string assemblyName = NewName();

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ReturnsAssemblyBuilderWithGivenName(bool saveOnDisk)
        {
            AssemblyBuilder result = CodeBuilderUtils.CreateAssemblyBuilder(assemblyName, saveOnDisk);
            Assert.Equal(assemblyName, result.GetName().Name);
        }
    }

    public sealed class CreateClassBuilder_ModuleBuilder_String_String_IEnumerableOfType : CodeBuilderUtilsTest
    {
        // Method parameters
        readonly string ns = NewName();
        readonly string className = NewName();
        readonly IEnumerable<Type> interfaces = [typeof(IMarker)];

        [Fact]
        public void DefinesPublicClassDerivedFromObject()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, interfaces);
            Assert.True(result.IsPublic);
            Assert.Same(typeof(object), result.BaseType);
        }

        [Fact]
        public void AddsGivenInterfacesToType()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, interfaces);
            Assert.Single(result.CreateType().GetInterfaces(), typeof(IMarker));
        }

        [Fact]
        public void DoesNotAddInterfacesWhenInterfacesIsNull()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, interfaces: null);
            Assert.Empty(result.CreateType().GetInterfaces());
        }
    }

    public sealed class CreateClassBuilder_ModuleBuilder_String_String_Type : CodeBuilderUtilsTest
    {
        // Method parameters
        readonly string ns = NewName();
        readonly string className = NewName();
        readonly Type baseType = typeof(TestBase);

        [Fact]
        public void DefinesPublicClass()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType);
            Assert.True(result.IsPublic);
            Assert.True(result.IsClass);
        }

        [Fact]
        public void PrependsNamespaceToClassNameWhenNsIsNotNullOrEmpty()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType);
            Assert.Equal($"{ns}.{className}", result.FullName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void UsesClassNameAsFullNameWhenNsIsNullOrEmpty(string ns)
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType);
            Assert.Equal(className, result.FullName);
        }

        [Fact]
        public void DefinesTypeWithGivenBaseTypeWhenBaseTypeIsNotNull()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType);
            Assert.Same(baseType, result.BaseType);
        }

        [Fact]
        public void DefinesTypeDerivedFromObjectWhenBaseTypeIsNull()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType: null);
            Assert.Same(typeof(object), result.BaseType);
        }
    }

    public sealed class CreateClassBuilder_ModuleBuilder_String_String_Type_IEnumerableOfType : CodeBuilderUtilsTest
    {
        // Method parameters
        readonly string ns = NewName();
        readonly string className = NewName();
        readonly Type baseType = typeof(TestBase);
        readonly IEnumerable<Type> interfaces = [typeof(IMarker), typeof(IMarker2)];

        [Fact]
        public void DefinesClassWithGivenBaseType()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType, interfaces);
            Assert.Same(baseType, result.BaseType);
        }

        [Fact]
        public void AddsEachGivenInterfaceToType()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType, interfaces);
            Type[] actual = result.CreateType().GetInterfaces();
            Assert.Equal(interfaces.Count(), actual.Length);
            foreach (Type expected in interfaces)
                Assert.Contains(expected, actual);
        }

        [Fact]
        public void DoesNotAddInterfacesWhenInterfacesIsNull()
        {
            TypeBuilder result = CodeBuilderUtils.CreateClassBuilder(module, ns, className, baseType, interfaces: null);
            Assert.Empty(result.CreateType().GetInterfaces());
        }
    }

    public sealed class CreateDataContractTypeBuilder : CodeBuilderUtilsTest
    {
        // Method parameters
        readonly string ns = NewName();
        readonly string typeName = NewName();
        readonly string dcNamespace = NewName();
        readonly string dcName = NewName();

        [Fact]
        public void DefinesPublicTypeDerivedFromObjectWithGivenName()
        {
            TypeBuilder result = CodeBuilderUtils.CreateDataContractTypeBuilder(module, ns, typeName);
            Assert.Equal($"{ns}.{typeName}", result.FullName);
            Assert.True(result.IsPublic);
            Assert.Same(typeof(object), result.BaseType);
        }

        [Fact]
        public void StampsDataContractAttributeWithoutNameOrNamespaceWhenBothAreNull()
        {
            TypeBuilder result = CodeBuilderUtils.CreateDataContractTypeBuilder(module, ns, typeName);
            DataContractAttribute attribute = result.CreateType().GetCustomAttribute<DataContractAttribute>();
            Assert.NotNull(attribute);
            Assert.Null(attribute.Name);
            Assert.Null(attribute.Namespace);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void StampsDataContractAttributeWithGivenNamespaceWhenDcNameIsNullOrEmpty(string dcName)
        {
            TypeBuilder result = CodeBuilderUtils.CreateDataContractTypeBuilder(module, ns, typeName, dcNamespace, dcName);
            DataContractAttribute attribute = result.CreateType().GetCustomAttribute<DataContractAttribute>();
            Assert.Equal(dcNamespace, attribute.Namespace);
            Assert.Null(attribute.Name);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void StampsDataContractAttributeWithGivenNameWhenDcNamespaceIsNullOrEmpty(string dcNamespace)
        {
            TypeBuilder result = CodeBuilderUtils.CreateDataContractTypeBuilder(module, ns, typeName, dcNamespace, dcName);
            DataContractAttribute attribute = result.CreateType().GetCustomAttribute<DataContractAttribute>();
            Assert.Equal(dcName, attribute.Name);
            Assert.Null(attribute.Namespace);
        }

        [Fact]
        public void StampsDataContractAttributeWithGivenNameAndNamespaceWhenBothAreProvided()
        {
            TypeBuilder result = CodeBuilderUtils.CreateDataContractTypeBuilder(module, ns, typeName, dcNamespace, dcName);
            DataContractAttribute attribute = result.CreateType().GetCustomAttribute<DataContractAttribute>();
            Assert.Equal(dcNamespace, attribute.Namespace);
            Assert.Equal(dcName, attribute.Name);
        }
    }

    public sealed class CreateExplitInterfaceMethodBuilder : CodeBuilderUtilsTest
    {
        readonly TypeBuilder typeBuilder;

        // Method parameters
        readonly MethodInfo interfaceMethod = typeof(IDummy).GetMethod(nameof(IDummy.Compute));

        public CreateExplitInterfaceMethodBuilder() =>
            typeBuilder = CodeBuilderUtils.CreateClassBuilder(module, NewName(), NewName(), interfaces: [typeof(IDummy)]);

        [Fact]
        public void DefinesMethodNamedAfterDeclaringInterfaceAndMethod()
        {
            MethodBuilder result = CodeBuilderUtils.CreateExplitInterfaceMethodBuilder(typeBuilder, interfaceMethod);
            MethodInfo method = Finalize(typeBuilder, result, interfaceMethod.ReturnType);
            Assert.Equal($"{nameof(IDummy)}.{nameof(IDummy.Compute)}", method.Name);
        }

        [Fact]
        public void DefinesPrivateHideBySigNewSlotVirtualFinalMethod()
        {
            MethodBuilder result = CodeBuilderUtils.CreateExplitInterfaceMethodBuilder(typeBuilder, interfaceMethod);
            MethodInfo method = Finalize(typeBuilder, result, interfaceMethod.ReturnType);
            Assert.True(method.IsPrivate);
            Assert.True(method.IsHideBySig);
            Assert.True((method.Attributes & MethodAttributes.NewSlot) == MethodAttributes.NewSlot);
            Assert.True(method.IsVirtual);
            Assert.True(method.IsFinal);
        }

        [Fact]
        public void CopiesReturnTypeFromInterfaceMethod()
        {
            MethodBuilder result = CodeBuilderUtils.CreateExplitInterfaceMethodBuilder(typeBuilder, interfaceMethod);
            MethodInfo method = Finalize(typeBuilder, result, interfaceMethod.ReturnType);
            Assert.Same(interfaceMethod.ReturnType, method.ReturnType);
        }

        [Fact]
        public void CopiesParameterTypesFromInterfaceMethod()
        {
            MethodBuilder result = CodeBuilderUtils.CreateExplitInterfaceMethodBuilder(typeBuilder, interfaceMethod);
            MethodInfo method = Finalize(typeBuilder, result, interfaceMethod.ReturnType);
            Assert.Equal(
                interfaceMethod.GetParameters().Select(p => p.ParameterType),
                method.GetParameters().Select(p => p.ParameterType));
        }

        [Fact]
        public void RegistersMethodAsExplicitOverrideOfInterfaceMethod()
        {
            MethodBuilder result = CodeBuilderUtils.CreateExplitInterfaceMethodBuilder(typeBuilder, interfaceMethod);
            MethodInfo method = Finalize(typeBuilder, result, interfaceMethod.ReturnType);
            InterfaceMapping mapping = method.DeclaringType.GetInterfaceMap(typeof(IDummy));
            int index = Array.IndexOf(mapping.InterfaceMethods, interfaceMethod);
            Assert.Equal(method, mapping.TargetMethods[index]);
        }
    }

    public sealed class CreateFieldBuilder : CodeBuilderUtilsTest
    {
        readonly TypeBuilder typeBuilder;

        // Method parameters
        readonly Type fieldType = typeof(int);
        readonly string fieldName = NewName();

        public CreateFieldBuilder() =>
            typeBuilder = CodeBuilderUtils.CreateClassBuilder(module, NewName(), NewName(), baseType: null);

        [Fact]
        public void DefinesPublicFieldWithGivenNameAndType()
        {
            FieldBuilder result = CodeBuilderUtils.CreateFieldBuilder(typeBuilder, fieldType, fieldName);
            Assert.Equal(fieldName, result.Name);
            Assert.Same(fieldType, result.FieldType);
            FieldInfo field = typeBuilder.CreateType().GetField(fieldName);
            Assert.True(field.IsPublic);
        }
    }

    public sealed class CreateModuleBuilder : CodeBuilderUtilsTest
    {
        // Method parameters
        readonly AssemblyBuilder assemblyBuilder = CodeBuilderUtils.CreateAssemblyBuilder(NewName());
        readonly string moduleName = NewName();

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ReturnsModuleBuilderInGivenAssemblyBuilder(bool saveOnDisk)
        {
            ModuleBuilder result = CodeBuilderUtils.CreateModuleBuilder(assemblyBuilder, moduleName, saveOnDisk);
            Assert.Same(assemblyBuilder, result.Assembly);
        }
    }

    public sealed class CreateProtectedMethodBuilder : CodeBuilderUtilsTest
    {
        readonly TypeBuilder typeBuilder;

        // Method parameters
        readonly string methodName = NewName();
        readonly Type returnType = typeof(int);
        readonly Type[] parameterTypes = [typeof(string)];

        public CreateProtectedMethodBuilder() =>
            typeBuilder = CodeBuilderUtils.CreateClassBuilder(module, NewName(), NewName(), baseType: null);

        [Fact]
        public void DefinesProtectedHideBySigVirtualMethodWithGivenSignature()
        {
            MethodBuilder result = CodeBuilderUtils.CreateProtectedMethodBuilder(typeBuilder, methodName, returnType, parameterTypes);
            MethodInfo method = Finalize(typeBuilder, result, returnType);
            Assert.Equal(methodName, method.Name);
            Assert.True(method.IsFamily);
            Assert.True(method.IsHideBySig);
            Assert.True(method.IsVirtual);
            Assert.Same(returnType, method.ReturnType);
            Assert.Equal(parameterTypes, method.GetParameters().Select(p => p.ParameterType));
        }
    }

    public sealed class CreatePublicMethodBuilder_TypeBuilder_String : CodeBuilderUtilsTest
    {
        readonly TypeBuilder typeBuilder;

        // Method parameters
        readonly string methodName = NewName();

        public CreatePublicMethodBuilder_TypeBuilder_String() =>
            typeBuilder = CodeBuilderUtils.CreateClassBuilder(module, NewName(), NewName(), baseType: null);

        [Fact]
        public void DefinesPublicHideBySigVirtualMethodWithGivenName()
        {
            MethodBuilder result = CodeBuilderUtils.CreatePublicMethodBuilder(typeBuilder, methodName);
            MethodInfo method = Finalize(typeBuilder, result, typeof(void));
            Assert.Equal(methodName, method.Name);
            Assert.True(method.IsPublic);
            Assert.True(method.IsHideBySig);
            Assert.True(method.IsVirtual);
            Assert.Same(typeof(void), method.ReturnType);
        }
    }

    public sealed class CreatePublicMethodBuilder_TypeBuilder_String_Type_TypeArray : CodeBuilderUtilsTest
    {
        readonly TypeBuilder typeBuilder;

        // Method parameters
        readonly string methodName = NewName();
        readonly Type returnType = typeof(int);
        readonly Type[] parameterTypes = [typeof(string), typeof(double)];

        public CreatePublicMethodBuilder_TypeBuilder_String_Type_TypeArray() =>
            typeBuilder = CodeBuilderUtils.CreateClassBuilder(module, NewName(), NewName(), baseType: null);

        [Fact]
        public void DefinesPublicHideBySigVirtualMethodWithGivenSignature()
        {
            MethodBuilder result = CodeBuilderUtils.CreatePublicMethodBuilder(typeBuilder, methodName, returnType, parameterTypes);
            MethodInfo method = Finalize(typeBuilder, result, returnType);
            Assert.Equal(methodName, method.Name);
            Assert.True(method.IsPublic);
            Assert.True(method.IsHideBySig);
            Assert.True(method.IsVirtual);
            Assert.Same(returnType, method.ReturnType);
            Assert.Equal(parameterTypes, method.GetParameters().Select(p => p.ParameterType));
        }
    }

    public class TestBase { }

    public interface IMarker { }

    public interface IMarker2 { }

    public interface IDummy
    {
        int Compute(string input);
    }

    static string NewName() => fuzzy.String().LettersOrDigits();

    static MethodInfo Finalize(TypeBuilder typeBuilder, MethodBuilder method, Type returnType)
    {
        ILGenerator il = method.GetILGenerator();
        if (returnType != typeof(void))
            il.Emit(returnType.IsValueType ? OpCodes.Ldc_I4_0 : OpCodes.Ldnull);
        il.Emit(OpCodes.Ret);
        return typeBuilder.CreateType()
            .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Single(m => m.Name == method.Name);
    }
}
