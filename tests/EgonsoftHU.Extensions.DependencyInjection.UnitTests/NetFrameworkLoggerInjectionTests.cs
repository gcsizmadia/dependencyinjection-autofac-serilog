// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

#if NET472_OR_GREATER
using System;
using System.Collections.Generic;

using Autofac;

using Serilog;

using Xunit;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    [Collection(nameof(LoggingCollectionFixture))]
    public sealed class NetFrameworkLoggerInjectionTests : IDisposable
    {
        private readonly LoggingFixture fixture;

        private readonly IContainer container;

        private bool isDisposed;

        public NetFrameworkLoggerInjectionTests(LoggingFixture fixture)
        {
            this.fixture = fixture;

            ILogger bootstrapLogger = Log.Logger.ForContext<NetFrameworkLoggerInjectionTests>();

            var builder = new ContainerBuilder();

            builder.RegisterModule<SerilogAutofacDependencyModule>();
            builder.RegisterModule<DependencyModule>();
            builder.RegisterInstance(bootstrapLogger).Keyed<ILogger>(Constants.LoggerIdGlobalBootstrap);

            container = builder.Build();
        }

        [Fact]
        public void AllResolvedILoggerShouldHaveCorrectSourceContext()
        {
            // Arrange
            using ILifetimeScope scope = container.BeginLifetimeScope();

            TestLogEventSink sink = fixture.Sink;
            NetFrameworkTestService testService = scope.Resolve<NetFrameworkTestService>();
            ILogger bootstrapLogger = scope.ResolveKeyed<ILogger>(Constants.LoggerIdGlobalBootstrap);
            string expectedBootstrapSourceContext = typeof(NetFrameworkLoggerInjectionTests).FullName!;
            string expectedNonKeyedSourceContext = typeof(NetFrameworkTestService).FullName!;
            string expectedKeyedSourceContext = String.Empty;

            // Act
            bootstrapLogger.ForContext(Constants.TestServiceIdPropertyName, testService.Id).Information(Guid.NewGuid().ToString());
            testService.LoggerManuallyInitialized.Information(Guid.NewGuid().ToString());
            testService.Logger?.Information(Guid.NewGuid().ToString());
            testService.MediUnkeyedLogger?.Information(Guid.NewGuid().ToString());
            testService.AutofacKeyedLogger?.Information(Guid.NewGuid().ToString());

            // Assert
            Assert.Contains(testService.Id, sink.Events.Keys);

            KeyValuePair<string, List<TestLogEventInfo>> kvp = Assert.Single(sink.Events, kvp => kvp.Key == testService.Id);

            Assert.Equal(5, kvp.Value.Count);

            Assert.Collection(
                kvp.Value,
                logEvent => Assert.Equal(expectedBootstrapSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedNonKeyedSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedNonKeyedSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedNonKeyedSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedKeyedSourceContext, logEvent.SourceContext)
            );
        }

        [Fact]
        public void AllResolvedILoggerShouldHaveCorrectLoggerId()
        {
            // Arrange
            using ILifetimeScope scope = container.BeginLifetimeScope();

            TestLogEventSink sink = fixture.Sink;
            NetFrameworkTestService testService = scope.Resolve<NetFrameworkTestService>();
            ILogger bootstrapLogger = scope.ResolveKeyed<ILogger>(Constants.LoggerIdGlobalBootstrap);

            // Act
            bootstrapLogger.ForContext(Constants.TestServiceIdPropertyName, testService.Id).Information(String.Empty);
            testService.LoggerManuallyInitialized.Information(String.Empty);
            testService.Logger?.Information(String.Empty);
            testService.MediUnkeyedLogger?.Information(String.Empty);
            testService.AutofacKeyedLogger?.Information(String.Empty);

            // Assert
            Assert.Contains(testService.Id, sink.Events.Keys);

            KeyValuePair<string, List<TestLogEventInfo>> kvp = Assert.Single(sink.Events, kvp => kvp.Key == testService.Id);

            Assert.Equal(5, kvp.Value.Count);

            Assert.Collection(
                kvp.Value,
                logEvent => Assert.Equal(Constants.LoggerIdGlobalBootstrap, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdManuallyInitialized, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdGlobalBootstrap, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdGlobalBootstrap, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdAutofac, logEvent.LoggerId)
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
                            .RegisterInstance(fixture.Logger)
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
