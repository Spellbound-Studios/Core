// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Logging;
using Spellbound.Core.Observations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class LoggingExample {
        public static void RecordOneWorldLine(ObservationContext world) {
            var recording = new RecordingLogSink(LogLevel.Verbose);

            using (Log.AddScopedSink(recording, CoreKit.Settings.Get<LogConfig>(), LogLevel.Verbose)) {
                Log.Error(world, "The save file could not be read.");
            }
        }
    }
}
