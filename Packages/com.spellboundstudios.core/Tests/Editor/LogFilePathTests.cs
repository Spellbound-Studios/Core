// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class LogFilePathTests {
        private Log.SinkSuspension _suspension;
        private LogConfig _settings;
        private FileSink _first;
        private FileSink _second;
        private string _folder;
        private string _processNameBefore;

        [SetUp]
        public void CreateFolder() {
            _processNameBefore = LogBootstrap.ProcessName;
            _suspension = Log.SuspendSinks();
            _settings = ScriptableObject.CreateInstance<LogConfig>();
            _folder = Path.Combine(Path.GetTempPath(), "spellbound-file-sink-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteFolder() {
            _second?.Dispose();
            _first?.Dispose();
            _suspension.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
            LogBootstrap.ProcessName = _processNameBefore;

            if (Directory.Exists(_folder)) {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void TheLogFilePathNamesTheNewestOpenFileAndIsNullOnceEveryFileCloses() {
            Assert.IsNull(LogBootstrap.LogFilePath, "A file sink was already open.");

            _first = Open("first");
            Assert.AreEqual(_first.FilePath, LogBootstrap.LogFilePath);
            _second = Open("second");
            Assert.AreEqual(_second.FilePath, LogBootstrap.LogFilePath);

            _second.Dispose();
            Assert.AreEqual(_first.FilePath, LogBootstrap.LogFilePath);
            _first.Dispose();
            Assert.IsNull(LogBootstrap.LogFilePath);
        }

        private FileSink Open(string processName) {
            LogBootstrap.ProcessName = processName;
            var sink = new FileSink(_folder);
            sink.Initialize(_settings);
            Assert.AreEqual(Path.Combine(_folder, "spellbound." + processName + ".log"), sink.FilePath);
            return sink;
        }
    }
}
