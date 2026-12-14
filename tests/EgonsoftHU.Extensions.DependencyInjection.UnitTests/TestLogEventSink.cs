// Copyright © 2022-2026 Gabor Csizmadia
// This code is licensed under MIT license (see LICENSE for details)

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

using Serilog.Core;
using Serilog.Events;

namespace EgonsoftHU.Extensions.DependencyInjection.UnitTests
{
    public sealed class TestLogEventSink : ILogEventSink
    {
        internal ConcurrentDictionary<string, List<TestLogEventInfo>> Events { get; } =
#if LANGVERSION12_0_OR_GREATER
            []
#else
            new()
#endif
            ;

        internal void Clear()
        {
            Events.Clear();
        }

        public void Emit(LogEvent logEvent)
        {
            string testServiceId = GetPropertyValue(logEvent, Constants.TestServiceIdPropertyName);
            string sourceContext = GetPropertyValue(logEvent, Constants.SourceContextPropertyName);
            string loggerId = GetPropertyValue(logEvent, Constants.LoggerIdPropertyName);

            Events.AddOrUpdate(
                key: testServiceId,
                addValue:
#if LANGVERSION12_0_OR_GREATER
                [new(sourceContext, loggerId, testServiceId)]
#else
                new() { new(sourceContext, loggerId, testServiceId) }
#endif
                ,
                updateValueFactory: (key, existing) =>
                {
                    existing.Add(new(sourceContext, loggerId, key));

                    return existing;
                }
            );
        }

        private static string GetPropertyValue(LogEvent logEvent, string propertyName)
        {
            return
                logEvent.Properties.TryGetValue(propertyName, out LogEventPropertyValue? propertyValue)
                    ? propertyValue.ToString().Trim('"')
                    : String.Empty;
        }
    }
}
