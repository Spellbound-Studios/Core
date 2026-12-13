// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Spellbound.Core.Editor.Tests {
    public class LogAllocationTests {
        private const int WarmUpLines = 200;
        private const int MeasuredLines = 1000;
        private const string SteadyLine = "a steady line from one call site";
        private const string WriterDrainMethod = "WriteQueuedLines";

        private Log.SinkSuspension _suspension;
        private LogConfig _settings;
        private FileSink _file;
        private string _folder;

        [SetUp]
        public void RegisterTheFileAndTheDiscardingOutput() {
            _suspension = Log.SuspendSinks();
            _settings = ScriptableObject.CreateInstance<LogConfig>();
            _settings.processName = "allocation";
            _folder = Path.Combine(Path.GetTempPath(), "spellbound-log-allocation-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _file = new FileSink(_folder);
            Log.AddSink(_file, _settings, LogLevel.Verbose);
            Log.AddSink(new CallSiteLogSink(ObservationContext.Discard), _settings, LogLevel.Verbose);
        }

        [TearDown]
        public void RemoveTheSinks() {
            Log.ClearSinks();
            _suspension.Dispose();
            _file.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);

            if (Directory.Exists(_folder)) {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void AThousandLinesFromAWarmedCallSiteAllocateNothingWhereTheyAreLogged() {
            WarmUp();
            _file.HoldWriter();

            Assert.That(LogAThousandLines, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(MeasuredLines, _file.QueuedLineCount);
            _file.ReleaseWriter();
        }

        [Test]
        public void TheFileSinkWritesAThousandWarmedLinesWithoutAllocating() {
            WarmUp();
            _file.HoldWriter();
            LogAThousandLines();
            var drainTheQueue = WriterDrain(_file);
            Assert.AreEqual(MeasuredLines, _file.QueuedLineCount);

            Assert.That(drainTheQueue, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(0, _file.QueuedLineCount, "The file sink's writer did not drain its queue.");
            _file.ReleaseWriter();
            Assert.AreEqual(WarmUpLines + MeasuredLines, WrittenLines());
        }

        private static TestDelegate WriterDrain(FileSink file) {
            var drain = typeof(FileSink).GetMethod(WriterDrainMethod, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(drain, "The file sink has no " + WriterDrainMethod + " method to drain its queue.");
            return (TestDelegate)Delegate.CreateDelegate(typeof(TestDelegate), file, drain);
        }

        private void WarmUp() {
            for (var i = 0; i < WarmUpLines; i++) {
                LogTheSteadyLine();
            }

            WaitForTheWriter();
        }

        private void WaitForTheWriter() {
            Assert.IsTrue(WriterDrained(), "The file sink's writer did not drain its queue.");
        }

        private bool WriterDrained() {
            var spinner = new SpinWait();

            for (var attempt = 0; attempt < 5000 && _file.QueuedLineCount > 0; attempt++) {
                spinner.SpinOnce();
                Thread.Sleep(1);
            }

            Thread.Sleep(20);
            return _file.QueuedLineCount == 0;
        }

        private int WrittenLines() {
            Log.RemoveSink(_file);
            _file.Dispose();
            return File.ReadAllLines(Path.Combine(_folder, "spellbound.allocation.log")).Length;
        }

        private static void LogAThousandLines() {
            for (var i = 0; i < MeasuredLines; i++) {
                LogTheSteadyLine();
            }
        }

        private static void LogTheSteadyLine() {
            Log.Emit(LogLevel.Warning, SteadyLine);
        }
    }
}
