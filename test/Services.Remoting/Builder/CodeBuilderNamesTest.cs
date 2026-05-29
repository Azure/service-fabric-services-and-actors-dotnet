// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.Builder;

public abstract class CodeBuilderNamesTest
{
    readonly TestCodeBuilderNames sut;

    // Constructor parameters
    readonly string namePrefix = fuzzy.String().LettersOrDigits();

    readonly string dataContractNamespace = fuzzy.String().LettersOrDigits();
    readonly Type interfaceType = typeof(IDummy);

    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    CodeBuilderNamesTest() =>
        sut = new TestCodeBuilderNames(namePrefix, dataContractNamespace);

    public sealed class Constructor : CodeBuilderNamesTest
    {
        [Fact]
        public void DefaultsNamePrefixToGen()
        {
            var defaultSut = new TestCodeBuilderNames(dataContractNamespace);
            Assert.Equal($"{interfaceType.Name}genProxy", defaultSut.GetProxyClassName(interfaceType));
        }
    }

    public sealed class GetDataContractNamespace : CodeBuilderNamesTest
    {
        [Fact]
        public void IsAbstract() =>
            Assert.True(typeof(CodeBuilderNames).GetMethod(nameof(CodeBuilderNames.GetDataContractNamespace)).IsAbstract);

        [Fact]
        public void ReturnsValueProvidedByDerivedClass() =>
            Assert.Equal(dataContractNamespace, sut.GetDataContractNamespace());
    }

    public sealed class GetMethodBodyTypesAssemblyName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceFullNameWithMtSuffixAndPrefix() =>
            Assert.Equal($"{interfaceType.FullName}_.{namePrefix}.mt", sut.GetMethodBodyTypesAssemblyName(interfaceType));
    }

    public sealed class GetMethodBodyTypesAssemblyNamespace : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceFullNameWithMtSuffixAndPrefix() =>
            Assert.Equal($"{interfaceType.FullName}_.{namePrefix}.mt", sut.GetMethodBodyTypesAssemblyNamespace(interfaceType));
    }

    public sealed class GetMethodDispatcherAssemblyName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceFullNameWithDispSuffixAndPrefix() =>
            Assert.Equal($"{interfaceType.FullName}_.{namePrefix}.disp", sut.GetMethodDispatcherAssemblyName(interfaceType));
    }

    public sealed class GetMethodDispatcherAssemblyNamespace : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceFullNameWithDispSuffixAndPrefix() =>
            Assert.Equal($"{interfaceType.FullName}_.{namePrefix}.disp", sut.GetMethodDispatcherAssemblyNamespace(interfaceType));
    }

    public sealed class GetMethodDispatcherClassName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceNameWithMethodDispatcherSuffix() =>
            Assert.Equal($"{interfaceType.Name}MethodDispatcher", sut.GetMethodDispatcherClassName(interfaceType));
    }

    public sealed class GetProxyActivatorClassName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceNameWithPrefixAndProxyActivatorSuffix() =>
            Assert.Equal($"{interfaceType.Name}{namePrefix}ProxyActivator", sut.GetProxyActivatorClassName(interfaceType));
    }

    public sealed class GetProxyAssemblyName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceFullNameWithProxySuffixAndPrefix() =>
            Assert.Equal($"{interfaceType.FullName}_.{namePrefix}.proxy", sut.GetProxyAssemblyName(interfaceType));
    }

    public sealed class GetProxyAssemblyNamespace : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceFullNameWithProxySuffixAndPrefix() =>
            Assert.Equal($"{interfaceType.FullName}_.{namePrefix}.proxy", sut.GetProxyAssemblyNamespace(interfaceType));
    }

    public sealed class GetProxyClassName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsInterfaceNameWithPrefixAndProxySuffix() =>
            Assert.Equal($"{interfaceType.Name}{namePrefix}Proxy", sut.GetProxyClassName(interfaceType));
    }

    public sealed class GetRequestBodyTypeName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsMethodNameWithReqBodySuffix()
        {
            string methodName = fuzzy.String().LettersOrDigits();
            Assert.Equal($"{methodName}ReqBody", sut.GetRequestBodyTypeName(methodName));
        }
    }

    public sealed class GetResponseBodyTypeName : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsMethodNameWithRespBodySuffix()
        {
            string methodName = fuzzy.String().LettersOrDigits();
            Assert.Equal($"{methodName}RespBody", sut.GetResponseBodyTypeName(methodName));
        }
    }

    public sealed class InterfaceId : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsConstantParameterName() =>
            Assert.Equal("interfaceId", sut.InterfaceId);
    }

    public sealed class MethodId : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsConstantParameterName() =>
            Assert.Equal("methodId", sut.MethodId);
    }

    public sealed class RequestBody : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsConstantParameterName() =>
            Assert.Equal("requestBody", sut.RequestBody);
    }

    public sealed class RetVal : CodeBuilderNamesTest
    {
        [Fact]
        public void ReturnsConstantVariableName() =>
            Assert.Equal("retVal", sut.RetVal);
    }

    interface IDummy { }

    sealed class TestCodeBuilderNames : CodeBuilderNames
    {
        readonly string dataContractNamespace;

        internal TestCodeBuilderNames(string dataContractNamespace) =>
            this.dataContractNamespace = dataContractNamespace;

        internal TestCodeBuilderNames(string namePrefix, string dataContractNamespace)
            : base(namePrefix) =>
            this.dataContractNamespace = dataContractNamespace;

        public override string GetDataContractNamespace() => dataContractNamespace;
    }
}
