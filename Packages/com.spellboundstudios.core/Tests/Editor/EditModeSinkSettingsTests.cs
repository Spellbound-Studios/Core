// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings;

namespace Spellbound.Core.Editor.Tests {
    public class EditModeSinkSettingsTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        private readonly List<ILogSink> _registered = new List<ILogSink>();
        private SettingsLookupState _lookup;
        private Log.SinkSuspension _suspension;
        private List<ILogSink> _registrationsBefore;

        [SetUp]
        public void AssignNoSettings() {
            _registrationsBefore = new List<ILogSink>();

            foreach (ILogSink sink in Registrations()) {
                _registrationsBefore.Add(sink);
            }

            _suspension = Log.SuspendSinks();
            _lookup = new SettingsLookupState(true);
            SettingsLookup.ReadStoredAssetsWith(_ => null);
        }

        [TearDown]
        public void RestoreSettings() {
            foreach (var sink in _registered) {
                LogBootstrap.UnregisterEditModeSink(sink);
            }

            _registered.Clear();
            Registrations().Clear();

            foreach (var sink in _registrationsBefore) {
                Registrations().Add(sink);
            }

            Log.ClearSinks();
            _suspension.Dispose();
            SettingsLookup.ReadStoredAssetsWith(global::Spellbound.Core.Settings.Editor.SettingsConfigObjects.Find);
            _lookup.Dispose();
        }

        [Test]
        public void ASinkThatReadsItsSettingsRegistersFromItsOwnCallWithNoSettingsAssigned() {
            Assert.IsFalse(CoreKit.Settings.TryGet(out LogConfig _), "The project has log settings assigned.");
            var sink = new SettingsReadingSink();
            _registered.Add(sink);

            LogBootstrap.RegisterEditModeSink(sink);

            Assert.IsNotNull(sink.Settings, "The sink was initialized with no settings.");
            Assert.AreEqual(LogConfig.DefaultFileQueueLimit, sink.QueueLimit);
            Assert.AreEqual(1, CountOf(sink), "The sink is not registered once.");
        }

        private static IList Registrations() {
            var field = typeof(LogBootstrap).GetField("EditModeRegistrations", PrivateStatic);
            Assert.IsNotNull(field, "The log bootstrap keeps no edit-mode registrations.");
            return (IList)field.GetValue(null);
        }

        private static int CountOf(ILogSink sink) {
            var sinks = typeof(Log).GetField("_sinks", PrivateStatic);
            Assert.IsNotNull(sinks);
            var count = 0;

            foreach (var registered in (Log.RegisteredSink[])sinks.GetValue(null)) {
                if (ReferenceEquals(registered.Sink, sink)) {
                    count++;
                }
            }

            return count;
        }

        private sealed class SettingsReadingSink : ILogSink {
            public LogConfig Settings;
            public int QueueLimit;

            public string DisplayName => nameof(SettingsReadingSink);

            public void Initialize(LogConfig config) {
                QueueLimit = config.fileQueueLimit;
                Settings = config;
            }

            public void Emit(LogLevel level, string world, string source, string message, string member, int line,
                UnityEngine.Object context) { }
        }
    }
}
