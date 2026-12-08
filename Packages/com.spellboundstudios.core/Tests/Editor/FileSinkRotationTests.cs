// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class FileSinkRotationTests {
        private const int LineCount = 200;
        private const int LineLength = 1000;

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
            _settings.processName = "rotating";
            _settings.maximumFileBytes = LogConfig.SmallestMaximumFileBytes;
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
        public void TheDefaultSizeCapIsSixteenMegabytesAndNeverUnderSixtyFourKilobytes() {
            var defaults = ScriptableObject.CreateInstance<LogConfig>();

            try {
                Assert.AreEqual(16777216, defaults.maximumFileBytes);
                var smallest = typeof(LogConfig).GetField(nameof(LogConfig.maximumFileBytes))
                    .GetCustomAttributes(typeof(MinAttribute), false);
                Assert.AreEqual(1, smallest.Length);
                Assert.AreEqual(65536f, ((MinAttribute)smallest[0]).min);
            }
            finally {
                UnityEngine.Object.DestroyImmediate(defaults);
            }
        }

        [Test]
        public void ANamedFileAtItsSizeCapMovesDownAndTheOldestIsDeletedBeforeTheNextLine() {
            File.WriteAllText(FileAt(0), "newest run\n" + new string('c', _settings.maximumFileBytes));
            File.WriteAllText(FileAt(1), "older run\n");
            File.WriteAllText(FileAt(2), "oldest run\n");

            Open().Emit(LogLevel.Info, "server", "Host", "fresh", "Start", 1, null);
            _sink.Dispose();

            var current = File.ReadAllLines(FileAt(0));
            Assert.AreEqual(1, current.Length, string.Join("\n", current));
            StringAssert.EndsWith("fresh", current[0]);
            StringAssert.StartsWith("newest run", File.ReadAllText(FileAt(1)));
            StringAssert.StartsWith("older run", File.ReadAllText(FileAt(2)));
            Assert.IsFalse(File.Exists(FileAt(3)), "A fourth file was kept.");
            Assert.IsFalse(Array.Exists(Directory.GetFiles(_folder),
                path => File.ReadAllText(path).StartsWith("oldest run", StringComparison.Ordinal)));
        }

        [Test]
        public void ANamedFileUnderItsSizeCapKeepsItsLinesAcrossRuns() {
            File.WriteAllText(FileAt(0), "earlier run\n");

            Open().Emit(LogLevel.Info, "server", "Host", "later run", "Start", 1, null);
            _sink.Dispose();

            var lines = File.ReadAllLines(FileAt(0));
            Assert.AreEqual(2, lines.Length, string.Join("\n", lines));
            Assert.AreEqual("earlier run", lines[0]);
            StringAssert.EndsWith("later run", lines[1]);
            Assert.IsFalse(File.Exists(FileAt(1)));
        }

        [Test]
        public void AFileThatReachesItsSizeCapWhileWritingMovesDownAndKeepsThreeFiles() {
            var padding = new string('x', LineLength);
            Open();

            for (var i = 0; i < LineCount; i++) {
                _sink.Emit(LogLevel.Info, "server", "Host", padding + " line " + i, "Run", i, null);
            }

            _sink.Dispose();

            for (var index = 0; index < 3; index++) {
                Assert.IsTrue(File.Exists(FileAt(index)), FileAt(index));
                Assert.LessOrEqual(new FileInfo(FileAt(index)).Length, _settings.maximumFileBytes, FileAt(index));
            }

            Assert.IsFalse(File.Exists(FileAt(3)), "A fourth file was kept.");
            var kept = new List<string>();
            kept.AddRange(File.ReadAllLines(FileAt(2)));
            kept.AddRange(File.ReadAllLines(FileAt(1)));
            kept.AddRange(File.ReadAllLines(FileAt(0)));
            var first = LineCount - kept.Count;
            Assert.Greater(first, 0, "Nothing was rotated away.");

            for (var index = 0; index < kept.Count; index++) {
                StringAssert.EndsWith(" line " + (first + index), kept[index]);
            }
        }

        [Test]
        public void ProcessIdFilesOlderThanSevenDaysAreDeletedWhenASinkStarts() {
            var now = DateTime.UtcNow;
            var oldProcessFile = Touch("spellbound.1111.log", now.AddDays(-8));
            var oldProcessRotation = Touch("spellbound.1111.1.log", now.AddDays(-8));
            var recentProcessFile = Touch("spellbound.2222.log", now.AddDays(-1));
            var oldNamedFile = Touch("spellbound.host.log", now.AddDays(-30));
            var oldOtherFile = Touch("other.1111.log", now.AddDays(-30));

            Open();

            Assert.IsFalse(File.Exists(oldProcessFile));
            Assert.IsFalse(File.Exists(oldProcessRotation));
            Assert.IsTrue(File.Exists(recentProcessFile));
            Assert.IsTrue(File.Exists(oldNamedFile));
            Assert.IsTrue(File.Exists(oldOtherFile));
        }

        private FileSink Open() {
            _sink = new FileSink(_folder);
            _sink.Initialize(_settings);
            Assert.AreEqual(FileAt(0), _sink.FilePath);
            return _sink;
        }

        private string FileAt(int index) {
            var name = index == 0 ? "spellbound.rotating.log" : "spellbound.rotating." + index + ".log";
            return Path.Combine(_folder, name);
        }

        private string Touch(string name, DateTime lastWritten) {
            var path = Path.Combine(_folder, name);
            File.WriteAllText(path, name + "\n");
            File.SetLastWriteTimeUtc(path, lastWritten);
            return path;
        }
    }
}
