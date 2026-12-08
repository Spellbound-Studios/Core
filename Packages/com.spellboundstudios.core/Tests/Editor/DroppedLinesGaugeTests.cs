// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Threading;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class DroppedLinesGaugeTests {
        private const int QueueLimit = 2;
        private const int LinesLogged = 6;

        private Log.SinkSuspension _suspension;
        private LogConfig _settings;
        private FileSink _file;
        private ObservationContext _first;
        private ObservationContext _second;
        private string _folder;

        [SetUp]
        public void HoldAFullFileSink() {
            _suspension = Log.SuspendSinks();
            _settings = ScriptableObject.CreateInstance<LogConfig>();
            _settings.processName = "gauge";
            _settings.fileQueueLimit = QueueLimit;
            _folder = Path.Combine(Path.GetTempPath(), "spellbound-dropped-lines-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _file = new FileSink(_folder);
            Log.AddSink(_file, _settings, LogLevel.Verbose);
            _file.HoldWriter();
            var suffix = Guid.NewGuid().ToString("N");
            _first = CoreKit.Observations.CreateContext("dropped_first_" + suffix);
            _second = CoreKit.Observations.CreateContext("dropped_second_" + suffix);
        }

        [TearDown]
        public void RemoveTheSink() {
            _file.ReleaseWriter();
            Log.ClearSinks();
            _suspension.Dispose();
            _file.Dispose();
            _first.Dispose();
            _second.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);

            if (Directory.Exists(_folder)) {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void ABackgroundThreadThatDropsLinesWritesNoGaugeAndTheNextMainThreadLinePublishesTheCount() {
            var droppedBefore = Log.DroppedLines;
            var worker = new Thread(() => {
                for (var i = 0; i < LinesLogged; i++) {
                    Log.Emit(_first, LogLevel.Info, "a line from a background thread");
                }
            });

            worker.Start();

            Assert.IsTrue(worker.Join(5000), "A logging call waited for the held writer.");
            Assert.AreEqual(droppedBefore + LinesLogged - QueueLimit, Log.DroppedLines);
            Assert.IsFalse(_first.TryRead(CoreObservations.LogDroppedLines.Key, out _),
                "The background thread wrote the gauge into a world.");
            Assert.IsFalse(_second.TryRead(CoreObservations.LogDroppedLines.Key, out _),
                "The background thread wrote the gauge into a world.");

            Log.Emit(LogLevel.Info, "a line from the main thread");

            Assert.AreEqual(Log.DroppedLines, Reading(_first));
            Assert.AreEqual(Log.DroppedLines, Reading(_second));
        }

        [Test]
        public void TheMainThreadPublishesTheProcessCountOnEveryLiveWorld() {
            for (var i = 0; i < LinesLogged; i++) {
                Log.Emit(_first, LogLevel.Info, "a line from the first world");
            }

            Assert.AreEqual(Log.DroppedLines, Reading(_first));
            Assert.AreEqual(Log.DroppedLines, Reading(_second), "A live world that logged nothing has no count.");
        }

        private static double Reading(ObservationContext world) {
            Assert.IsTrue(world.TryRead(CoreObservations.LogDroppedLines.Key, out var reading),
                "The world " + world.Name + " has no dropped line count.");
            return reading.Value;
        }
    }
}
