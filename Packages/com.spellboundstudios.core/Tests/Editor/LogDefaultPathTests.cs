// Copyright (c) Spellbound Studios. All rights reserved.
#define SPELLBOUND_LOG_WARNING
#define SPELLBOUND_LOG_INFO
#define SPELLBOUND_LOG_DEBUG

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Logging;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class LogDefaultPathTests {
        [Test]
        public void AWarningWithNoSinkReachesUnityConsoleAsAWarning() {
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("a warning before any sink")));

            WithNoSinkRegistered(() => Log.Warn("a warning before any sink"));

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AnErrorWithNoSinkReachesUnityConsoleAsAnError() {
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape("an error before any sink")));

            WithNoSinkRegistered(() => Log.Error("an error before any sink"));

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void InfoAndDebugWithNoSinkPrintNothing() {
            WithNoSinkRegistered(() => {
                Log.Info("an info line before any sink");
                Log.Debug("a debug line before any sink");
            });

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ARegisteredSinkTakesTheWarningAndUnityConsoleGetsNothing() {
            var sink = new RecordingLogSink(LogLevel.Verbose);

            WithNoSinkRegistered(() => {
                using (Log.AddScopedSink(sink, null, LogLevel.Verbose))
                    Log.Warn("a warning for the registered sink");
            });

            Assert.AreEqual(1, sink.Count);
            Assert.IsTrue(sink.Contains(LogLevel.Warning, "a warning for the registered sink"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ASuspensionSilencesTheWarningAndTheError() {
            WithNoSinkRegistered(() => {
                using (Log.SuspendSinks()) {
                    Log.Warn("a warning while the sinks are suspended");
                    Log.Error("an error while the sinks are suspended");
                }
            });

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AWarningWithNoSinkCarriesItsSourceAndContextToUnityConsole() {
            var context = new Texture2D(1, 1);
            var handler = new RecordingLogHandler();

            try {
                WithNoSinkRegistered(() => {
                    var previous = Debug.unityLogger.logHandler;
                    Debug.unityLogger.logHandler = handler;

                    try {
                        Log.Warn("a warning about one object", context);
                    }
                    finally {
                        Debug.unityLogger.logHandler = previous;
                    }
                });

                Assert.AreEqual(1, handler.Lines.Count);
                Assert.AreEqual(LogType.Warning, handler.Lines[0].Type);
                Assert.AreSame(context, handler.Lines[0].Context);
                StringAssert.Contains("[" + nameof(LogDefaultPathTests) + ".", handler.Lines[0].Text);
                StringAssert.Contains("a warning about one object", handler.Lines[0].Text);
            }
            finally {
                Object.DestroyImmediate(context);
            }
        }

        [Test]
        public void ASecondDisposeOfASuspensionLeavesTheOuterSuspensionOpen() {
            WithNoSinkRegistered(() => {
                using (Log.SuspendSinks()) {
                    var inner = Log.SuspendSinks();
                    inner.Dispose();
                    inner.Dispose();

                    Log.Warn("a warning while the outer suspension is open");
                }
            });

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AppliedLogSettingsWithNoEnabledSinkLeaveUnityConsoleSilent() {
            var settings = ScriptableObject.CreateInstance<LogConfig>();
            settings.globalLevel = LogLevel.Verbose;
            var captureStartedBefore = UnityLogCapture.IsStarted;
            var captureLevelBefore = UnityLogCapture.MinimumLevel;

            try {
                using (CoreKit.Settings.Override(settings)) {
                    InvokeLogBootstrap("Initialize");
                    Log.Warn("a warning under log settings with no enabled sink");
                }
            }
            finally {
                InvokeLogBootstrap("OnPlayModeStateChanged", PlayModeStateChange.EnteredEditMode);
                UnityLogCapture.Start(captureLevelBefore);

                if (!captureStartedBefore)
                    UnityLogCapture.Stop();

                Object.DestroyImmediate(settings);
            }

            LogAssert.NoUnexpectedReceived();
        }

        private static void InvokeLogBootstrap(string methodName, params object[] arguments) {
            var method = typeof(LogBootstrap).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method, "The log bootstrap has no " + methodName + ".");
            method.Invoke(null, arguments.Length == 0 ? null : arguments);
        }

        private static void WithNoSinkRegistered(Action body) {
            Log.ClearSinks();
            Log.SettingsApplied = false;

            try {
                body();
            }
            finally {
                LogBootstrap.RegisterEditModeSink();
            }
        }

        private sealed class RecordingLogHandler : ILogHandler {
            public readonly List<(LogType Type, Object Context, string Text)> Lines = new();

            public void LogFormat(LogType logType, Object context, string format, params object[] args) {
                Lines.Add((logType, context, string.Format(format, args)));
            }

            public void LogException(Exception exception, Object context) {
                Lines.Add((LogType.Exception, context, exception.Message));
            }
        }
    }
}
