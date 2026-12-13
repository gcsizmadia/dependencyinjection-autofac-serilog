// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using System;
using System.Collections.Generic;
using System.Reflection;

using Autofac;
using Autofac.Core;
using Autofac.Core.Registration;
using Autofac.Core.Resolving.Pipeline;
using Autofac.Features.AttributeFilters;

using Microsoft.Extensions.DependencyInjection;

using Serilog;

using Module = Autofac.Module;

namespace EgonsoftHU.Extensions.DependencyInjection
{
    /// <summary>
    /// A dependency module (derived from <see cref="Module"/>) that enables injecting
    /// a contextual logger (<see cref="ILogger"/>) using <see cref="ILogger.ForContext(Type)"/>.
    /// </summary>
    /// <remarks>
    /// This will only resolve an <see cref="ILogger"/> instance if the parameter:
    /// <list type="bullet">
    /// <item>has no <see cref="KeyFilterAttribute"/> applied, and</item>
    /// <item>has either no <see cref="FromKeyedServicesAttribute"/> applied or <see cref="FromKeyedServicesAttribute.Key"/> is <see langword="null"/></item>
    /// </list>
    /// </remarks>
    public class SerilogAutofacDependencyModule : Module
    {
        private static readonly ResolvedParameter NonKeyedLoggerParameter =
            new(
                (parameter, context) =>
                {
                    return
                        typeof(ILogger) == parameter.ParameterType
                        &&
                        parameter.GetCustomAttribute<KeyFilterAttribute>() is null
                        &&
                        parameter.GetCustomAttribute<FromKeyedServicesAttribute>()?.Key is null;
                },
                (parameter, context) =>
                {
                    const string SourceContextPropertyName = "SourceContext";
                    const string UnknownSourceContext = "<Unknown>";

                    ILogger logger = context.ResolveOptional<ILogger>() ?? Log.Logger;

                    return
                        parameter.Member.DeclaringType is { } declaringType
                            ? logger.ForContext(declaringType)
                            : logger.ForContext(SourceContextPropertyName, UnknownSourceContext);
                }
            );

        /// <inheritdoc/>
        protected override void AttachToComponentRegistration(IComponentRegistryBuilder componentRegistry, IComponentRegistration registration)
        {
            registration.PipelineBuilding += (sender, e) =>
            {
                e.Use(
                    "Serilog.ILogger instance injection middleware",
                    PipelinePhase.ParameterSelection,
                    MiddlewareInsertionMode.StartOfPhase,
                    (context, next) =>
                    {
                        var parameters = new List<Parameter>(context.Parameters) { NonKeyedLoggerParameter };

                        context.ChangeParameters(parameters.AsReadOnly());

                        next.Invoke(context);
                    }
                );
            };
        }
    }
}
