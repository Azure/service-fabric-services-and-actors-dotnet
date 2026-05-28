// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.ServiceFabric.Services.Communication;
using Microsoft.ServiceFabric.Services.Remoting.FabricTransport.Runtime;
using Microsoft.ServiceFabric.Services.Remoting.V2.Messaging;
using Xunit;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.ExceptionConvertors;

public class CustomConvertorTest
{
    static readonly Runtime.ExceptionSerializer serializer = new([new CustomConvertorRuntime()], new FabricTransportRemotingListenerSettings { RemotingExceptionDepth = 3 });

    static readonly Client.ExceptionDeserializer deserializer = new([new CustomConvertorClient()]);

    [Fact]
    public static async Task KnownCustomExceptionSerializationTest()
    {
        CustomException exception = null;
        try
        {
            Throw();
        }
        catch (CustomException ex)
        {
            exception = ex;
        }

        List<ArraySegment<byte>> serializedData = serializer.SerializeRemoteException(exception);
        using var msgStream = new SegmentedReadMemoryStream(serializedData);

        Exception resultEx = null;
        try
        {
            await deserializer.DeserializeRemoteExceptionAndThrowAsync(msgStream);
        }
        catch (AggregateException ex)
        {
            resultEx = ex.InnerException;
        }

        Assert.True(resultEx != null);
        Assert.Equal(resultEx.GetType(), exception.GetType());
        Assert.Equal(resultEx.Message, exception.Message);
        Assert.Equal(resultEx.HResult, exception.HResult);

        var customResultEx = resultEx as CustomException;
        Assert.Equal(customResultEx.Field1, exception.Field1);
        Assert.Equal(customResultEx.Field2, exception.Field2);
    }

    static void Throw() => throw new CustomException("CustomEx", "CutomField1", "CustomField2");

    internal class CustomConvertorClient : Client.IExceptionConvertor
    {
        public bool TryConvertFromServiceException(ServiceException serviceException, out Exception actualException)
        {
            actualException = null;
            if (serviceException.ActualExceptionType == typeof(CustomException).FullName)
            {
                actualException = new CustomException(
                    serviceException.Message,
                    serviceException.ActualExceptionData["Field1"],
                    serviceException.ActualExceptionData["Field2"]);

                return true;
            }

            return false;
        }

        public bool TryConvertFromServiceException(ServiceException serviceException, Exception innerException, out Exception actualException) => throw new NotImplementedException();

        public bool TryConvertFromServiceException(ServiceException serviceException, Exception[] innerExceptions, out Exception actualException) => throw new NotImplementedException();
    }

    internal class CustomConvertorRuntime : Runtime.ExceptionConvertorBase
    {
        public override bool TryConvertToServiceException(Exception originalException, out ServiceException serviceException)
        {
            serviceException = null;
            if (originalException is CustomException customEx)
            {
                serviceException = new ServiceException(customEx.GetType().FullName, customEx.Message)
                {
                    ActualExceptionStackTrace = originalException.StackTrace,
                    ActualExceptionData = new Dictionary<string, string>()
                    {
                        { "Field1", customEx.Field1 },
                        { "Field2", customEx.Field2 },
                    }
                };

                return true;
            }

            return false;
        }
    }

    internal class CustomException(string message, string field1, string field2) : Exception(message)
    {
        public string Field1 { get; set; } = field1;
        public string Field2 { get; set; } = field2;
    }
}
