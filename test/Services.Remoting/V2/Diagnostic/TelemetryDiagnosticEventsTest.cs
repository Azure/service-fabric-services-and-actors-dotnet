// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.

using System;
using Fuzzy;
using Inspector;
using Microsoft.ServiceFabric.Diagnostics.Metrics;
using Moq;
using Xunit;
using IClock = Microsoft.ServiceFabric.Diagnostics.IClock;

namespace Microsoft.ServiceFabric.Services.Remoting.V2.Diagnostic;

public class TelemetryDiagnosticEventsTest
{
    static readonly IFuzz fuzzy = new RandomFuzz(Environment.TickCount);

    readonly IDiagnosticEvents sut;

    readonly IClock clock = Mock.Of<IClock>();
    readonly IMeterProvider<TimeSpan> meterProvider = new Mock<IMeterProvider<TimeSpan>>() { DefaultValue = DefaultValue.Mock }.Object;

    protected TelemetryDiagnosticEventsTest() => sut = new TelemetryDiagnosticEvents(meterProvider, clock);

    public class Constructor : TelemetryDiagnosticEventsTest
    {
        [Fact]
        public void ThrowsOnNullClock()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new TelemetryDiagnosticEvents(meterProvider, null));
            Assert.Equal("clock", exception.ParamName);
        }

        [Fact]
        public void ThrowsOnNullMeterProvider()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new TelemetryDiagnosticEvents(null, clock));
            Assert.Equal("meterProvider", exception.ParamName);
        }

        [Fact]
        public void WithParametersCreatesMeters()
        {
            var mockMeterProvider = Mock.Get(meterProvider);

            mockMeterProvider.Verify(x => x.CreateMeter(It.Is<string>(x => x == "Services.Remoting"), It.Is<string>(x => x == "MessageHandler.RequestProcessingTime")), Times.Once);
            mockMeterProvider.Verify(x => x.CreateMeter(It.Is<string>(x => x == "Services.Remoting"), It.Is<string>(x => x == "MessageHandler.RequestDeserializationTime")), Times.Once);
            mockMeterProvider.Verify(x => x.CreateMeter(It.Is<string>(x => x == "Services.Remoting"), It.Is<string>(x => x == "MessageHandler.ResponseSerializationTime")), Times.Once);
        }
    }

    public class OnEvents : TelemetryDiagnosticEventsTest
    {
        readonly IMeter<TimeSpan> requestProcessingTime;
        readonly IMeter<TimeSpan> requestDeserializationTime;
        readonly IMeter<TimeSpan> responseSerializationTime;
        readonly DateTime endTime;
        readonly DateTime startTime;
        readonly double durationMilliseconds = fuzzy.Double(0, 5000);

        public OnEvents()
        {
            requestProcessingTime = sut.Field<IMeter<TimeSpan>>("requestProcessingTime").Value;
            requestDeserializationTime = sut.Field<IMeter<TimeSpan>>("requestDeserializationTime").Value;
            responseSerializationTime = sut.Field<IMeter<TimeSpan>>("responseSerializationTime").Value;

            startTime = DateTime.UtcNow;
            endTime = startTime.AddMilliseconds(durationMilliseconds);

            _ = Mock.Get(clock).Setup(x => x.UtcNow).Returns(endTime);
        }

        [Fact]
        public void OnBeginMethodsObserveNothing()
        {
            sut.OnRequestResponseBegin();
            sut.OnCreateTransportMessageBegin();
            sut.OnRemotingRequestBegin();

            Mock.Get(requestProcessingTime).Verify(x => x.Record(It.IsAny<TimeSpan>()), Times.Never);
            Mock.Get(requestDeserializationTime).Verify(x => x.Record(It.IsAny<TimeSpan>()), Times.Never);
            Mock.Get(responseSerializationTime).Verify(x => x.Record(It.IsAny<TimeSpan>()), Times.Never);
        }

        [Fact]
        public void OnRequestEndObserveRequestProcessingTime()
        {
            sut.OnRequestResponseEnd(startTime);

            Mock.Get(requestProcessingTime).Verify(x => x.Record(It.Is<TimeSpan>(ts => Math.Abs(ts.TotalMilliseconds - durationMilliseconds) < 0.0001)), Times.Once);
        }

        [Fact]
        public void OnRemotingRequestEndObserveRequestProcessingTime()
        {
            sut.OnRemotingRequestEnd(startTime);

            Mock.Get(requestDeserializationTime).Verify(x => x.Record(It.Is<TimeSpan>(ts => Math.Abs(ts.TotalMilliseconds - durationMilliseconds) < 0.0001)), Times.Once);
        }

        [Fact]
        public void OnCreateTransportEndObserveRequestProcessingTime()
        {
            sut.OnCreateTransportMessageEnd(startTime);

            Mock.Get(responseSerializationTime).Verify(x => x.Record(It.Is<TimeSpan>(ts => Math.Abs(ts.TotalMilliseconds - durationMilliseconds) < 0.0001)), Times.Once);
        }
    }

    public class Dispose : TelemetryDiagnosticEventsTest
    {
        readonly IMeter<TimeSpan> requestProcessingTime;
        readonly IMeter<TimeSpan> requestDeserializationTime;
        readonly IMeter<TimeSpan> responseSerializationTime;

        public Dispose()
        {
            requestProcessingTime = sut.Field<IMeter<TimeSpan>>("requestProcessingTime").Value;
            requestDeserializationTime = sut.Field<IMeter<TimeSpan>>("requestDeserializationTime").Value;
            responseSerializationTime = sut.Field<IMeter<TimeSpan>>("responseSerializationTime").Value;
        }

        [Fact]
        public void DisposesAllMeters()
        {
            sut.Dispose();

            Mock.Get(requestProcessingTime).Verify(m => m.Dispose(), Times.Once);
            Mock.Get(requestDeserializationTime).Verify(m => m.Dispose(), Times.Once);
            Mock.Get(responseSerializationTime).Verify(m => m.Dispose(), Times.Once);
        }
    }
}
