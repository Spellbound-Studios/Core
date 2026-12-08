// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class LogWorldTests {
        private const string Message = "a line from the server world";

        private readonly List<string> _console = new List<string>();
        private Log.SinkSuspension _suspension;
        private ObservationContext _server;
        private LogConfig _settings;
        private string _folder;
        private string _processNameBefore;

        [SetUp]
        public void SuspendLogging() {
            _processNameBefore = LogBootstrap.ProcessName;
            LogBootstrap.ProcessName = null;
            _suspension = Log.SuspendSinks();
            _server = CoreKit.Observations.CreateContext("server");
            _settings = ScriptableObject.CreateInstance<LogConfig>();
            _settings.processName = "world";
            _folder = Path.Combine(Path.GetTempPath(), "spellbound-log-world-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _console.Clear();
            Application.logMessageReceived += RecordConsoleLine;
        }

        [TearDown]
        public void RestoreLogging() {
            Application.logMessageReceived -= RecordConsoleLine;
            Log.ClearSinks();
            _suspension.Dispose();
            _server.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
            LogBootstrap.ProcessName = _processNameBefore;

            if (Directory.Exists(_folder)) {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void EverySinkIsToldTheWorldTheLineCameFrom() {
            var first = new WorldSink();
            var second = new WorldSink();
            Log.AddSink(first, _settings, LogLevel.Verbose);
            Log.AddSink(second, _settings, LogLevel.Verbose);

            Log.Emit(_server, LogLevel.Info, Message);

            CollectionAssert.AreEqual(new[] { "server" }, first.Worlds);
            CollectionAssert.AreEqual(new[] { "server" }, second.Worlds);
        }

        [Test]
        public void TheRecordingSinkKeepsTheWorldOfEachLine() {
            var sink = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(sink, _settings, LogLevel.Verbose);

            Log.Emit(_server, LogLevel.Info, Message);
            Log.Emit(LogLevel.Info, Message);

            var entries = sink.Entries;
            Assert.AreEqual(2, entries.Length);
            Assert.AreEqual("server", entries[0].World);
            Assert.AreEqual("editor", entries[1].World);
        }

        [Test]
        public void ALineWithNoWorldNamesTheEditor() {
            var sink = new WorldSink();
            Log.AddSink(sink, _settings, LogLevel.Verbose);

            Log.Emit(LogLevel.Info, Message);

            CollectionAssert.AreEqual(new[] { "editor" }, sink.Worlds);
        }

        [Test]
        public void TheConsoleLineNamesTheWorldBeforeTheCallSite() {
            Log.AddSink(new UnityConsoleSink(), _settings, LogLevel.Verbose);

            Log.Emit(_server, LogLevel.Info, Message);

            var expected = new Regex(@"^Log: \[server\] \[" + nameof(LogWorldTests) + @"\."
                                     + nameof(TheConsoleLineNamesTheWorldBeforeTheCallSite) + @":\d+\] "
                                     + Regex.Escape(Message) + "$");
            Assert.AreEqual(1, _console.FindAll(line => expected.IsMatch(line)).Count, string.Join("\n", _console));
        }

        [Test]
        public void TheFileLineNamesTheWorldRightAfterTheTimeStamp() {
            var file = new FileSink(_folder);
            Log.AddSink(file, _settings, LogLevel.Verbose);

            Log.Emit(_server, LogLevel.Info, Message);

            Log.RemoveSink(file);
            file.Dispose();
            var lines = File.ReadAllLines(Path.Combine(_folder, "spellbound.world.log"));
            var expected = new Regex(@"^\[\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}\] \[server\] \[Info\] \["
                                     + nameof(LogWorldTests) + @"\."
                                     + nameof(TheFileLineNamesTheWorldRightAfterTheTimeStamp) + @":\d+\] "
                                     + Regex.Escape(Message) + "$");
            Assert.AreEqual(1, lines.Length, string.Join("\n", lines));
            StringAssert.IsMatch(expected.ToString(), lines[0]);
        }

        private void RecordConsoleLine(string condition, string stackTrace, LogType type) {
            _console.Add(type + ": " + condition);
        }

        private sealed class WorldSink : ILogSink {
            public readonly List<string> Worlds = new List<string>();

            public string DisplayName => nameof(WorldSink);

            public void Initialize(LogConfig config) { }

            public void Emit(LogLevel level, string world, string source, string message, string member, int line,
                UnityEngine.Object context) {
                Worlds.Add(world);
            }
        }
    }
}
