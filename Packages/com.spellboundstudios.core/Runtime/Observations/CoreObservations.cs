// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Logging;

namespace Spellbound.Core.Observations {
    public static class CoreObservations {
        public static readonly Counter ClockRateChanged = CoreKit.Observations.Counter("core.clock.rate_changed",
            "The tick source answered a rate other than the one the clock started with; the clock keeps its rate."
            + " The reason is the new rate.");

        public static readonly Counter ClockHeld = CoreKit.Observations.Counter("core.clock.held",
            "The tick source answered a tick below the clock's current tick, so the clock held where it was"
            + " for that step.");

        public static readonly Gauge IntentLedgerBytes = CoreKit.Observations.Gauge("core.intent.ledger_bytes",
            "The bytes the intent windows' arrays hold: the windows of the actors held and the free windows kept"
            + " for reuse.",
            ObservationUnit.Bytes);

        public static readonly Counter IntentRepeats = CoreKit.Observations.Counter("core.intent.repeats",
            "An intent was checked again after it was applied, and the ledger answered the receipt it kept.");

        public static readonly Counter IntentStale = CoreKit.Observations.Counter("core.intent.stale",
            "An intent was older than its actor's window, so the ledger refused it.");

        public static readonly Counter IntentWindowsDropped = CoreKit.Observations.Counter(
            "core.intent.windows_dropped",
            "A departed actor's intent window was dropped once its grace had passed.");

        public static readonly Guard ReferenceFrameUpVaries = CoreKit.Observations.Guard(
            "core.reference_frame.up_varies",
            "A check that needs one up across a reference frame was handed an up field that varies, a radial or"
            + " sampled field, so the check refused it. The subject is the reference frame.");

        public static readonly Counter RecorderDropped = CoreKit.Observations.Counter("core.recorder.dropped",
            "An occurrence came faster than its key's rate cap, so the flight recorder dropped it."
            + " The reason is the key.");

        public static readonly Counter QueueDropped = CoreKit.Observations.Counter("core.queue.dropped",
            "A job wrote into a native queue that was full, so the write was dropped.");

        public static readonly Counter LogVerbose = CoreKit.Observations.Counter("core.log.verbose",
            "A line was logged at the Verbose level. The reason is the call site.");

        public static readonly Counter LogDebug = CoreKit.Observations.Counter("core.log.debug",
            "A line was logged at the Debug level. The reason is the call site.");

        public static readonly Counter LogInfo = CoreKit.Observations.Counter("core.log.info",
            "A line was logged at the Info level. The reason is the call site.");

        public static readonly Counter LogWarning = CoreKit.Observations.Counter("core.log.warning",
            "A line was logged at the Warning level. The reason is the call site.");

        public static readonly Counter LogError = CoreKit.Observations.Counter("core.log.error",
            "A line was logged at the Error level. The reason is the call site.");

        public static readonly Gauge LogDroppedLines = CoreKit.Observations.Gauge("core.log.dropped_lines",
            "The lines this process's log file sink dropped, because its queue was full or the sink was closed."
            + " The value is the total for the whole process since it started, set on every live world by the next"
            + " line logged on the main thread.");

        internal static Counter LogCounter(LogLevel level) {
            switch (level) {
                case LogLevel.Verbose:
                    return LogVerbose;
                case LogLevel.Debug:
                    return LogDebug;
                case LogLevel.Info:
                    return LogInfo;
                case LogLevel.Warning:
                    return LogWarning;
                case LogLevel.Error:
                    return LogError;
                default:
                    return null;
            }
        }
    }
}
