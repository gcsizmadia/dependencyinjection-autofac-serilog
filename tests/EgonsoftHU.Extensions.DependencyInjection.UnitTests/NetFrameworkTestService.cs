// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using Autofac.Features.AttributeFilters;

using Microsoft.Extensions.DependencyInjection;

using Serilog;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    internal sealed class NetFrameworkTestService
    {
        public NetFrameworkTestService(
            ILogger? logger,
            [FromKeyedServices(null)] ILogger? mediUnkeyedLogger,
            [KeyFilter(Constants.LoggerIdAutofac)] ILogger? autofacKeyedLogger
        )
        {
            Logger = logger;
            MediUnkeyedLogger = mediUnkeyedLogger;
            AutofacKeyedLogger = autofacKeyedLogger;
        }

        public ILogger? Logger { get; }

        public ILogger? MediUnkeyedLogger { get; }

        public ILogger? AutofacKeyedLogger { get; }

        public ILogger LoggerManuallyInitialized { get; } =
            Log.Logger
                .ForContext<NetFrameworkTestService>()
                .ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalHost);
    }
}
