using System;
using System.Fabric;
using System.Numerics;
using Fuzzy;
using Moq;

namespace Microsoft.ServiceFabric
{
    public static class IFuzzExtensions
    {
        public static ICodePackageActivationContext ICodePackageActivationContext(this IFuzz fuzzy)
        {
            var result = new Mock<ICodePackageActivationContext>();
            result.Setup(_ => _.ApplicationName).Returns(fuzzy.String());
            result.Setup(_ => _.ApplicationTypeName).Returns(fuzzy.String());
            return result.Object;
        }

        public static NodeContext NodeContext(this IFuzz fuzzy)
        {
            string nodeName = fuzzy.String();
            BigInteger instanceId = fuzzy.Int64();
            string nodeType = fuzzy.String();
            string ipAddress = fuzzy.String();
            return new NodeContext(nodeName, fuzzy.NodeId(), instanceId, nodeType, ipAddress);
        }

        public static NodeId NodeId(this IFuzz fuzzy)
        {
            BigInteger high = fuzzy.UInt64();
            BigInteger low = fuzzy.UInt64();
            return new NodeId(high, low);
        }

        public static ServiceContext ServiceContext(this IFuzz fuzzy)
        {
            NodeContext nodeContext = fuzzy.NodeContext();
            ICodePackageActivationContext activationContext = fuzzy.ICodePackageActivationContext();
            string serviceTypeName = fuzzy.String();
            Uri serviceName = fuzzy.Uri();
            byte[] initializationData = fuzzy.Array(fuzzy.Byte);
            Guid partitionId = Guid.NewGuid();
            long replicaOrInstanceId = fuzzy.Int64();
            return new Mock<ServiceContext>(nodeContext, activationContext, serviceTypeName, serviceName, initializationData, partitionId, replicaOrInstanceId).Object;
        }

        public static StatefulServiceContext StatefulServiceContext(this IFuzz fuzzy)
        {
            NodeContext nodeContext = fuzzy.NodeContext();
            ICodePackageActivationContext activationContext = fuzzy.ICodePackageActivationContext();
            string serviceTypeName = fuzzy.String();
            Uri serviceName = fuzzy.Uri();
            byte[] initializationData = fuzzy.Array(fuzzy.Byte);
            Guid partitionId = Guid.NewGuid();
            long replicaId = fuzzy.Int64();
            return new StatefulServiceContext(nodeContext, activationContext, serviceTypeName, serviceName, initializationData, partitionId, replicaId);
        }

        public static StatelessServiceContext StatelessServiceContext(this IFuzz fuzzy)
        {
            NodeContext nodeContext = fuzzy.NodeContext();
            ICodePackageActivationContext activationContext = fuzzy.ICodePackageActivationContext();
            string serviceTypeName = fuzzy.String();
            Uri serviceName = fuzzy.Uri();
            byte[] initializationData = fuzzy.Array(fuzzy.Byte);
            Guid partitionId = Guid.NewGuid();
            long instanceId = fuzzy.Int64();
            return new StatelessServiceContext(nodeContext, activationContext, serviceTypeName, serviceName, initializationData, partitionId, instanceId);
        }

        public static Type Type(this IFuzz fuzzy)
        {
            var mock = new Mock<Type>();
            mock.SetupGet(_ => _.Name).Returns(fuzzy.String());
            mock.SetupGet(_ => _.FullName).Returns(fuzzy.String());
            int hashCode = fuzzy.Int32();
            mock.Setup(_ => _.GetHashCode()).Returns(hashCode);
            mock.Setup(_ => _.Equals(It.IsAny<object>())).Returns<object>(other => ReferenceEquals(mock.Object, other));
            return mock.Object;
        }

        public static Type Type(this IFuzz fuzzy, Type other)
        {
            Type result;
            do { result = fuzzy.Type(); } while (result == other);
            return result;
        }

        public static double Double(this IFuzz fuzzy, int minValue, int maxValue)
        {
            var integer = fuzzy.Int64().Minimum(minValue).Maximum(maxValue - 1);
            return integer + new Random().NextDouble();
        }
    }
}
