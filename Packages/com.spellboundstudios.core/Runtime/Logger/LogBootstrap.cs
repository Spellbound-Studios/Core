// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Settings;
using UnityEngine;

namespace Spellbound.Core.Logging {
    public static class LogBootstrap {
        private const string BootstrapSource = "LogBootstrap";

        private const string NoSettingsNotice =
                "No log settings assigned. Using defaults. Assign one under Project Settings > Spellbound.";

        internal const string NoSettingsNoticeSessionKey = "Spellbound.Core.Logging.NoSettingsNoticeShown";

        private static readonly List<ILogSink> PlaySinks = new List<ILogSink>();

        public static string ProcessName { get; set; }

        public static string LogFilePath => FileSink.NewestOpenFilePath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Initialize() {
#if UNITY_EDITOR
            _playSessionConfigured = true;
#endif
            CoreKit.Settings.Changed -= OnSettingsChanged;
            CoreKit.Settings.Changed += OnSettingsChanged;

            if (!CoreKit.Settings.TryGet(out LogConfig _) && FirstNoSettingsNotice())
                Debug.Log(NoSettingsLine());

            ConfigurePlaySinks();
        }

        private static void OnSettingsChanged(Type settingsType, SettingsAsset settings) {
            if (settingsType != typeof(LogConfig))
                return;

#if UNITY_EDITOR
            if (!_playSessionConfigured) {
                RegisterEditModeSink();
                return;
            }
#endif
            ConfigurePlaySinks();
        }

        private static void ConfigurePlaySinks() {
            Reset();
            ApplyLogSettings();

            if (!CoreKit.Settings.TryGet(out LogConfig config)) {
                AddPlaySink(new UnityConsoleSink(), CoreKit.Settings.Get<LogConfig>(), LogLevel.Warning);
                return;
            }

            RegisterEnabledSinks(config);

            if (config.captureUnityLog)
                UnityLogCapture.Start(config);
        }

        private static void ApplyLogSettings() {
            var applied = CoreKit.Settings.TryGet(out LogConfig config);
            Log.SettingsApplied = applied;
            Log.FloorLevel = applied ? config.globalLevel : LogLevel.Verbose;
        }

        private static bool FirstNoSettingsNotice() {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(NoSettingsNoticeSessionKey, false))
                return false;

            UnityEditor.SessionState.SetBool(NoSettingsNoticeSessionKey, true);
#endif
            return true;
        }

        private static string NoSettingsLine() {
#if UNITY_EDITOR
            var path = OnlyLogSettingsPathUnderAssets();

            if (path != null)
                return NoSettingsNotice + " The project has one at " + path + ".";
#endif
            return NoSettingsNotice;
        }

        private static void Reset() {
            UnityLogCapture.Reset();
            Log.ClearSinks();
            Log.SettingsApplied = false;
            DisposePlaySinks();
#if UNITY_EDITOR
            EditModeSink = null;
#endif
        }

        private static void AddPlaySink(ILogSink sink, LogConfig config, LogLevel filterLevel) {
            PlaySinks.Add(sink);
            Log.AddSink(sink, config, filterLevel);
        }

        private static void DisposePlaySinks() {
            foreach (var sink in PlaySinks) {
                if (sink is IDisposable disposable)
                    disposable.Dispose();
            }

            PlaySinks.Clear();
        }

#if UNITY_EDITOR
        private static readonly List<ILogSink> EditModeRegistrations = new List<ILogSink>();

        private static bool _playSessionConfigured;

        public static ILogSink EditModeSink { get; private set; }

        [UnityEditor.InitializeOnLoadMethod]
        private static void InitializeInEditor() {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            CoreKit.Settings.Changed -= OnSettingsChanged;
            CoreKit.Settings.Changed += OnSettingsChanged;

            if (!UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                RegisterEditModeSink();
        }

        private static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state) {
            if (state != UnityEditor.PlayModeStateChange.EnteredEditMode)
                return;

            _playSessionConfigured = false;
            UnityLogCapture.Stop();
            Log.ClearSinks();
            DisposePlaySinks();
            RegisterEditModeSink();
        }

        public static void RegisterEditModeSink() {
            ApplyLogSettings();

            if (EditModeSink != null)
                Log.RemoveSink(EditModeSink);

            var config = CoreKit.Settings.Get<LogConfig>();
            EditModeSink = new UnityConsoleSink();
            Log.AddSink(EditModeSink, config, EditModeFilterLevel(config, typeof(UnityConsoleSink)));

            foreach (var sink in EditModeRegistrations)
                AddEditModeRegistration(sink, config);
        }

        public static void RegisterEditModeSink(ILogSink sink) {
            if (sink == null)
                return;

            if (!EditModeRegistrations.Contains(sink))
                EditModeRegistrations.Add(sink);

            if (_playSessionConfigured || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            AddEditModeRegistration(sink, CoreKit.Settings.Get<LogConfig>());
        }

        public static void UnregisterEditModeSink(ILogSink sink) {
            if (sink == null)
                return;

            EditModeRegistrations.Remove(sink);
            Log.RemoveSink(sink);
        }

        private static void AddEditModeRegistration(ILogSink sink, LogConfig config) {
            Log.RemoveSink(sink);
            Log.AddSink(sink, config, EditModeFilterLevel(config, sink.GetType()));
        }

        private static LogLevel EditModeFilterLevel(LogConfig config, Type sinkType) {
            if (config == null || config.sinks == null)
                return LogLevel.Verbose;

            var sinkTypeName = sinkType.AssemblyQualifiedName;

            foreach (var entry in config.sinks) {
                if (string.Equals(entry.qualifiedTypeName, sinkTypeName, StringComparison.Ordinal))
                    return entry.filterLevel;
            }

            return LogLevel.Verbose;
        }

        private static string OnlyLogSettingsPathUnderAssets() {
            string found = null;

            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:" + nameof(LogConfig), new[] { "Assets" })) {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);

                if (!typeof(LogConfig).IsAssignableFrom(UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(path)))
                    continue;

                if (found != null && found != path)
                    return null;

                found = path;
            }

            return found;
        }
#endif

        private static void RegisterEnabledSinks(LogConfig config) {
            foreach (var entry in config.sinks) {
                if (!entry.enabled)
                    continue;

                var type = Type.GetType(entry.qualifiedTypeName);

                if (type == null) {
                    Debug.LogError(
                        $"[{BootstrapSource}] Could not resolve sink type '{entry.qualifiedTypeName}'. " +
                        "Was the assembly removed or renamed?"
                    );

                    continue;
                }

                try {
                    var sink = (ILogSink)Activator.CreateInstance(type);
                    AddPlaySink(sink, config, entry.filterLevel);
                }
                catch (Exception ex) {
                    Debug.LogError(
                        $"[{BootstrapSource}] Failed to instantiate sink '{entry.displayName}': {ex.Message}"
                    );
                }
            }
        }
    }
}
