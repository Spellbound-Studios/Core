// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class MissingSettingsAssetTests {
        private static readonly string ConfigObjectKey = typeof(PreloadTestSettings).FullName;

        private AuthoringTestFolder _folder;
        private Log.SinkSuspension _suspension;
        private RecordingLogSink _log;

        [SetUp]
        public void StoreAnAssetInProjectSettingsAndDeleteIt() {
            _folder = new AuthoringTestFolder();
            var stored = ScriptableObject.CreateInstance<PreloadTestSettings>();
            var path = _folder.Path + "/DeletedPreloadSettings.asset";
            AssetDatabase.CreateAsset(stored, path);
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, stored, true);
            AssetDatabase.DeleteAsset(path);
            _suspension = Log.SuspendSinks();
            _log = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(_log, null, LogLevel.Verbose);
        }

        [TearDown]
        public void RemoveTheKey() {
            Log.ClearSinks();
            _suspension.Dispose();
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            _folder.Dispose();
        }

        [Test]
        public void TheKeyStillNamesTheDeletedAsset() {
            CollectionAssert.Contains(EditorBuildSettings.GetConfigObjectNames(), ConfigObjectKey);
        }

        [Test]
        public void AKeyHoldingAMissingAssetLogsOneWarningNamingTheTypeAndIsLeftOut() {
            var listed = PreloadedSettingsBuildStep.AssignedEntries();

            Assert.AreEqual(1, _log.CountOf(LogLevel.Warning), "The missing asset did not log one warning.");
            Assert.IsTrue(_log.Contains(LogLevel.Warning, ConfigObjectKey), "The warning does not name the type.");
            Assert.IsFalse(listed.Any(entry => entry.KeyTypeName == ConfigObjectKey),
                "The key holding a missing asset is listed for the build.");
        }
    }
}
