// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using Spellbound.Core.Observations;
using UnityEngine;

namespace Spellbound.Core.Logging {
    public static class Log {
        internal struct RegisteredSink {
            public ILogSink Sink;
            public LogLevel FilterLevel;
        }

        internal sealed class SuspendedSinks {
            public readonly RegisteredSink[] Sinks;
            public int Restored;

            public SuspendedSinks(RegisteredSink[] sinks) => Sinks = sinks;
        }

        internal const string EditorWorld = "editor";

        private static readonly object SinkMutationLock = new object();

        private static readonly ConcurrentDictionary<string, string> SourceByFile =
                new ConcurrentDictionary<string, string>(System.StringComparer.Ordinal);

        private static long _droppedLines;

        private static int _mainThreadId;

        private static volatile RegisteredSink[] _sinks = System.Array.Empty<RegisteredSink>();

        private static volatile int _suspensionDepth;

        private static volatile bool _settingsApplied;

        private static volatile LogLevel _floorLevel = LogLevel.Verbose;

        private static readonly UnityConsoleSink UnityConsole = new UnityConsoleSink();

        [System.ThreadStatic]
        private static int _emitDepth;

        internal static bool IsEmitting => _emitDepth > 0;

        internal static long DroppedLines => Interlocked.Read(ref _droppedLines);

        internal static void CountDroppedLine() => Interlocked.Increment(ref _droppedLines);

        internal static bool SettingsApplied {
            get => _settingsApplied;
            set => _settingsApplied = value;
        }

        internal static LogLevel FloorLevel {
            get => _floorLevel;
            set => _floorLevel = value > LogLevel.Error ? LogLevel.Error : value;
        }

        public static void AddSink(ILogSink sink, LogConfig config, LogLevel filterLevel) {
            if (sink == null)
                return;

            sink.Initialize(config);

            lock (SinkMutationLock) {
                var old = _sinks;
                var next = new RegisteredSink[old.Length + 1];
                System.Array.Copy(old, next, old.Length);
                next[old.Length] = new RegisteredSink { Sink = sink, FilterLevel = filterLevel };
                _sinks = next;
            }
        }

        public static LogSinkScope AddScopedSink(ILogSink sink, LogConfig config, LogLevel filterLevel) {
            AddSink(sink, config, filterLevel);

            return new LogSinkScope(sink);
        }

        public static bool RemoveSink(ILogSink sink) {
            if (sink == null)
                return false;

            lock (SinkMutationLock) {
                var old = _sinks;
                var index = -1;

                for (var i = 0; i < old.Length; i++) {
                    if (!ReferenceEquals(old[i].Sink, sink))
                        continue;

                    index = i;

                    break;
                }

                if (index < 0)
                    return false;

                var next = new RegisteredSink[old.Length - 1];
                System.Array.Copy(old, next, index);
                System.Array.Copy(old, index + 1, next, index, old.Length - index - 1);
                _sinks = next;

                return true;
            }
        }

        public static void ClearSinks() {
            lock (SinkMutationLock)
                _sinks = System.Array.Empty<RegisteredSink>();
        }

        public static SinkSuspension SuspendSinks() {
            lock (SinkMutationLock) {
                var suspended = _sinks;
                _sinks = System.Array.Empty<RegisteredSink>();
                _suspensionDepth++;

                return new SinkSuspension(new SuspendedSinks(suspended));
            }
        }

        private static void RestoreSinks(SuspendedSinks suspension) {
            if (suspension == null || Interlocked.Exchange(ref suspension.Restored, 1) != 0)
                return;

            var suspended = suspension.Sinks;

            lock (SinkMutationLock) {
                if (_suspensionDepth > 0)
                    _suspensionDepth--;

                if (suspended.Length == 0)
                    return;

                var current = _sinks;
                var restored = new System.Collections.Generic.List<RegisteredSink>(current);

                foreach (var entry in suspended) {
                    var alreadyPresent = false;

                    foreach (var existing in current) {
                        if (!ReferenceEquals(existing.Sink, entry.Sink))
                            continue;

                        alreadyPresent = true;

                        break;
                    }

                    if (!alreadyPresent)
                        restored.Add(entry);
                }

                _sinks = restored.ToArray();
            }
        }

        public readonly struct SinkSuspension : System.IDisposable {
            private readonly SuspendedSinks _suspended;

            internal SinkSuspension(SuspendedSinks suspended) => _suspended = suspended;

            public void Dispose() => RestoreSinks(_suspended);
        }

