// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

#if NET472_OR_GREATER
using System;

using Autofac.Features.AttributeFilters;

using Microsoft.Extensions.DependencyInjection;

using Serilog;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    internal sealed class NetFrameworkTestService
    {
        internal readonly string Id;

        public NetFrameworkTestService(
            ILogger? logger,
            [FromKeyedServices(null)] ILogger? mediUnkeyedLogger,
            [KeyFilter(Constants.LoggerIdAutofac)] ILogger? autofacKeyedLogger
        )
        {
            Id = Guid.NewGuid().ToString();

            LoggerManuallyInitialized =
                Log.Logger
                    .ForContext<NetFrameworkTestService>()
                    .ForContext(Constants.TestServiceIdPropertyName, Id)
                    .ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdManuallyInitialized);

            Logger = logger?.ForContext(Constants.TestServiceIdPropertyName, Id);

            MediUnkeyedLogger = mediUnkeyedLogger?.ForContext(Constants.TestServiceIdPropertyName, Id);

            AutofacKeyedLogger = autofacKeyedLogger?.ForContext(Constants.TestServiceIdPropertyName, Id);
        }

        public ILogger? Logger { get; }

        public ILogger? MediUnkeyedLogger { get; }

        public ILogger? AutofacKeyedLogger { get; }

        public ILogger LoggerManuallyInitialized { get; }
    }
}
#endif
