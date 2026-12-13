// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using System;
using System.Collections.Generic;

using Serilog.Core;
using Serilog.Events;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    internal sealed class TestLogEventSink : ILogEventSink
    {
        internal List<string> LoggerIds { get; } =
#if LANGVERSION12_0_OR_GREATER
            []
#else
            new()
#endif
            ;

        internal List<string> SourceContexts { get; } =
#if LANGVERSION12_0_OR_GREATER
            []
#else
            new()
#endif
            ;

        public void Emit(LogEvent logEvent)
        {
            AddIfPresent(logEvent, SourceContexts, Constants.SourceContextPropertyName);
            AddIfPresent(logEvent, LoggerIds, Constants.LoggerIdPropertyName);
        }

        private static void AddIfPresent(LogEvent logEvent, List<string> collection, string propertyName)
        {
            if (logEvent.Properties.TryGetValue(propertyName, out LogEventPropertyValue? propertyValue))
            {
                collection.Add(propertyValue.ToString().Trim('"'));
            }
            else
            {
                collection.Add(String.Empty);
            }
        }
    }
}
