// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class FileSinkThroughputTests {
        private const int LineCount = 6000;
        private const int WriterWaitMilliseconds = 500;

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
        public void SixThousandInfoLinesIntoAnIdleSinkDropNoneWhileTheWriterKeepsUp() {
            _settings.processName = "busy";
            Assert.AreEqual(LogConfig.DefaultFileQueueLimit, _settings.fileQueueLimit);
            _sink = new FileSink(_folder);
            _sink.Initialize(_settings);
            var droppedBefore = Log.DroppedLines;
            var waited = new Stopwatch();

            for (var i = 0; i < LineCount; i++) {
                WaitWhileTheQueueIsFull(waited);
                _sink.Emit(LogLevel.Info, "server", "Busy", "line " + i, "Run", i, null);
            }

            Assert.AreEqual(droppedBefore, Log.DroppedLines, "Lines were dropped while the writer slept.");
            _sink.Dispose();
            var lines = File.ReadAllLines(_sink.FilePath);
            Assert.AreEqual(LineCount, lines.Length);
            StringAssert.EndsWith("line " + (LineCount - 1), lines[LineCount - 1]);
        }

        private void WaitWhileTheQueueIsFull(Stopwatch waited) {
            while (_sink.QueuedLineCount >= _settings.fileQueueLimit
                   && waited.ElapsedMilliseconds < WriterWaitMilliseconds) {
                waited.Start();
                Thread.Sleep(1);
                waited.Stop();
            }
        }
    }
}
