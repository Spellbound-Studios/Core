// Copyright (c) Spellbound Studios. All rights reserved.

using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsPageLogSettingsTests {
        private static readonly string Key = typeof(LogConfig).FullName;

        private SettingsLookupState _lookup;
        private Log.SinkSuspension _suspension;
        private ILogSink _editModeSinkBefore;
        private AuthoringTestFolder _folder;
        private Object _storedBefore;
        private ControlTestWindow _window;

        [SetUp]
        public void SuspendLogging() {
            _editModeSinkBefore = LogBootstrap.EditModeSink;
            _suspension = Log.SuspendSinks();
            _lookup = new SettingsLookupState(true);
            _folder = new AuthoringTestFolder();
            EditorBuildSettings.TryGetConfigObject(Key, out _storedBefore);
            EditorBuildSettings.RemoveConfigObject(Key);
        }

        [TearDown]
        public void RestoreLogging() {
            if (_window != null) {
                _window.Close();
                _window = null;
            }

            EditorBuildSettings.RemoveConfigObject(Key);

            if (_storedBefore != null) {
                EditorBuildSettings.AddConfigObject(Key, _storedBefore, true);
            }

            Log.ClearSinks();
            _suspension.Dispose();
            typeof(LogBootstrap).GetProperty(nameof(LogBootstrap.EditModeSink)).SetValue(null, _editModeSinkBefore);
            _folder.Dispose();
            _lookup.Dispose();
        }

        [Test]
        public void AssigningLogSettingsOnThePageSetsTheConsoleSinkLevelAtOnce() {
            var settings = ScriptableObject.CreateInstance<LogConfig>();
            settings.globalLevel = LogLevel.Warning;
            settings.sinks = new[] {
                new SinkEntry {
                    qualifiedTypeName = typeof(UnityConsoleSink).AssemblyQualifiedName,
                    displayName = nameof(UnityConsoleSink),
                    enabled = true,
                    filterLevel = LogLevel.Warning
                }
            };
            AssetDatabase.CreateAsset(settings, _folder.Path + "/Log Settings.asset");
            var page = new SettingsPage(new[] { typeof(LogConfig) }, SettingsTypes.OwnerOf);
            _window = ControlTestWindow.Open(page);
            var before = LogBootstrap.EditModeSink;

            page.Q<SettingsRow>().Q<ObjectField>(className: SettingsPage.AssignClassName).value = settings;

            Assert.AreNotSame(before, LogBootstrap.EditModeSink, "The log did not take the assigned settings.");
            var registered = (Log.RegisteredSink[])typeof(Log)
                .GetField("_sinks", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Assert.AreEqual(1, registered.Length);
            Assert.AreSame(LogBootstrap.EditModeSink, registered[0].Sink);
            Assert.AreEqual(LogLevel.Warning, registered[0].FilterLevel);
        }
    }
}
