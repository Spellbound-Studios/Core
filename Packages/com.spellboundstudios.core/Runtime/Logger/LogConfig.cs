// Copyright (c) Spellbound Studios. All rights reserved.

using System.Globalization;
using System.IO;
using Spellbound.Core.Authoring;
using Spellbound.Core.Settings;
using UnityEngine;

namespace Spellbound.Core.Logging {
    [CreateAssetMenu(menuName = "Spellbound/Log Config", fileName = "LogConfig")]
    public class LogConfig : SettingsAsset, IAuthoredDefinition {
        internal const int DefaultFileQueueLimit = 4096;
        internal const int DefaultMaximumFileBytes = 16777216;
        internal const int SmallestMaximumFileBytes = 65536;

        public LogLevel globalLevel = LogLevel.Error;
        public string processName;
        [Min(1)] public int fileQueueLimit = DefaultFileQueueLimit;
        [Min(SmallestMaximumFileBytes)] public int maximumFileBytes = DefaultMaximumFileBytes;
        public bool captureUnityLog;
        public SinkEntry[] sinks = System.Array.Empty<SinkEntry>();

        public void Validate(ValidationReport report) {
            if (report == null) {
                throw new System.ArgumentNullException(nameof(report));
            }

            if (fileQueueLimit < 1) {
                report.Error("core.log-file-queue-limit-under-one",
                    "The file queue limit is " + fileQueueLimit.ToString(CultureInfo.InvariantCulture)
                    + ", under 1, so the file sink holds one line at a time and drops the rest.",
                    nameof(fileQueueLimit), "Hold at least one line; the default is "
                    + DefaultFileQueueLimit.ToString(CultureInfo.InvariantCulture) + ".");
            }

            if (processName != null && processName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) {
                report.Error("core.log-process-name-invalid-character",
                    "The process name '" + processName + "' holds a character a file name cannot hold, so the log "
                    + "file cannot be opened.",
                    nameof(processName), "Use letters, digits, dots, dashes and underscores.");
            }
        }
    }
}
