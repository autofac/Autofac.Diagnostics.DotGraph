// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core;
using Autofac.Core.Resolving;
using Autofac.Core.Resolving.Pipeline;

namespace Autofac.Diagnostics.DotGraph.Test;

public class DotDiagnosticTracerTests
{
    [Fact]
    public void OnOperationStart_AddsOperation()
    {
        var tracer = new TestTracer();
        tracer.TestWrite(DiagnosticEventKeys.OperationStart, new OperationStartDiagnosticData(MockResolveOperation(), MockResolveRequest()));
        Assert.Equal(1, tracer.OperationsInProgress);
    }

    [Fact]
    public void OnOperationStart_NoDataSkipsOperation()
    {
        var tracer = new TestTracer();
        tracer.TestWrite(DiagnosticEventKeys.OperationStart, null);
        Assert.Equal(0, tracer.OperationsInProgress);
    }

    [Fact]
    public void OnOperationSuccess_CompletesOperation()
    {
        var tracer = new TestTracer();
        var called = false;
        tracer.OperationCompleted += (sender, args) =>
        {
            called = true;
        };
        var op = MockResolveOperation();
        tracer.TestWrite(DiagnosticEventKeys.OperationStart, new OperationStartDiagnosticData(op, MockResolveRequest()));
        tracer.TestWrite(DiagnosticEventKeys.OperationSuccess, new OperationSuccessDiagnosticData(op, "instance"));
        Assert.Equal(0, tracer.OperationsInProgress);
        Assert.True(called);
    }

    [Fact]
    public void OnOperationSuccess_NoDataSkipsOperation()
    {
        var tracer = new TestTracer();
        var op = MockResolveOperation();
        var called = false;
        tracer.OperationCompleted += (sender, args) =>
        {
            called = true;
        };

        tracer.TestWrite(DiagnosticEventKeys.OperationStart, new OperationStartDiagnosticData(op, MockResolveRequest()));
        tracer.TestWrite(DiagnosticEventKeys.OperationSuccess, null);
        Assert.Equal(1, tracer.OperationsInProgress);
        Assert.False(called);
    }

    [Fact]
    public void OnOperationFailure_CompletesOperation()
    {
        var tracer = new TestTracer();
        var called = false;
        tracer.OperationCompleted += (sender, args) =>
        {
            called = true;
        };
        var op = MockResolveOperation();
        tracer.TestWrite(DiagnosticEventKeys.OperationStart, new OperationStartDiagnosticData(op, MockResolveRequest()));
        tracer.TestWrite(DiagnosticEventKeys.OperationFailure, new OperationFailureDiagnosticData(op, new DivideByZeroException()));
        Assert.Equal(0, tracer.OperationsInProgress);
        Assert.True(called);
    }

    [Fact]
    public void OnOperationFailure_NoDataSkipsOperation()
    {
        var tracer = new TestTracer();
        var op = MockResolveOperation();
        var called = false;
        tracer.OperationCompleted += (sender, args) =>
        {
            called = true;
        };

        tracer.TestWrite(DiagnosticEventKeys.OperationStart, new OperationStartDiagnosticData(op, MockResolveRequest()));
        tracer.TestWrite(DiagnosticEventKeys.OperationFailure, null);
        Assert.Equal(1, tracer.OperationsInProgress);
        Assert.False(called);
    }

    [Fact]
    public void OnRequestStart_NoOperation()
    {
        var tracer = new TestTracer();
        tracer.TestWrite(DiagnosticEventKeys.RequestStart, new RequestDiagnosticData(MockResolveOperation(), MockResolveRequestContext()));
        Assert.Equal(0, tracer.OperationsInProgress);
    }

    [Fact]
    public void OnRequestSuccess_NoStartOperation()
    {
        var tracer = new TestTracer();
        var op = MockResolveOperation();
        tracer.TestWrite(DiagnosticEventKeys.OperationStart, new OperationStartDiagnosticData(op, MockResolveRequest()));

        // Should have a request start before ending, but make sure we don't
        // explode if something weird happens.
        var exception = Record.Exception(() => tracer.TestWrite(DiagnosticEventKeys.RequestSuccess, new RequestDiagnosticData(op, MockResolveRequestContext())));
        Assert.Null(exception);
    }

    [Fact]
    public void OnRequestFailure_NoStartOperation()
    {
        var tracer = new TestTracer();
        var op = MockResolveOperation();
        tracer.TestWrite(DiagnosticEventKeys.OperationStart, new OperationStartDiagnosticData(op, MockResolveRequest()));

        // Should have a request start before ending, but make sure we don't
        // explode if something weird happens.
        var exception = Record.Exception(() => tracer.TestWrite(DiagnosticEventKeys.RequestFailure, new RequestFailureDiagnosticData(op, MockResolveRequestContext(), new DivideByZeroException())));
        Assert.Null(exception);
    }

    private static IResolveOperation MockResolveOperation()
    {
        return Substitute.For<IResolveOperation>();
    }

    private static ResolveRequest MockResolveRequest()
    {
        return new ResolveRequest(
            new TypedService(typeof(string)),
            new ServiceRegistration(Substitute.For<IResolvePipeline>(), Substitute.For<IComponentRegistration>()),
            Enumerable.Empty<Parameter>());
    }

    private static ResolveRequestContext MockResolveRequestContext()
    {
        var service = new TypedService(typeof(string));
        var activator = Substitute.For<IInstanceActivator>();
        activator.LimitType.Returns(typeof(string));
        var registration = Substitute.For<IComponentRegistration>();
        registration.Activator.Returns(activator);
        var context = Substitute.For<ResolveRequestContext>();
        context.Service.Returns(service);
        context.Registration.Returns(registration);
        return context;
    }

    private class TestTracer : DotDiagnosticTracer
    {
        public void TestWrite(string diagnosticName, object? data)
        {
            Write(diagnosticName, data);
        }
    }
}
