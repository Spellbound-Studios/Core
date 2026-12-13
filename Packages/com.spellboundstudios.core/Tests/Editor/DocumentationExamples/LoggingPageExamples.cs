// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class LoggingPageExamples {
        public static void WriteALine(UnityEngine.Object saveFile) {
            Log.Info("The level loaded.");
            Log.Warn("The save file is older than this build.", saveFile);
        }

        public static void NameTheWorld(ObservationContext world) {
            Log.Error(world, "The chunk at the origin could not be loaded.");
        }

        public static void ReadTheLevel() {
            var config = CoreKit.Settings.Get<LogConfig>();
            Log.Info("Logging at " + config.globalLevel + ".");
        }

        public static void CheckWhatCodeLogged() {
            var recording = new RecordingLogSink(LogLevel.Warning);

            using (Log.SuspendSinks())
            using (Log.AddScopedSink(recording, CoreKit.Settings.Get<LogConfig>(), LogLevel.Verbose)) {
                Log.Error("The save file could not be read.");
            }

            Assert.AreEqual(1, recording.CountOf(LogLevel.Error));
        }

        public static void NameThisProcess() {
            LogBootstrap.ProcessName = "server";
        }
    }

    public sealed class MessageBoardSink : ILogSink {
        public readonly List<string> Lines = new List<string>();

        public string DisplayName => "Message board";

        public void Initialize(LogConfig config) {
            Lines.Clear();
        }

        public void Emit(LogLevel level, string world, string source, string message, string member, int line,
            UnityEngine.Object context) {
            Lines.Add("[" + world + "] " + message);
        }
    }
}
