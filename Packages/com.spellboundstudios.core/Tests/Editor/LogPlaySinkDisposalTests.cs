// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class LogPlaySinkDisposalTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private SettingsLookupState _lookup;
        private Log.SinkSuspension _suspension;
        private ILogSink _editModeSinkBefore;
        private bool _captureStartedBefore;
        private LogLevel _captureLevelBefore;
        private bool _noticeShownBefore;
        private LogConfig _settings;

        [SetUp]
        public void SuspendLogging() {
            _editModeSinkBefore = LogBootstrap.EditModeSink;
            _captureStartedBefore = UnityLogCapture.IsStarted;
            _captureLevelBefore = UnityLogCapture.MinimumLevel;
            _noticeShownBefore = SessionState.GetBool(LogBootstrap.NoSettingsNoticeSessionKey, false);
            _suspension = Log.SuspendSinks();
            _lookup = new SettingsLookupState(true);
            DisposableSettingsSink.Created.Clear();
            _settings = ScriptableObject.CreateInstance<LogConfig>();
            _settings.sinks = new[] {
                new SinkEntry {
                    qualifiedTypeName = typeof(DisposableSettingsSink).AssemblyQualifiedName,
                    displayName = nameof(DisposableSettingsSink),
                    enabled = true,
                    filterLevel = LogLevel.Verbose
                }
            };
        }

        [TearDown]
        public void RestoreLogging() {
            ReturnToEditMode();
            Log.ClearSinks();
            _suspension.Dispose();
            typeof(LogBootstrap).GetProperty(nameof(LogBootstrap.EditModeSink)).SetValue(null, _editModeSinkBefore);
            UnityLogCapture.Start(_captureLevelBefore);

            if (!_captureStartedBefore) {
                UnityLogCapture.Stop();
            }

            _lookup.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
            SessionState.SetBool(LogBootstrap.NoSettingsNoticeSessionKey, _noticeShownBefore);
        }

        [Test]
        public void ReturningToEditModeDisposesTheSinksThePlaySessionCreated() {
            using (CoreKit.Settings.Override(_settings)) {
                StartPlaySession();
                Assert.AreEqual(1, DisposableSettingsSink.Created.Count);

                ReturnToEditMode();

                Assert.IsTrue(DisposableSettingsSink.Created[0].Disposed, "The play session's sink was left open.");
            }
        }

        [Test]
        public void ANewPlaySessionDisposesThePreviousSessionsSinks() {
            using (CoreKit.Settings.Override(_settings)) {
                StartPlaySession();
                StartPlaySession();

                Assert.AreEqual(2, DisposableSettingsSink.Created.Count);
                Assert.IsTrue(DisposableSettingsSink.Created[0].Disposed, "The previous session's sink was left open.");
                Assert.IsFalse(DisposableSettingsSink.Created[1].Disposed);
            }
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

        public sealed class DisposableSettingsSink : ILogSink, IDisposable {
            public static readonly List<DisposableSettingsSink> Created = new List<DisposableSettingsSink>();

            public DisposableSettingsSink() {
                Created.Add(this);
            }

            public bool Disposed { get; private set; }

            public string DisplayName => nameof(DisposableSettingsSink);

            public void Initialize(LogConfig config) { }

            public void Emit(LogLevel level, string world, string source, string message, string member, int line,
                UnityEngine.Object context) { }

            public void Dispose() {
                Disposed = true;
            }
        }
    }
}
