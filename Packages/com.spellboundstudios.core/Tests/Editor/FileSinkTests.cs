// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class FileSinkTests {
        private const string InitializeFailure = "[FileSink] Failed to initialize";
        private const int QueueLimit = 8;
        private const int LinesPastTheLimit = 5;

        private readonly List<string> _console = new List<string>();
        private readonly List<FileSink> _sinks = new List<FileSink>();
        private Log.SinkSuspension _suspension;
        private LogConfig _settings;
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
            _console.Clear();
            Application.logMessageReceivedThreaded += RecordConsoleLine;
        }

        [TearDown]
        public void DeleteFolder() {
            Application.logMessageReceivedThreaded -= RecordConsoleLine;
            Log.ClearSinks();
            _suspension.Dispose();

            foreach (var sink in _sinks) {
                sink.Dispose();
            }

            _sinks.Clear();
            UnityEngine.Object.DestroyImmediate(_settings);
            LogBootstrap.ProcessName = _processNameBefore;

            if (Directory.Exists(_folder)) {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void TwoProcessNamesWriteTheirOwnFilesAndASecondRunAddsToTheEnd() {
            _settings.processName = "host";
            var host = Open(_settings);
            LogBootstrap.ProcessName = "client";
            var client = Open(null);
            LogBootstrap.ProcessName = null;

            host.Emit(LogLevel.Info, "server", "Host", "first run", "Start", 1, null);
            client.Emit(LogLevel.Info, "client", "Client", "client run", "Start", 1, null);
            host.Dispose();
            client.Dispose();
            var secondRun = Open(_settings);
            secondRun.Emit(LogLevel.Info, "server", "Host", "second run", "Start", 1, null);
            secondRun.Dispose();

            var hostPath = Path.Combine(_folder, "spellbound.host.log");
            var clientPath = Path.Combine(_folder, "spellbound.client.log");
            Assert.AreEqual(hostPath, host.FilePath);
            Assert.AreEqual(clientPath, client.FilePath);
            var hostLines = File.ReadAllLines(hostPath);
            Assert.AreEqual(2, hostLines.Length, string.Join("\n", hostLines));
            StringAssert.EndsWith("first run", hostLines[0]);
            StringAssert.EndsWith("second run", hostLines[1]);
            var clientLines = File.ReadAllLines(clientPath);
            Assert.AreEqual(1, clientLines.Length, string.Join("\n", clientLines));
            StringAssert.EndsWith("client run", clientLines[0]);
            Assert.IsFalse(_console.Exists(line => line.Contains(InitializeFailure)), string.Join("\n", _console));
        }

        [Test]
        public void TheBootstrapNameWinsOverTheSettingsName() {
            _settings.processName = "host";
            LogBootstrap.ProcessName = "dedicated";

            var sink = Open(_settings);

            Assert.AreEqual(Path.Combine(_folder, "spellbound.dedicated.log"), sink.FilePath);
        }

        [Test]
        public void WithNoNameTheFileIsNamedForTheEditorOrTheProcessId() {
            Assert.AreEqual("spellbound.editor.log", FileSink.FileNameFor(null, true, 4242));
            Assert.AreEqual("spellbound.4242.log", FileSink.FileNameFor(null, false, 4242));
            Assert.AreEqual("spellbound.4242.log", FileSink.FileNameFor("  ", false, 4242));
            Assert.AreEqual("spellbound.host.log", FileSink.FileNameFor("host", false, 4242));

            var sink = Open(_settings);

            Assert.AreEqual(Path.Combine(_folder, "spellbound.editor.log"), sink.FilePath);
            Assert.IsTrue(File.Exists(sink.FilePath));
        }

        [Test]
        public void LinesPastTheQueueLimitAreDroppedAndCountedWhileTheLoggingCallNeverWaits() {
            _settings.processName = "held";
            _settings.fileQueueLimit = QueueLimit;
            var sink = new FileSink(_folder);
            _sinks.Add(sink);
            Log.AddSink(sink, _settings, LogLevel.Verbose);
            sink.HoldWriter();
            var droppedBefore = Log.DroppedLines;
            var mostQueued = 0;
            var logger = new Thread(() => {
                for (var i = 0; i < QueueLimit + LinesPastTheLimit; i++) {
                    Log.Emit(LogLevel.Info, "line " + i);
                    mostQueued = Math.Max(mostQueued, sink.QueuedLineCount);
                }
            });

            logger.Start();

            Assert.IsTrue(logger.Join(5000), "A logging call waited for the held writer.");
            Assert.AreEqual(QueueLimit, mostQueued, "More lines than the queue limit waited.");
            Assert.AreEqual(QueueLimit, sink.QueuedLineCount);
            Assert.AreEqual(droppedBefore + LinesPastTheLimit, Log.DroppedLines);

            sink.ReleaseWriter();
            Log.RemoveSink(sink);
            sink.Dispose();
            var lines = File.ReadAllLines(sink.FilePath);
            Assert.AreEqual(QueueLimit, lines.Length, string.Join("\n", lines));
            StringAssert.EndsWith("line " + (QueueLimit - 1), lines[QueueLimit - 1]);
        }

        [Test]
        public void ALineThatArrivesAfterDisposeIsCountedAsDropped() {
            _settings.processName = "late";
            var sink = Open(_settings);
            sink.Emit(LogLevel.Info, "server", "Host", "before dispose", "Stop", 1, null);
            sink.Dispose();
            var droppedBefore = Log.DroppedLines;

            sink.Emit(LogLevel.Info, "server", "Host", "after dispose", "Stop", 2, null);

            Assert.AreEqual(droppedBefore + 1, Log.DroppedLines);
            var lines = File.ReadAllLines(sink.FilePath);
            Assert.AreEqual(1, lines.Length, string.Join("\n", lines));
            StringAssert.EndsWith("before dispose", lines[0]);
        }

        private FileSink Open(LogConfig settings) {
            var sink = new FileSink(_folder);
            _sinks.Add(sink);
            sink.Initialize(settings);
            return sink;
        }

        private void RecordConsoleLine(string condition, string stackTrace, LogType type) {
            lock (_console) {
                _console.Add(condition);
            }
        }
    }
}
