// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using Autofac;
using Autofac.Features.AttributeFilters;

using Serilog;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    internal sealed class DependencyModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder
                .RegisterType<TestService>()
                .AsSelf()
                .InstancePerDependency()
                .WithAttributeFiltering();

#if NET472_OR_GREATER
            builder
                .RegisterType<NetFrameworkTestService>()
                .AsSelf()
                .InstancePerDependency()
                .WithAttributeFiltering();
#endif

            builder
                .Register((context, parameter) => Log.Logger.ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdAutofac))
                .Keyed<ILogger>(Constants.LoggerIdAutofac)
                .SingleInstance();

            builder
                .Register((context, parameter) => Log.Logger.ForContext(Constants.LoggerIdPropertyName, Constants.LoggerIdMEDI))
                .Keyed<ILogger>(Constants.LoggerIdMEDI)
                .SingleInstance();
        }
    }
}
