// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using Autofac.Features.AttributeFilters;

using Microsoft.Extensions.DependencyInjection;

using Serilog;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    internal sealed class TestService
    {
        public TestService(
            ILogger? logger,
            [FromKeyedServices(null)] ILogger? mediUnkeyedLogger,
            [FromKeyedServices(Constants.LoggerIdMEDI)] ILogger? mediKeyedLogger,
            [KeyFilter(Constants.LoggerIdAutofac)] ILogger? autofacKeyedLogger
        )
        {
            Logger = logger;
            MediUnkeyedLogger = mediUnkeyedLogger;
            MediKeyedLogger = mediKeyedLogger;
            AutofacKeyedLogger = autofacKeyedLogger;
        }

        public ILogger? Logger { get; }

        public ILogger? MediUnkeyedLogger { get; }

        public ILogger? MediKeyedLogger { get; }

        public ILogger? AutofacKeyedLogger { get; }

        public ILogger LoggerManuallyInitialized { get; } =
            Log.Logger
                .ForContext<TestService>()
                .ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalHost);
    }
}