        [Conditional("SPELLBOUND_LOG_VERBOSE")]
        public static void Verbose(
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Verbose, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_VERBOSE")]
        public static void Verbose(
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Verbose, message, context, file, member, line);

        [Conditional("SPELLBOUND_LOG_VERBOSE")]
        public static void Verbose(
            ObservationContext world,
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Verbose, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_VERBOSE")]
        public static void Verbose(
            ObservationContext world,
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Verbose, message, context, file, member, line);

        [Conditional("SPELLBOUND_LOG_DEBUG")]
        public static void Debug(
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Debug, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_DEBUG")]
        public static void Debug(
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Debug, message, context, file, member, line);

        [Conditional("SPELLBOUND_LOG_DEBUG")]
        public static void Debug(
            ObservationContext world,
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Debug, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_DEBUG")]
        public static void Debug(
            ObservationContext world,
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Debug, message, context, file, member, line);

        [Conditional("SPELLBOUND_LOG_INFO")]
        public static void Info(
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Info, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_INFO")]
        public static void Info(
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Info, message, context, file, member, line);

        [Conditional("SPELLBOUND_LOG_INFO")]
        public static void Info(
            ObservationContext world,
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Info, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_INFO")]
        public static void Info(
            ObservationContext world,
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Info, message, context, file, member, line);

        [Conditional("SPELLBOUND_LOG_WARNING")]
        public static void Warn(
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Warning, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_WARNING")]
        public static void Warn(
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Warning, message, context, file, member, line);

        [Conditional("SPELLBOUND_LOG_WARNING")]
        public static void Warn(
            ObservationContext world,
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Warning, message, null, file, member, line);

        [Conditional("SPELLBOUND_LOG_WARNING")]
        public static void Warn(
            ObservationContext world,
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Warning, message, context, file, member, line);

        public static void Error(
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Error, message, null, file, member, line);

        public static void Error(
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, LogLevel.Error, message, context, file, member, line);

        public static void Error(
            ObservationContext world,
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Error, message, null, file, member, line);

        public static void Error(
            ObservationContext world,
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, LogLevel.Error, message, context, file, member, line);

        public static void Emit(
            LogLevel level,
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, level, message, null, file, member, line);

        public static void Emit(
            LogLevel level,
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(null, level, message, context, file, member, line);

        public static void Emit(
            ObservationContext world,
            LogLevel level,
            string message,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, level, message, null, file, member, line);

        public static void Emit(
            ObservationContext world,
            LogLevel level,
            string message,
            Object context,
            [CallerFilePath] string file = "",
            [CallerMemberName] string member = "",
            [CallerLineNumber] int line = 0
        ) =>
                Dispatch(world, level, message, context, file, member, line);

        private static void Dispatch(
            ObservationContext world,
            LogLevel level,
            string message,
            Object context,
            string file,
            string member,
            int line
        ) {
            if (level < _floorLevel)
                return;

            var sinks = _sinks;
            var worldName = world != null ? world.Name : EditorWorld;

            if (sinks.Length == 0) {
                if (_suspensionDepth == 0 && !_settingsApplied)
                    WriteToUnityConsole(level, worldName, message, context, file, member, line);

                return;
            }

            string source = null;
            _emitDepth++;

            try {
                for (var i = 0; i < sinks.Length; i++) {
                    if (level < sinks[i].FilterLevel)
                        continue;

                    source ??= SourceOf(file);
                    sinks[i].Sink.Emit(level, worldName, source, message, member, line, context);
                }
            }
            finally {
                _emitDepth--;
            }

            PublishDroppedLines();
        }

        private static void WriteToUnityConsole(
            LogLevel level,
            string worldName,
            string message,
            Object context,
            string file,
            string member,
            int line
        ) {
            if (level < LogLevel.Warning)
                return;

            _emitDepth++;

            try {
                UnityConsole.Emit(level, worldName, SourceOf(file), message, member, line, context);
            }
            finally {
                _emitDepth--;
            }
        }

        private static string SourceOf(string file) {
            if (file == null)
                return null;

            if (SourceByFile.TryGetValue(file, out var source))
                return source;

            source = Path.GetFileNameWithoutExtension(file);
            SourceByFile.TryAdd(file, source);
            return source;
        }

        private static void PublishDroppedLines() {
            if (Thread.CurrentThread.ManagedThreadId != _mainThreadId)
                return;

            var dropped = DroppedLines;

            if (dropped == 0)
                return;

            var worlds = ObservationContexts.All;

            for (var i = 0; i < worlds.Count; i++) {
                if (!worlds[i].IsDisposed)
                    CoreObservations.LogDroppedLines.Set(worlds[i], dropped);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void CaptureMainThread() => _mainThreadId = Thread.CurrentThread.ManagedThreadId;

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void CaptureEditorMainThread() => CaptureMainThread();
#endif
    }
}
