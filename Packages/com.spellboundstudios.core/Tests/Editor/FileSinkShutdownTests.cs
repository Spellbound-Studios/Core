// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class FileSinkShutdownTests {
        private const string RacingLine = "racing line";
        private const int CloserHeadStartMilliseconds = 500;
        private const int ThreadTimeoutMilliseconds = 10000;

        private Log.SinkSuspension _suspension;
        private LogConfig _settings;
        private FileSink _sink;
        private string _folder;
        private string _processNameBefore;

        [SetUp]
        public void CreateFolder() {
            _processNameBefore = LogBootstrap.ProcessName;
            LogBootstrap.ProcessName = null;
            _suspension = Log.SuspendSinks();
            _settings = ScriptableObject.CreateInstance<LogConfig>();
            _folder = Path.Combine(Path.GetTempPath(), "spellbound-file-sink-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteFolder() {
            _sink?.Dispose();
            _suspension.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
            LogBootstrap.ProcessName = _processNameBefore;

            if (Directory.Exists(_folder)) {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void ALineQueuedFromAnotherThreadWhileTheSinkClosesIsWrittenOrCountedAsDropped() {
            _settings.processName = "closing";
            _sink = new FileSink(_folder);
            _sink.Initialize(_settings);
            var queueing = new ManualResetEventSlim(false);
            var proceed = new ManualResetEventSlim(false);
            _sink.QueueingLine = () => {
                _sink.QueueingLine = null;
                queueing.Set();
                proceed.Wait(ThreadTimeoutMilliseconds);
            };

            var droppedBefore = Log.DroppedLines;
            var logger = new Thread(() => _sink.Emit(LogLevel.Info, "server", "Late", RacingLine, "Stop", 1, null));
            logger.Start();
            Assert.IsTrue(queueing.Wait(ThreadTimeoutMilliseconds), "The line never reached the queue.");

            var closer = new Thread(_sink.Dispose);
            closer.Start();
            closer.Join(CloserHeadStartMilliseconds);
            proceed.Set();

            Assert.IsTrue(logger.Join(ThreadTimeoutMilliseconds), "The logging thread never finished.");
            Assert.IsTrue(closer.Join(ThreadTimeoutMilliseconds), "The sink never closed.");
            var written = File.ReadAllLines(_sink.FilePath).Count(line => line.EndsWith(RacingLine));
            var dropped = Log.DroppedLines - droppedBefore;
            Assert.AreEqual(1, written + dropped, "written " + written + ", dropped " + dropped);
        }
    }
}
