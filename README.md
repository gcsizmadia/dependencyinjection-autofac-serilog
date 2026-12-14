# Egonsoft.HU DependencyInjection Extensions for Serilog (Autofac)

[![GitHub](https://img.shields.io/github/license/gcsizmadia/dependencyinjection-autofac-serilog?label=License)](https://opensource.org/licenses/MIT)
[![Nuget](https://img.shields.io/nuget/v/EgonsoftHU.Extensions.DependencyInjection.Autofac.Serilog?label=NuGet)](https://www.nuget.org/packages/EgonsoftHU.Extensions.DependencyInjection.Autofac.Serilog)
[![Nuget](https://img.shields.io/nuget/dt/EgonsoftHU.Extensions.DependencyInjection.Autofac.Serilog?label=Downloads)](https://www.nuget.org/packages/EgonsoftHU.Extensions.DependencyInjection.Autofac.Serilog)
[![Nuget](https://img.shields.io/nuget/dt/EgonsoftHU.Extensions.Logging.Serilog.Autofac?label=Downloads%20%28legacy%20package%29)](https://www.nuget.org/packages/EgonsoftHU.Extensions.Logging.Serilog.Autofac)

A dependency module (derived from `Autofac.Module`) that enables injecting a contextual `Serilog` logger so that you can avoid calling `Log.Logger.ForContext<T>()` manually.

## Introduction

The motivation behind this project is to enable the constructor injection of a contextual Serilog logger using Autofac.

## Releases

You can download the package from **nuget.org**: [EgonsoftHU.Extensions.DependencyInjection.Autofac.Serilog](https://www.nuget.org/packages/EgonsoftHU.Extensions.DependencyInjection.Autofac.Serilog)

You can find the release notes [here](https://github.com/gcsizmadia/dependencyinjection-autofac-serilog/releases).

[Releases](RELEASES.md) under active support or development:

|Version|Release Date|Latest Patch Version|Autofac version|End of Support|Targets|
|:-:|:-:|:-:|:-:|:-:|-|
|11.9|2026-12-14|11.9.0|9.3.5|2028-11-14|`net10.0`, `net11.0`<br/>`net472`<br/>`netstandard2.0`, `netstandard2.1`|
|10.9|2026-12-14|10.9.0|9.3.5|2028-11-14|`net8.0`, `net9.0`, `net10.0`<br/>`net472`<br/>`netstandard2.0`, `netstandard2.1`|

**Please note:** Starting with major version 10:
- New major versions will be created when new .NET version is available, currently .NET 10.
- New minor versions will be created when new major Autofac version is available, currently Autofac 9.
- The package has been renamed:
  - Legacy package ID: `EgonsoftHU.Extensions.Logging.Serilog.Autofac`
  - Current package ID: `EgonsoftHU.Extensions.DependencyInjection.Autofac.Serilog`

## Summary

This package uses `Autofac` features so that you can use the `Serilog.ILogger` interface type for injection.

The following extensions methods from `Serilog.Extensions.Hosting` nuget package registers the `Serilog.ILogger` service type:
- `IHostBuilder.UseSerilog()`
- `IServiceCollection.AddSerilog()`

However, the injected logger instance will be non-contextual. (i.e. no "SourceContext" log event property set)

The `EgonsoftHU.Extensions.DependencyInjection.SerilogAutofacDependencyModule` inserts a middleware into the Autofac DI pipeline that
receives the parameter's declaring type so that a contextual `Serilog.ILogger` instance can be constructed
either using the above registration (if present) or using the globally-shared logger (`Log.Logger`).

So instead of initializing the private field manually:
```C#
using Serilog;

public class MyService
{
    private readonly ILogger logger = Log.Logger.ForContext<MyService>();

    public MyService()
    {
    }
}
```

You may simply inject the `Serilog.ILogger` interface type and still get the same contextual `Serilog` logger instance:
```C#
using Serilog;

public class MyService
{
    private readonly ILogger logger;

    public MyService(ILogger logger)
    {
        this.logger = logger;
    }
}
```

## Keyed services

The dependency module skips parameters that requires a keyed service to be resolved.

Parameters with following attributes will be ignored:
- `Autofac.Features.AttributeFilters.KeyFilterAttribute`
- `Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute`, except if its parameter is `null`

```C#
using Autofac.Features.AttributeFilters;

using Microsoft.Extensions.DependencyInjection;

using Serilog;

public class MyService
{
    private readonly ILogger logger;
    private readonly ILogger mediUnkeyedLogger;
    private readonly ILogger mediKeyedLogger;
    private readonly ILogger autofacKeyedLogger;

    public MyService(
        ILogger logger,

        [FromKeyedServices(null)]
        ILogger mediUnkeyedLogger,

        [FromKeyedServices("MicrosoftKey")]
        ILogger mediKeyedLogger,

        [KeyFilter("AutofacKey")]
        ILogger autofacKeyedLogger,
    )
    {
        // These will be resolved by the 'SerilogAutofacDependencyModule'.
        this.logger = logger;
        this.mediUnkeyedLogger = mediUnkeyedLogger;

        // These will NOT be resolved by the 'SerilogAutofacDependencyModule'.
        // You have to register an instance of ILogger as a keyed service.
        // Do not forget to call WithAttributeFiltering() when registering MyService type.
        this.mediKeyedLogger = mediKeyedLogger;
        this.autofacKeyedLogger = autofacKeyedLogger;
    }
}
```

## Instructions

Register the `SerilogAutofacDependencyModule` into the Autofac container.

```C#
using Autofac;
using Autofac.Extensions.DependencyInjection;

using EgonsoftHU.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog();

builder.Host.UseServiceProviderFactory(
    new AutofacServiceProviderFactory(
        containerBuilder => containerBuilder.RegisterModule<SerilogAutofacDependencyModule>()
    )
);
```

**Alternatively**, register the module implicitly by using `EgonsoftHU.Extensions.DependencyInjection.Autofac` nuget package.

```C#
using EgonsoftHU.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Serilog;

namespace Company.Product.WebApi;

class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.Host.UseSerilog();

        // Step #1
        // - Configure the assembly registry.
        // - This implicitly registers all referenced EgonsoftHU.*.dll assemblies
        AssemblyRegistry.UseDefault(nameof(Company));

        // Step #2
        // - Use the decorated AutofacServiceProviderFactory from the
        //   EgonsoftHU.Extensions.DependencyInjection.Autofac nuget package
        // - This will register all Autofac modules that can be found in the assembly registry,
        //   including 'SerilogAutofacDependencyModule' in this nuget package.
        builder.Host.UseServiceProviderFactory(
            AutofacServiceProviderFactoryBuilder.CreateDefault().BuildFactoryDelegate()
        );
    }
}
```

Click [here](https://github.com/gcsizmadia/dependencyinjection-autofac) to learn more about
the `EgonsoftHU.Extensions.DependencyInjection.Autofac` nuget package.
