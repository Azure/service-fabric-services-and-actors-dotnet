// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Reflection;
using Inspector;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport;
using Moq;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting;

public class ServiceRemotingProviderAttributeTest
{

    public class StaticConstructor : ServiceRemotingProviderAttributeTest
    {
        [Fact]
        public void InitializesEntryAssembly() => Assert.Same(Assembly.GetEntryAssembly(), typeof(ServiceRemotingProviderAttribute).Field<Assembly>().Value);
    }

    public class GetProvider : ServiceRemotingProviderAttributeTest, IDisposable
    {
        readonly Assembly mockAssemblyWithoutRemotingProviderAttribute = MockAssembly();
        readonly Assembly mockAssemblyWithRemotingProviderAttribute;
        readonly ServiceRemotingProviderAttribute expectedRemotingProvider =
            new FabricTransportServiceRemotingProviderAttribute();

        public GetProvider() => mockAssemblyWithRemotingProviderAttribute = MockAssembly(this.expectedRemotingProvider);

        public class WithNullArgument : GetProvider 
        {
            [Fact]
            public void ReturnsRemotingProviderAttributeOfEntryAssembly()
            {
                typeof(ServiceRemotingProviderAttribute).Field<Assembly>().Set(this.mockAssemblyWithRemotingProviderAttribute);

                var provider = ServiceRemotingProviderAttribute.GetProvider();

                Assert.Same(expectedRemotingProvider, provider);
            }
        }

        public class WithTypeArrayArgument : GetProvider 
        {
            readonly Type mockTypeWithRemotingProviderAssemblyAttribute;
            readonly Type mockTypeWithoutRemotingProviderAssemblyAttribute;

            public WithTypeArrayArgument()
            {
                mockTypeWithRemotingProviderAssemblyAttribute = MockType(mockAssemblyWithRemotingProviderAttribute);
                mockTypeWithoutRemotingProviderAssemblyAttribute = MockType(mockAssemblyWithoutRemotingProviderAttribute);
            }

            [Fact]
            public void ReturnsDefaultFabricTransportServiceRemotingProviderWhenTypeHasNoAssemblyProviderAttribute()
            {
                var result = ServiceRemotingProviderAttribute.GetProvider([mockTypeWithoutRemotingProviderAssemblyAttribute]);

                var expected = new FabricTransportServiceRemotingProviderAttribute();
                var actual = Assert.IsType<FabricTransportServiceRemotingProviderAttribute>(result);
                Assert.Equal(expected.RemotingClientVersion, actual.RemotingClientVersion);
                Assert.Equal(expected.RemotingListenerVersion, actual.RemotingListenerVersion);
            }

            [Fact]
            public void ReturnsRemotingProviderAttributeOfTypeAssembly()
            {
                var types = new Type[] { mockTypeWithRemotingProviderAssemblyAttribute };

                var provider = ServiceRemotingProviderAttribute.GetProvider(types);;

                Assert.Same(expectedRemotingProvider, provider);
            }
        }

        public void Dispose() => typeof(ServiceRemotingProviderAttribute).Field<Assembly>().Set(Assembly.GetEntryAssembly());

        static Assembly MockAssembly(ServiceRemotingProviderAttribute provider = null)
        {
            var assembly = new Mock<TestAssembly>();
            Attribute[] attributes = provider == null ? [] : [provider];
            _ = assembly.Setup(_ => _.GetCustomAttributes(typeof(ServiceRemotingProviderAttribute), It.IsAny<bool>())).Returns(attributes);
            return assembly.Object;
        }

        static Type MockType(Assembly assembly)
        {
            var type = new Mock<Type>();
            type.Setup(_ => _.Assembly).Returns(assembly);
#if NETFRAMEWORK
            var reflectableType = type.As<IReflectableType>();
            reflectableType.Setup(_ => _.GetTypeInfo()).Returns(MockTypeInfo(assembly));
#endif
            return type.Object;
        }

#if NETFRAMEWORK
        static TypeInfo MockTypeInfo(Assembly assembly)
        {
            var typeInfo = new Mock<TypeDelegator>();
            typeInfo.Setup(_ => _.Assembly).Returns(assembly);
            return typeInfo.Object;
        }
#endif

        // Make Assembly concrete to enable mocking on NetFx
        public class TestAssembly : Assembly { }
    }
}

