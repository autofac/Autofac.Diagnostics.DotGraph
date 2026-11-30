// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core;

namespace Autofac.Diagnostics.DotGraph.Specification.Test;

public class DiagnosticTracingTests
{
    private interface IService
    {
    }

    [SuppressMessage("CA1812", "CA1812", Justification = "Instantiated via reflection.")]
    private class Decorator : IService
    {
        public Decorator(IService decorated)
        {
            Decorated = decorated;
        }

        public IService Decorated
        {
            get;
        }
    }

    [SuppressMessage("CA1812", "CA1812", Justification = "Instantiated via reflection.")]
    private class Implementor : IService
    {
    }

    [Fact]
    public void DiagnosticTracerRaisesEventsOnSuccess()
    {
        var containerBuilder = new ContainerBuilder();
        containerBuilder.Register(ctxt => "Hello");
        var container = containerBuilder.Build();

        var tracer = new DotDiagnosticTracer();
        container.SubscribeToDiagnostics(tracer);
        string? lastOpResult = null;
        tracer.OperationCompleted += (sender, args) =>
        {
            Assert.Same(tracer, sender);
            lastOpResult = args.TraceContent;
        };

        container.Resolve<string>();

        Assert.NotNull(lastOpResult);
        Assert.Contains("λ:string", lastOpResult, StringComparison.Ordinal);
        Assert.StartsWith("digraph G {", lastOpResult, StringComparison.Ordinal);
        Assert.EndsWith("}", lastOpResult.Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public void DiagnosticTracerRaisesEventsOnError()
    {
        var containerBuilder = new ContainerBuilder();
        containerBuilder.Register<string>(ctxt => throw new InvalidOperationException());
        var container = containerBuilder.Build();

        var tracer = new DotDiagnosticTracer();
        container.SubscribeToDiagnostics(tracer);
        string? lastOpResult = null;
        tracer.OperationCompleted += (sender, args) =>
        {
            Assert.Same(tracer, sender);
            lastOpResult = args.TraceContent;
        };

        Assert.Throws<DependencyResolutionException>(() => container.Resolve<string>());
        Assert.NotNull(lastOpResult);
        Assert.Contains(nameof(InvalidOperationException), lastOpResult, StringComparison.Ordinal);
        Assert.StartsWith("digraph G {", lastOpResult, StringComparison.Ordinal);
        Assert.EndsWith("}", lastOpResult.Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public void DiagnosticTracerHandlesDecorators()
    {
        var containerBuilder = new ContainerBuilder();
        containerBuilder.RegisterType<Implementor>().As<IService>();
        containerBuilder.RegisterDecorator<Decorator, IService>();
        var container = containerBuilder.Build();

        var tracer = new DotDiagnosticTracer();
        container.SubscribeToDiagnostics(tracer);
        string? lastOpResult = null;
        tracer.OperationCompleted += (sender, args) =>
        {
            Assert.Same(tracer, sender);
            lastOpResult = args.TraceContent;
        };

        container.Resolve<IService>();

        Assert.Contains("Decorator", lastOpResult, StringComparison.Ordinal);
    }

    [Fact]
    public void DiagnosticTracerDoesNotLeakMemory()
    {
        var containerBuilder = new ContainerBuilder();
        containerBuilder.RegisterType<Implementor>().As<IService>();
        containerBuilder.RegisterDecorator<Decorator, IService>();
        var container = containerBuilder.Build();

        var tracer = new DotDiagnosticTracer();
        container.SubscribeToDiagnostics(tracer);
        container.Resolve<IService>();

        // The dictionary of tracked operations and
        // graphs should be empty.
        Assert.Equal(0, tracer.OperationsInProgress);
    }
}
