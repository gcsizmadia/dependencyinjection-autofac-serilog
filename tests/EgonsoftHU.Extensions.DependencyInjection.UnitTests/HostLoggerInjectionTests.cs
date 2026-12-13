// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using System;
using System.Threading.Tasks;

using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Serilog;
using Serilog.Events;

using Xunit;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    public sealed class HostLoggerInjectionTests : IAsyncLifetime
    {
        private IHost? host;

        public async Task InitializeAsync()
        {
            var sink = new TestLogEventSink();

            var loggerConfiguration = new LoggerConfiguration();

            Log.Logger =
                loggerConfiguration
                    .MinimumLevel.Information()
                    .MinimumLevel.Override(nameof(Microsoft), LogEventLevel.Error)
                    .WriteTo.Sink(sink)
                    .Enrich.WithProperty(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalBootstrap)
                    .CreateBootstrapLogger();

            ILogger bootstrapLogger = Log.Logger.ForContext<HostLoggerInjectionTests>();

            IHostBuilder builder = Host.CreateDefaultBuilder();

            builder.ConfigureServices(
                services =>
                {
                    services.AddSingleton(sink);
                    services.AddKeyedSingleton(Constants.LoggerIdGlobalBootstrap, bootstrapLogger);
                }
            );

            builder
                .UseSerilog(
                    (hostBuilderContext, loggerConfiguration) =>
                    {
                        loggerConfiguration
                            .MinimumLevel.Information()
                            .MinimumLevel.Override(nameof(Microsoft), LogEventLevel.Error)
                            .WriteTo.Sink(sink)
                            .Enrich.WithProperty(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalHost);
                    },
                    preserveStaticLogger: true
                )
                .UseServiceProviderFactory(
                    new AutofacServiceProviderFactory(
                        containerBuilder =>
                        {
                            containerBuilder.RegisterModule<SerilogAutofacDependencyModule>();
                            containerBuilder.RegisterModule<DependencyModule>();
                        }
                    )
                );

            host = builder.Build();

            await host.StartAsync();
        }

        public async Task DisposeAsync()
        {
            if (host is null)
            {
                return;
            }

            await host.StopAsync();
            await host.WaitForShutdownAsync();
        }

        [Fact]
        public void AllResolvedILoggerShouldHaveCorrectSourceContext()
        {
            if (host is null)
            {
                Assert.NotNull(host);
            }

            // Arrange
            TestLogEventSink sink = host.Services.GetRequiredService<TestLogEventSink>();
            TestService testService = host.Services.GetRequiredService<TestService>();
            ILogger bootstrapLogger = host.Services.GetRequiredKeyedService<ILogger>(Constants.LoggerIdGlobalBootstrap);
            string expectedBootstrapSourceContext = typeof(HostLoggerInjectionTests).FullName!;
            string expectedNonKeyedSourceContext = typeof(TestService).FullName!;
            string expectedKeyedSourceContext = String.Empty;

            // Act
            bootstrapLogger.Information(String.Empty);
            testService.Logger?.Information(String.Empty);
            testService.LoggerManuallyInitialized.Information(String.Empty);
            testService.MediUnkeyedLogger?.Information(String.Empty);
            testService.MediKeyedLogger?.Information(String.Empty);
            testService.AutofacKeyedLogger?.Information(String.Empty);

            // Assert
            Assert.Equal(6, sink.SourceContexts.Count);

            Assert.Collection(
                sink.SourceContexts,
                actualSourceContext => Assert.Equal(expectedBootstrapSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedNonKeyedSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedNonKeyedSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedNonKeyedSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedKeyedSourceContext, actualSourceContext),
                actualSourceContext => Assert.Equal(expectedKeyedSourceContext, actualSourceContext)
            );
        }

        [Fact]
        public void AllResolvedILoggerShouldHaveCorrectLoggerId()
        {
            if (host is null)
            {
                Assert.NotNull(host);
            }

            // Arrange
            TestLogEventSink sink = host.Services.GetRequiredService<TestLogEventSink>();
            TestService testService = host.Services.GetRequiredService<TestService>();
            ILogger bootstrapLogger = host.Services.GetRequiredKeyedService<ILogger>(Constants.LoggerIdGlobalBootstrap);

            // Act
            bootstrapLogger.Information(String.Empty);
            testService.Logger?.Information(String.Empty);
            testService.LoggerManuallyInitialized.Information(String.Empty);
            testService.MediUnkeyedLogger?.Information(String.Empty);
            testService.MediKeyedLogger?.Information(String.Empty);
            testService.AutofacKeyedLogger?.Information(String.Empty);

            // Assert
            Assert.Equal(6, sink.SourceContexts.Count);

            Assert.Collection(
                sink.LoggerIds,
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalBootstrap, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalHost, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalHost, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdGlobalHost, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdMEDI, actualLoggerId),
                actualLoggerId => Assert.Equal(Constants.LoggerIdAutofac, actualLoggerId)
            );
        }

        [Fact]
        public void DirectlyResolvedILogger()
        {
            if (host is null)
            {
                Assert.NotNull(host);
            }

            // Arrange
            TestLogEventSink sink = host.Services.GetRequiredService<TestLogEventSink>();
            ILogger logger = host.Services.GetRequiredService<ILogger>();
            string expectedSourceContext = String.Empty;
            string expectedLoggerId = Constants.LoggerIdGlobalHost;

            // Act
            logger.Information(String.Empty);

            // Assert
            Assert.Single(sink.SourceContexts, expectedSourceContext);
            Assert.Single(sink.LoggerIds, expectedLoggerId);
        }
    }
}
