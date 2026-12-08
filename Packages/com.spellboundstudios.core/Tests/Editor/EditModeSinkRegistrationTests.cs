// Copyright (c) Spellbound Studios. All rights reserved.
#define SPELLBOUND_LOG_INFO

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEditor;

namespace Spellbound.Core.Editor.Tests {
    public class EditModeSinkRegistrationTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const string Line = "a line for a package's own edit-mode sink";

        private readonly List<ILogSink> _registered = new List<ILogSink>();
        private Log.SinkSuspension _suspension;
        private ILogSink _editModeSinkBefore;
        private List<ILogSink> _registrationsBefore;
        private bool _captureStartedBefore;
        private LogLevel _captureLevelBefore;

        [SetUp]
        public void SuspendLogging() {
            _editModeSinkBefore = LogBootstrap.EditModeSink;
            _registrationsBefore = new List<ILogSink>();

            foreach (ILogSink sink in Registrations()) {
                _registrationsBefore.Add(sink);
            }

            _captureStartedBefore = UnityLogCapture.IsStarted;
            _captureLevelBefore = UnityLogCapture.MinimumLevel;
            _suspension = Log.SuspendSinks();
        }

        [TearDown]
        public void RestoreLogging() {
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
            typeof(LogBootstrap).GetProperty(nameof(LogBootstrap.EditModeSink)).SetValue(null, _editModeSinkBefore);
            UnityLogCapture.Start(_captureLevelBefore);

            if (!_captureStartedBefore) {
                UnityLogCapture.Stop();
            }
        }

        [Test]
        public void ARegisteredSinkIsAddedBackBesideTheConsoleWhenTheEditorReturnsToEditMode() {
            var sink = Register();
            ResetForPlaySession();
            Assert.AreEqual(0, CountOf(sink), "The play session kept the edit-mode sink.");

            ReturnToEditMode();

            Assert.IsInstanceOf<UnityConsoleSink>(LogBootstrap.EditModeSink);
            Assert.AreEqual(1, CountOf(LogBootstrap.EditModeSink), "The console sink was not added back once.");
            Assert.AreEqual(1, CountOf(sink), "The registered sink was not added back once.");
            Assert.AreEqual(2, RegisteredSinks().Length);

            Log.Info(Line);

            CollectionAssert.AreEqual(new[] { Line }, sink.Lines);
        }

        [Test]
        public void RegisteringTwiceInARowKeepsTheSinkOnceAndEachLineArrivesOnce() {
            var sink = Register();
            LogBootstrap.RegisterEditModeSink(sink);

            Assert.AreEqual(1, CountOf(sink));

            Log.Info(Line);

            CollectionAssert.AreEqual(new[] { Line }, sink.Lines);
        }

        [Test]
        public void ASinkRegisteredBeforeTheBootstrapInitializesIsPresentOnce() {
            ReloadDomain();
            var sink = Register();

            InitializeInEditor();

            AssertPresentOnceBesideTheConsole(sink);
        }

        [Test]
        public void ASinkRegisteredAfterTheBootstrapInitializesIsPresentOnce() {
            ReloadDomain();
            InitializeInEditor();

            var sink = Register();

            AssertPresentOnceBesideTheConsole(sink);
        }

        [Test]
        public void AnUnregisteredSinkIsNotAddedBackAndReceivesNoFurtherLines() {
            var sink = Register();
            LogBootstrap.UnregisterEditModeSink(sink);

            ResetForPlaySession();
            ReturnToEditMode();

            Assert.AreEqual(0, CountOf(sink), "The unregistered sink was added back.");

            Log.Info(Line);

            CollectionAssert.IsEmpty(sink.Lines);
        }

        private LineSink Register() {
            var sink = new LineSink();
            _registered.Add(sink);
            LogBootstrap.RegisterEditModeSink(sink);
            return sink;
        }

        private static void AssertPresentOnceBesideTheConsole(ILogSink sink) {
            Assert.AreEqual(1, CountOf(sink), "The registered sink is not present exactly once.");
            Assert.IsInstanceOf<UnityConsoleSink>(LogBootstrap.EditModeSink);
            Assert.AreEqual(1, CountOf(LogBootstrap.EditModeSink), "The console sink is not present exactly once.");
            Assert.AreEqual(2, RegisteredSinks().Length);
        }

        private static void ReloadDomain() {
            Registrations().Clear();
            Log.ClearSinks();
            typeof(LogBootstrap).GetProperty(nameof(LogBootstrap.EditModeSink)).SetValue(null, null);
        }

        private static IList Registrations() {
            var field = typeof(LogBootstrap).GetField("EditModeRegistrations", PrivateStatic);
            Assert.IsNotNull(field, "The log bootstrap keeps no edit-mode registrations.");
            return (IList)field.GetValue(null);
        }

        private static void ResetForPlaySession() {
            Invoke("Reset");
        }

        private static void InitializeInEditor() {
            Invoke("InitializeInEditor");
        }

        private static void ReturnToEditMode() {
            var hook = typeof(LogBootstrap).GetMethod("OnPlayModeStateChanged", PrivateStatic);
            Assert.IsNotNull(hook, "The log bootstrap has no play mode hook.");
            hook.Invoke(null, new object[] { PlayModeStateChange.EnteredEditMode });
        }

        private static void Invoke(string name) {
            var method = typeof(LogBootstrap).GetMethod(name, PrivateStatic);
            Assert.IsNotNull(method, "The log bootstrap has no method " + name + ".");
            method.Invoke(null, null);
        }

        private static int CountOf(ILogSink sink) {
            var count = 0;

            foreach (var registered in RegisteredSinks()) {
                if (ReferenceEquals(registered.Sink, sink)) {
                    count++;
                }
            }

            return count;
        }

        private static Log.RegisteredSink[] RegisteredSinks() {
            var sinks = typeof(Log).GetField("_sinks", PrivateStatic);
            Assert.IsNotNull(sinks);
            return (Log.RegisteredSink[])sinks.GetValue(null);
        }

        private sealed class LineSink : ILogSink {
            public readonly List<string> Lines = new List<string>();

            public string DisplayName => nameof(LineSink);

            public void Initialize(LogConfig config) { }

            public void Emit(LogLevel level, string world, string source, string message, string member, int line,
                UnityEngine.Object context) {
                Lines.Add(message);
            }
        }
    }
}
