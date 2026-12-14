// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using Xunit;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    [CollectionDefinition(nameof(LoggingCollectionFixture))]
    public class LoggingCollectionFixture : ICollectionFixture<LoggingFixture>
    {
    }
}
