// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class LogSettingsNoticeTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private const string NoSettingsLine =
            "No log settings assigned. Using defaults. Assign one under Project Settings > Spellbound.";

        private readonly List<string> _logLines = new List<string>();
        private SettingsLookupState _lookup;
        private Log.SinkSuspension _suspension;
        private ILogSink _editModeSinkBefore;
        private bool _captureStartedBefore;
        private LogLevel _captureLevelBefore;
        private bool _noticeShownBefore;

        [SetUp]
        public void SuspendLogging() {
            _editModeSinkBefore = LogBootstrap.EditModeSink;
            _captureStartedBefore = UnityLogCapture.IsStarted;
            _captureLevelBefore = UnityLogCapture.MinimumLevel;
            _noticeShownBefore = SessionState.GetBool(LogBootstrap.NoSettingsNoticeSessionKey, false);
            SessionState.EraseBool(LogBootstrap.NoSettingsNoticeSessionKey);
            _suspension = Log.SuspendSinks();
            _lookup = new SettingsLookupState(true);
            _logLines.Clear();
            Application.logMessageReceived += RecordLogLine;
        }

        [TearDown]
        public void RestoreLogging() {
            Application.logMessageReceived -= RecordLogLine;
            ReturnToEditMode();
            Log.ClearSinks();
            _suspension.Dispose();
            typeof(LogBootstrap).GetProperty(nameof(LogBootstrap.EditModeSink)).SetValue(null, _editModeSinkBefore);
            UnityLogCapture.Start(_captureLevelBefore);

            if (!_captureStartedBefore) {
                UnityLogCapture.Stop();
            }

            _lookup.Dispose();
            SessionState.SetBool(LogBootstrap.NoSettingsNoticeSessionKey, _noticeShownBefore);
        }

        [Test]
        public void TheMissingSettingsNoticeAppearsOnTheFirstPlayOfTheEditorSessionOnly() {
            Assert.IsFalse(CoreKit.Settings.TryGet(out LogConfig _), "The project already has log settings assigned.");

            StartPlaySession();
            ReturnToEditMode();
            StartPlaySession();
            ReturnToEditMode();
            StartPlaySession();

            Assert.AreEqual(1, _logLines.FindAll(line => line == "Log: " + NoSettingsLine).Count,
                string.Join("\n", _logLines));
        }

        private static void StartPlaySession() {
            var start = typeof(LogBootstrap).GetMethod("Initialize", PrivateStatic);
            Assert.IsNotNull(start, "The log bootstrap has no play session start.");
            start.Invoke(null, null);
        }

        private static void ReturnToEditMode() {
            var hook = typeof(LogBootstrap).GetMethod("OnPlayModeStateChanged", PrivateStatic);
            Assert.IsNotNull(hook, "The log bootstrap has no play mode hook.");
            hook.Invoke(null, new object[] { PlayModeStateChange.EnteredEditMode });
        }

        private void RecordLogLine(string condition, string stackTrace, LogType type) {
            _logLines.Add(type + ": " + condition);
        }
    }
}
