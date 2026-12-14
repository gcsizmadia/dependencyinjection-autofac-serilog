// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using System;
using System.Diagnostics.CodeAnalysis;

using Serilog;
using Serilog.Events;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    public class LoggingFixture : IDisposable
    {
        private bool isDisposed;

        public LoggingFixture()
        {
            Sink = new();

            Log.Logger =
                new LoggerConfiguration()
                    .MinimumLevel.Information()
                    .MinimumLevel.Override(nameof(Microsoft), LogEventLevel.Error)
                    .WriteTo.Sink(Sink)
                    .Enrich.WithProperty(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalBootstrap)
                    .CreateBootstrapLogger();
        }

        public TestLogEventSink Sink { get; private set; }

        [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "<Pending>")]
        [SuppressMessage("SonarQube", "S2325", Justification = "<Pending>")]
        public ILogger Logger => Log.Logger;

        protected virtual void Dispose(bool isDisposing)
        {
            if (!isDisposed)
            {
                if (isDisposing)
                {
                    Sink.Clear();
                    Log.CloseAndFlush();
                }

                isDisposed = true;
            }
        }

        public void Dispose()
        {
            Dispose(isDisposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
