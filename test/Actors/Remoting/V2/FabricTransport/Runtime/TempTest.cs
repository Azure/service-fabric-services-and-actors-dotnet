using System;
using Xunit;
using Microsoft.ServiceFabric.Actors.Remoting.V2.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Runtime;
using Moq;
using System.Collections.Generic;

namespace Microsoft.ServiceFabric.Actors.Tests.Remoting.V2.Runtime
{
    public class TempTest
    {
        [Fact]
        public void TestThrows()
        {
            Assert.Throws<ArgumentNullException>(() => { var _ = new FabricTransportActorServiceRemotingListener(null, listenerSettings: null, null); });
        }
    }
}
