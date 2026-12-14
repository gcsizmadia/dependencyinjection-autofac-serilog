// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using System;
using System.Collections.Generic;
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
    [Collection(nameof(LoggingCollectionFixture))]
    public sealed class HostLoggerInjectionTests : IAsyncLifetime
    {
        private IHost? host;

        private readonly LoggingFixture fixture;

        public HostLoggerInjectionTests(LoggingFixture fixture)
        {
            this.fixture = fixture;
        }

        public async ValueTask InitializeAsync()
        {
            ILogger bootstrapLogger = fixture.Logger.ForContext<HostLoggerInjectionTests>();

            IHostBuilder builder = Host.CreateDefaultBuilder();

            builder
                .UseSerilog(
                    (hostBuilderContext, loggerConfiguration) =>
                    {
                        loggerConfiguration
                            .MinimumLevel.Information()
                            .MinimumLevel.Override(nameof(Microsoft), LogEventLevel.Error)
                            .WriteTo.Sink(fixture.Sink)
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

                            containerBuilder
                                .RegisterInstance(bootstrapLogger)
                                .Keyed<ILogger>(Constants.LoggerIdGlobalBootstrap)
                                .SingleInstance();
                        }
                    )
                );

            host = builder.Build();

            await host.StartAsync();
        }

        public async ValueTask DisposeAsync()
        {
            if (host is null)
            {
                return;
            }

            await host.StopAsync();
            await host.WaitForShutdownAsync();
            host.Dispose();
        }

        [Fact]
        public void AllResolvedILoggerShouldHaveCorrectSourceContext()
        {
            if (host is null)
            {
                Assert.NotNull(host);
            }

            // Arrange
            TestLogEventSink sink = fixture.Sink;
            TestService testService = host.Services.GetRequiredService<TestService>();
            ILogger bootstrapLogger = host.Services.GetRequiredKeyedService<ILogger>(Constants.LoggerIdGlobalBootstrap);
            string expectedBootstrapSourceContext = typeof(HostLoggerInjectionTests).FullName!;
            string expectedNonKeyedSourceContext = typeof(TestService).FullName!;
            string expectedKeyedSourceContext = String.Empty;

            // Act
            bootstrapLogger.ForContext(Constants.TestServiceIdPropertyName, testService.Id).Information(String.Empty);
            testService.Logger?.Information(String.Empty);
            testService.LoggerManuallyInitialized.Information(String.Empty);
            testService.MediUnkeyedLogger?.Information(String.Empty);
            testService.MediKeyedLogger?.Information(String.Empty);
            testService.AutofacKeyedLogger?.Information(String.Empty);

            // Assert
            Assert.Contains(testService.Id, sink.Events.Keys);

            KeyValuePair<string, List<TestLogEventInfo>> kvp = Assert.Single(sink.Events, kvp => kvp.Key == testService.Id);

            Assert.Equal(6, kvp.Value.Count);

            Assert.Collection(
                kvp.Value,
                logEvent => Assert.Equal(expectedBootstrapSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedNonKeyedSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedNonKeyedSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedNonKeyedSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedKeyedSourceContext, logEvent.SourceContext),
                logEvent => Assert.Equal(expectedKeyedSourceContext, logEvent.SourceContext)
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
            TestLogEventSink sink = fixture.Sink;
            TestService testService = host.Services.GetRequiredService<TestService>();
            ILogger bootstrapLogger = host.Services.GetRequiredKeyedService<ILogger>(Constants.LoggerIdGlobalBootstrap);

            // Act
            bootstrapLogger.ForContext(Constants.TestServiceIdPropertyName, testService.Id).Information(Guid.NewGuid().ToString());
            testService.LoggerManuallyInitialized.Information(Guid.NewGuid().ToString());
            testService.Logger?.Information(Guid.NewGuid().ToString());
            testService.MediUnkeyedLogger?.Information(Guid.NewGuid().ToString());
            testService.MediKeyedLogger?.Information(Guid.NewGuid().ToString());
            testService.AutofacKeyedLogger?.Information(Guid.NewGuid().ToString());

            // Assert
            Assert.Contains(testService.Id, sink.Events.Keys);

            KeyValuePair<string, List<TestLogEventInfo>> kvp = Assert.Single(sink.Events, kvp => kvp.Key == testService.Id);

            Assert.Equal(6, kvp.Value.Count);

            Assert.Collection(
                kvp.Value,
                logEvent => Assert.Equal(Constants.LoggerIdGlobalBootstrap, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdManuallyInitialized, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdGlobalHost, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdGlobalHost, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdMEDI, logEvent.LoggerId),
                logEvent => Assert.Equal(Constants.LoggerIdAutofac, logEvent.LoggerId)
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
            TestLogEventSink sink = fixture.Sink;
            ILogger logger = host.Services.GetRequiredService<ILogger>();
            string expectedSourceContext = String.Empty;
            string expectedLoggerId = Constants.LoggerIdGlobalHost;
            string testCaseId = Guid.NewGuid().ToString();

            // Act
            logger.ForContext(Constants.TestServiceIdPropertyName, testCaseId).Information(Guid.NewGuid().ToString());

            // Assert
            Assert.Contains(testCaseId, sink.Events.Keys);

            KeyValuePair<string, List<TestLogEventInfo>> kvp = Assert.Single(sink.Events, kvp => kvp.Key == testCaseId);

            Assert.Single(kvp.Value);
            Assert.Single(kvp.Value, new TestLogEventInfo(expectedSourceContext, expectedLoggerId, testCaseId));
        }
    }
}
