// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class LogSettingsBootstrapTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private const string NoSettingsLine =
            "No log settings assigned. Using defaults. Assign one under Project Settings > Spellbound.";

        private readonly List<string> _logLines = new();
        private readonly List<Object> _created = new();
        private SettingsLookupState _lookup;
        private Log.SinkSuspension _suspension;
        private ILogSink _editModeSinkBefore;
        private bool _captureStartedBefore;
        private LogLevel _captureLevelBefore;
        private string _folder;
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
            RecordedSettingsSink.Initialized.Clear();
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

            SettingsLookup.ReadStoredAssetsWith(global::Spellbound.Core.Settings.Editor.SettingsConfigObjects.Find);
            _lookup.Dispose();

            if (_folder != null) {
                AssetDatabase.DeleteAsset(_folder);
            }

            foreach (var created in _created) {
                if (created != null) {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            SessionState.SetBool(LogBootstrap.NoSettingsNoticeSessionKey, _noticeShownBefore);
        }

        [Test]
        public void AnAssignedLogSettingsAssetAtWarningRegistersItsSinksAtWarning() {
            var settings = LogSettingsAt(LogLevel.Warning, SinkEntryFor<RecordedSettingsSink>(LogLevel.Warning));

            using (CoreKit.Settings.Override(settings)) {
                StartPlaySession();

                var registered = RegisteredSinks();
                Assert.AreEqual(1, registered.Length, "The play session did not register exactly the assigned sinks.");
                Assert.IsInstanceOf<RecordedSettingsSink>(registered[0].Sink);
                Assert.AreEqual(LogLevel.Warning, registered[0].FilterLevel);
                CollectionAssert.AreEqual(new[] { settings }, RecordedSettingsSink.Initialized);
                CollectionAssert.DoesNotContain(_logLines, "Log: " + NoSettingsLine);
            }
        }

        [Test]
        public void ThePlaySessionStartsOnceAssembliesAndPreloadedAssetsAreLoaded() {
            var attribute = StartMethod().GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();

            Assert.IsNotNull(attribute, "The log bootstrap does not run when a play session starts.");
            Assert.AreEqual(RuntimeInitializeLoadType.AfterAssembliesLoaded, attribute.loadType);
        }

        [Test]
        public void WithNoLogSettingsAssignedOneLineSaysSoAndTheLogRunsAtWarningToTheConsole() {
            AssertNoLogSettingsAssigned();
            Assert.AreEqual(0, LogSettingsPathsUnderAssets().Count, "The project already holds a log settings asset.");

            StartPlaySession();

            Assert.AreEqual(1, _logLines.FindAll(line => line == "Log: " + NoSettingsLine).Count,
                string.Join("\n", _logLines));
            var registered = RegisteredSinks();
            Assert.AreEqual(1, registered.Length);
            Assert.IsInstanceOf<UnityConsoleSink>(registered[0].Sink);
            Assert.AreEqual(LogLevel.Warning, registered[0].FilterLevel);
            Assert.IsFalse(UnityLogCapture.IsStarted);
        }

        [Test]
        public void WithOneLogSettingsAssetUnderAssetsTheLineNamesItsPath() {
            AssertNoLogSettingsAssigned();
            Assert.AreEqual(0, LogSettingsPathsUnderAssets().Count, "The project already holds a log settings asset.");
            _folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "LogSettingsNotice"));
            var path = _folder + "/LogConfig.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<LogConfig>(), path);

            StartPlaySession();

            var expected = "Log: " + NoSettingsLine + " The project has one at " + path + ".";
            Assert.AreEqual(1, _logLines.FindAll(line => line == expected).Count, string.Join("\n", _logLines));
            Assert.AreEqual(1, _logLines.FindAll(line => line.Contains(NoSettingsLine)).Count);
        }

        [Test]
        public void AssigningLogSettingsInEditModeSetsTheConsoleSinkLevelAtOnce() {
            var settings = LogSettingsAt(LogLevel.Warning, SinkEntryFor<UnityConsoleSink>(LogLevel.Warning));
            var before = LogBootstrap.EditModeSink;

            using (CoreKit.Settings.Override(settings)) {
                Assert.AreNotSame(before, LogBootstrap.EditModeSink, "The edit-mode sink did not take the new asset.");
                AssertOnlyRegistered(LogBootstrap.EditModeSink, LogLevel.Warning);
            }

            AssertOnlyRegistered(LogBootstrap.EditModeSink, LogLevel.Verbose);
        }

        [Test]
        public void AssigningLogSettingsDuringPlaySetsTheSinkLevelsAtOnce() {
            StartPlaySession();
            var settings = LogSettingsAt(LogLevel.Warning, SinkEntryFor<RecordedSettingsSink>(LogLevel.Warning));

            using (CoreKit.Settings.Override(settings)) {
                var registered = RegisteredSinks();
                Assert.AreEqual(1, registered.Length);
                Assert.IsInstanceOf<RecordedSettingsSink>(registered[0].Sink);
                Assert.AreEqual(LogLevel.Warning, registered[0].FilterLevel);
                Assert.IsNull(LogBootstrap.EditModeSink);
            }

            var restored = RegisteredSinks();
            Assert.AreEqual(1, restored.Length);
            Assert.IsInstanceOf<UnityConsoleSink>(restored[0].Sink);
            Assert.AreEqual(LogLevel.Warning, restored[0].FilterLevel);
            Assert.AreEqual(1, _logLines.FindAll(line => line.Contains(NoSettingsLine)).Count);
        }

        [Test]
        public void AnAssetStoredAfterTheEditModeSinkRegisteredSetsItsLevelWhenTheReaderAttaches() {
            var stored = LogSettingsAt(LogLevel.Warning, SinkEntryFor<UnityConsoleSink>(LogLevel.Warning));
            InitializeInEditor();
            AssertOnlyRegistered(LogBootstrap.EditModeSink, LogLevel.Verbose);

            SettingsLookup.ReadStoredAssetsWith(type => type == typeof(LogConfig) ? stored : null);

            AssertOnlyRegistered(LogBootstrap.EditModeSink, LogLevel.Warning);
        }

        [Test]
        public void TheCreateMenuMakesALogSettingsAsset() {
            var menu = typeof(LogConfig).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.IsNotNull(menu);
            Assert.AreEqual("Spellbound/Log Config", menu.menuName);
            Assert.AreEqual("LogConfig", menu.fileName);
            Assert.IsTrue(typeof(SettingsAsset).IsAssignableFrom(typeof(LogConfig)),
                "A log config is not a settings asset.");
            _folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "LogSettingsCreate"));
            var path = _folder + "/" + menu.fileName + ".asset";

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance(typeof(LogConfig)), path);

            var loaded = AssetDatabase.LoadAssetAtPath<SettingsAsset>(path);
            Assert.IsInstanceOf<LogConfig>(loaded);
            Assert.AreEqual(LogLevel.Error, ((LogConfig)loaded).globalLevel);
        }

        private LogConfig LogSettingsAt(LogLevel level, SinkEntry sink) {
            var settings = ScriptableObject.CreateInstance<LogConfig>();
            settings.globalLevel = level;
            settings.sinks = new[] { sink };
            _created.Add(settings);
            return settings;
        }

        private static SinkEntry SinkEntryFor<TSink>(LogLevel filterLevel) where TSink : ILogSink {
            return new SinkEntry {
                qualifiedTypeName = typeof(TSink).AssemblyQualifiedName,
                displayName = typeof(TSink).Name,
                enabled = true,
                filterLevel = filterLevel
            };
        }

        private static void AssertNoLogSettingsAssigned() {
            Assert.IsFalse(EditorBuildSettings.TryGetConfigObject(typeof(LogConfig).FullName, out LogConfig _),
                "The project already has log settings assigned.");
            Assert.IsFalse(CoreKit.Settings.TryGet(out LogConfig _));
        }

        private static void AssertOnlyRegistered(ILogSink sink, LogLevel filterLevel) {
            var registered = RegisteredSinks();
            Assert.AreEqual(1, registered.Length);
            Assert.AreSame(sink, registered[0].Sink);
            Assert.AreEqual(filterLevel, registered[0].FilterLevel);
        }

        private static List<string> LogSettingsPathsUnderAssets() {
            var paths = new List<string>();

            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(LogConfig), new[] { "Assets" })) {
                var path = AssetDatabase.GUIDToAssetPath(guid);

                if (typeof(LogConfig).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(path))) {
                    paths.Add(path);
                }
            }

            return paths;
        }

        private static MethodInfo StartMethod() {
            var start = typeof(LogBootstrap).GetMethod("Initialize", PrivateStatic);
            Assert.IsNotNull(start, "The log bootstrap has no play session start.");
            return start;
        }

        private static void StartPlaySession() {
            StartMethod().Invoke(null, null);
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

        private static Log.RegisteredSink[] RegisteredSinks() {
            var sinks = typeof(Log).GetField("_sinks", PrivateStatic);
            Assert.IsNotNull(sinks);
            return (Log.RegisteredSink[])sinks.GetValue(null);
        }

        private void RecordLogLine(string condition, string stackTrace, LogType type) {
            _logLines.Add(type + ": " + condition);
        }

        public sealed class RecordedSettingsSink : ILogSink {
            public static readonly List<LogConfig> Initialized = new();

            public string DisplayName => nameof(RecordedSettingsSink);

            public void Initialize(LogConfig config) {
                Initialized.Add(config);
            }

            public void Emit(LogLevel level, string world, string source, string message, string member, int line,
                Object context) { }
        }
    }
}
