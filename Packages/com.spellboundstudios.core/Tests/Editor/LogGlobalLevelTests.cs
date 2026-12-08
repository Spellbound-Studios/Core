// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class LogGlobalLevelTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private readonly List<LogConfig> _created = new List<LogConfig>();
        private SettingsLookupState _lookup;
        private Log.SinkSuspension _suspension;
        private ILogSink _editModeSinkBefore;
        private bool _captureStartedBefore;
        private LogLevel _captureLevelBefore;
        private bool _noticeShownBefore;

        [SetUp]
        public void AssignNoSettings() {
            _editModeSinkBefore = LogBootstrap.EditModeSink;
            _captureStartedBefore = UnityLogCapture.IsStarted;
            _captureLevelBefore = UnityLogCapture.MinimumLevel;
            _noticeShownBefore = SessionState.GetBool(LogBootstrap.NoSettingsNoticeSessionKey, false);
            SessionState.SetBool(LogBootstrap.NoSettingsNoticeSessionKey, true);
            _suspension = Log.SuspendSinks();
            _lookup = new SettingsLookupState(true);
            SettingsLookup.ReadStoredAssetsWith(_ => null);
        }

        [TearDown]
        public void RestoreSettings() {
            SettingsLookup.ReadStoredAssetsWith(global::Spellbound.Core.Settings.Editor.SettingsConfigObjects.Find);
            _lookup.Dispose();
            ReturnToEditMode();
            Log.ClearSinks();
            _suspension.Dispose();
            typeof(LogBootstrap).GetProperty(nameof(LogBootstrap.EditModeSink)).SetValue(null, _editModeSinkBefore);
            UnityLogCapture.Start(_captureLevelBefore);

            if (!_captureStartedBefore) {
                UnityLogCapture.Stop();
            }

            foreach (var settings in _created) {
                Object.DestroyImmediate(settings);
            }

            _created.Clear();
            SessionState.SetBool(LogBootstrap.NoSettingsNoticeSessionKey, _noticeShownBefore);
        }

        [Test]
        public void ASinkAtVerboseReceivesNoLineBelowTheGlobalLevelOfTheAssignedSettings() {
            var settings = SettingsAt(LogLevel.Warning);

            using (CoreKit.Settings.Override(settings)) {
                var sink = RecordingSinkAtVerbose(settings);

                EmitEveryLevel();

                CollectionAssert.AreEqual(new[] { "Warning", "Error" }, Messages(sink));
            }
        }

        [Test]
        public void APlaySessionStartedWithSettingsAtWarningDropsInfoLinesBeforeAnySink() {
            var settings = SettingsAt(LogLevel.Warning);

            using (CoreKit.Settings.Override(settings)) {
                StartPlaySession();
                var sink = RecordingSinkAtVerbose(settings);

                EmitEveryLevel();

                CollectionAssert.AreEqual(new[] { "Warning", "Error" }, Messages(sink));
            }
        }

        [Test]
        public void SettingsAtNoneStillLetErrorsThrough() {
            var settings = SettingsAt(LogLevel.None);

            using (CoreKit.Settings.Override(settings)) {
                var sink = RecordingSinkAtVerbose(settings);

                EmitEveryLevel();

                CollectionAssert.AreEqual(new[] { "Error" }, Messages(sink));
            }
        }

        [Test]
        public void WithNoSettingsAssignedEachSinkKeepsItsOwnLevel() {
            InitializeInEditor();
            var sink = RecordingSinkAtVerbose(CoreKit.Settings.Get<LogConfig>());

            EmitEveryLevel();

            CollectionAssert.AreEqual(new[] { "Verbose", "Debug", "Info", "Warning", "Error" }, Messages(sink));
        }

        private LogConfig SettingsAt(LogLevel level) {
            var settings = ScriptableObject.CreateInstance<LogConfig>();
            settings.globalLevel = level;
            _created.Add(settings);
            return settings;
        }

        private static RecordingLogSink RecordingSinkAtVerbose(LogConfig settings) {
            Log.ClearSinks();
            var sink = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(sink, settings, LogLevel.Verbose);
            return sink;
        }

        private static void EmitEveryLevel() {
            Log.Emit(LogLevel.Verbose, "Verbose");
            Log.Emit(LogLevel.Debug, "Debug");
            Log.Emit(LogLevel.Info, "Info");
            Log.Emit(LogLevel.Warning, "Warning");
            Log.Emit(LogLevel.Error, "Error");
            Log.ClearSinks();
        }

        private static string[] Messages(RecordingLogSink sink) {
            return sink.Entries.Select(entry => entry.Message).ToArray();
        }

        private static void StartPlaySession() {
            var start = typeof(LogBootstrap).GetMethod("Initialize", PrivateStatic);
            Assert.IsNotNull(start, "The log bootstrap has no play session start.");
            start.Invoke(null, null);
        }

        private static void InitializeInEditor() {
            var hook = typeof(LogBootstrap).GetMethod("InitializeInEditor", PrivateStatic);
            Assert.IsNotNull(hook, "The log bootstrap has no editor start.");
            hook.Invoke(null, null);
        }

        private static void ReturnToEditMode() {
            var hook = typeof(LogBootstrap).GetMethod("OnPlayModeStateChanged", PrivateStatic);
            Assert.IsNotNull(hook, "The log bootstrap has no play mode hook.");
            hook.Invoke(null, new object[] { PlayModeStateChange.EnteredEditMode });
        }
    }
}
