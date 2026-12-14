// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using System;

using Autofac.Features.AttributeFilters;

using Microsoft.Extensions.DependencyInjection;

using Serilog;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    internal sealed class TestService
    {
        internal readonly string Id;

        public TestService(
            ILogger? logger,
            [FromKeyedServices(null)] ILogger? mediUnkeyedLogger,
            [FromKeyedServices(Constants.LoggerIdMEDI)] ILogger? mediKeyedLogger,
            [KeyFilter(Constants.LoggerIdAutofac)] ILogger? autofacKeyedLogger
        )
        {
            Id = Guid.NewGuid().ToString();

            LoggerManuallyInitialized =
                Log.Logger
                    .ForContext<TestService>()
                    .ForContext(Constants.TestServiceIdPropertyName, Id)
                    .ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdManuallyInitialized);

            Logger =
                logger
                    ?.ForContext(Constants.TestServiceIdPropertyName, Id)
                    .ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalHost);

            MediUnkeyedLogger =
                mediUnkeyedLogger
                    ?.ForContext(Constants.TestServiceIdPropertyName, Id)
                    .ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdGlobalHost);

            MediKeyedLogger = mediKeyedLogger?.ForContext(Constants.TestServiceIdPropertyName, Id);

            AutofacKeyedLogger = autofacKeyedLogger?.ForContext(Constants.TestServiceIdPropertyName, Id);
        }

        public ILogger? Logger { get; }

        public ILogger? MediUnkeyedLogger { get; }

        public ILogger? MediKeyedLogger { get; }

        public ILogger? AutofacKeyedLogger { get; }

        public ILogger LoggerManuallyInitialized { get; }
    }
}
