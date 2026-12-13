// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

#if NET472_OR_GREATER
using System;

using Autofac;

using Serilog;
using Serilog.Events;

using Xunit;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    public sealed class NetFrameworkLoggerInjectionTests : IDisposable
    {
        private readonly IContainer container;

        private bool isDisposed;

        public NetFrameworkLoggerInjectionTests()
        {
            var sink = new TestLogEventSink();

            var loggerConfiguration = new LoggerConfiguration();

            Log.Logger =
                loggerConfiguration
                    .MinimumLevel.Information()
                    .MinimumLevel.Override(nameof(Microsoft), LogEventLevel.Error)
                    .WriteTo.Sink(sink)
                    .Enrich.WithProperty(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalBootstrap)
                    .CreateLogger();

            ILogger bootstrapLogger = Log.Logger.ForContext<NetFrameworkLoggerInjectionTests>();

            var builder = new ContainerBuilder();

            builder.RegisterModule<SerilogAutofacDependencyModule>();
            builder.RegisterModule<DependencyModule>();
            builder.RegisterInstance(sink).SingleInstance();
            builder.RegisterInstance(bootstrapLogger).Keyed<ILogger>(Constants.LoggerIdGlobalBootstrap);

            container = builder.Build();
        }

        [Fact]
        public void AllResolvedILoggerShouldHaveCorrectSourceContext()
        {
            // Arrange
            using ILifetimeScope scope = container.BeginLifetimeScope();

            TestLogEventSink sink = scope.Resolve<TestLogEventSink>();
            NetFrameworkTestService testService = scope.Resolve<NetFrameworkTestService>();
            ILogger bootstrapLogger = scope.ResolveKeyed<ILogger>(Constants.LoggerIdGlobalBootstrap);
            string expectedBootstrapSourceContext = typeof(NetFrameworkLoggerInjectionTests).FullName!;
            string expectedNonKeyedSourceContext = typeof(NetFrameworkTestService).FullName!;
            string expectedKeyedSourceContext = String.Empty;

            // Act
            bootstrapLogger.Information(String.Empty);
            testService.Logger?.Information(String.Empty);
            testService.LoggerManuallyInitialized.Information(String.Empty);
            testService.MediUnkeyedLogger?.Information(String.Empty);
            testService.AutofacKeyedLogger?.Information(String.Empty);

            // Assert
            Assert.Equal(5, sink.SourceContexts.Count);

            Assert.Collection(
                sink.SourceContexts,
                actualSourceContext => Assert.Equal(expectedBootstrapSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedNonKeyedSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedNonKeyedSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedNonKeyedSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedKeyedSourceContext, actualSourceContext)
            );
        }

        [Fact]
        public void AllResolvedILoggerShouldHaveCorrectLoggerId()
        {
            // Arrange
            using ILifetimeScope scope = container.BeginLifetimeScope();

            TestLogEventSink sink = scope.Resolve<TestLogEventSink>();
            NetFrameworkTestService testService = scope.Resolve<NetFrameworkTestService>();
            ILogger bootstrapLogger = scope.ResolveKeyed<ILogger>(Constants.LoggerIdGlobalBootstrap);

            // Act
            bootstrapLogger.Information(String.Empty);
            testService.Logger?.Information(String.Empty);
            testService.LoggerManuallyInitialized.Information(String.Empty);
            testService.MediUnkeyedLogger?.Information(String.Empty);
            testService.AutofacKeyedLogger?.Information(String.Empty);

            // Assert
            Assert.Equal(5, sink.SourceContexts.Count);

            Assert.Collection(
                sink.LoggerIds,
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalBootstrap, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalBootstrap, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalHost, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalBootstrap, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdAutofac, actualLoggerId)
            );
        }

        [Fact]
        public void NoDirectlyResolvedILogger()
        {
            // Arrange
            using ILifetimeScope scope = container.BeginLifetimeScope();

            // Act
            ILogger? logger = scope.ResolveOptional<ILogger>();

            // Assert
            Assert.Null(logger);
        }

        [Fact]
        public void WhenRegisteredDirectlyResolvedILogger()
        {
            // Arrange
            using ILifetimeScope scope =
                container.BeginLifetimeScope(
                    builder =>
                        builder
                            .RegisterInstance(Log.Logger)
                            .As<ILogger>()
                            .SingleInstance()
                );

            // Act
            ILogger? logger = scope.ResolveOptional<ILogger>();

            // Assert
            Assert.NotNull(logger);
        }

        private void Dispose(bool isDisposing)
        {
            if (isDisposed)
            {
                return;
            }

            if (isDisposing)
            {
                container.Dispose();
            }

            isDisposed = true;
        }

        public void Dispose()
        {
            Dispose(isDisposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
#endif
