// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;

namespace Spellbound.Core.Editor.Tests {
    public class LoggerPlaySessionResetTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private Log.SinkSuspension _suspension;
        private ILogSink _editModeSinkBefore;
        private bool _captureStartedBefore;
        private LogLevel _captureLevelBefore;
        private IGameConsoleOutput _gameConsoleOutputBefore;

        [SetUp]
        public void SuspendLogging() {
            _editModeSinkBefore = LogBootstrap.EditModeSink;
            _captureStartedBefore = UnityLogCapture.IsStarted;
            _captureLevelBefore = UnityLogCapture.MinimumLevel;
            _gameConsoleOutputBefore = GameConsoleSink.Output;
            _suspension = Log.SuspendSinks();
        }

        [TearDown]
        public void RestoreLogging() {
            Log.ClearSinks();
            _suspension.Dispose();
            GameConsoleSink.Output = _gameConsoleOutputBefore;
            typeof(LogBootstrap).GetProperty(nameof(LogBootstrap.EditModeSink)).SetValue(null, _editModeSinkBefore);
            UnityLogCapture.Start(_captureLevelBefore);

            if (!_captureStartedBefore) {
                UnityLogCapture.Stop();
            }
        }

        [Test]
        public void APlaySessionResetRemovesEverySink() {
            Log.AddSink(new SilentSink(), null, LogLevel.Verbose);
            Assert.AreEqual(1, RegisteredSinkCount());

            ResetForPlaySession();

            Assert.AreEqual(0, RegisteredSinkCount(), "The play session reset kept a registered sink.");
        }

        [Test]
        public void APlaySessionResetStopsTheUnityLogCaptureAndRestoresItsLevel() {
            UnityLogCapture.Start(LogLevel.Warning);

            ResetForPlaySession();

            Assert.IsFalse(UnityLogCapture.IsStarted, "The play session reset kept capturing Unity's log.");
            Assert.AreEqual(LogLevel.Error, UnityLogCapture.MinimumLevel,
                "The play session reset kept the previous session's capture level.");
        }

        [Test]
        public void APlaySessionResetForgetsTheEditModeSink() {
            LogBootstrap.RegisterEditModeSink();
            Assert.IsNotNull(LogBootstrap.EditModeSink);

            ResetForPlaySession();

            Assert.IsNull(LogBootstrap.EditModeSink, "The play session reset kept the edit-mode sink.");
        }

        [Test]
        public void APlaySessionResetForgetsTheGameConsoleOutput() {
            GameConsoleSink.Output = new SilentOutput();

            ResetForPlaySession();

            Assert.IsNull(GameConsoleSink.Output, "The play session reset kept the previous session's output.");
        }

        private static void ResetForPlaySession() {
            var reset = typeof(LogBootstrap).GetMethod("Reset", PrivateStatic);
            Assert.IsNotNull(reset, "The log bootstrap has no play session reset.");
            reset.Invoke(null, null);
        }

        private static int RegisteredSinkCount() {
            var sinks = typeof(Log).GetField("_sinks", PrivateStatic);
            Assert.IsNotNull(sinks);
            return ((Array)sinks.GetValue(null)).Length;
        }

        private sealed class SilentSink : ILogSink {
            public string DisplayName => nameof(SilentSink);

            public void Initialize(LogConfig config) { }

            public void Emit(LogLevel level, string source, string message, string member, int line,
                UnityEngine.Object context) { }
        }

        private sealed class SilentOutput : IGameConsoleOutput {
            public void PrintLine(string message) { }

            public void PrintError(string message) { }
        }
    }
}
