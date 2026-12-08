// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class AssignedSettingsAssetsTests {
        private static readonly string ConfigObjectKey = typeof(PreloadTestSettings).FullName;
        private static readonly string BaseConfigObjectKey = typeof(ManifestBaseTestSettings).FullName;

        private AuthoringTestFolder _folder;
        private PreloadTestSettings _stored;

        [SetUp]
        public void StoreAnAssetInProjectSettings() {
            _folder = new AuthoringTestFolder();
            _stored = ScriptableObject.CreateInstance<PreloadTestSettings>();
            AssetDatabase.CreateAsset(_stored, _folder.Path + "/StoredPreloadSettings.asset");
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, _stored, true);
        }

        [TearDown]
        public void RemoveTheStoredAsset() {
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            EditorBuildSettings.RemoveConfigObject(BaseConfigObjectKey);
            _folder.Dispose();
        }

        [Test]
        public void TheAssetStoredInProjectSettingsIsListedUnderItsKey() {
            var listed = PreloadedSettingsBuildStep.AssignedEntries().Where(entry => entry.Asset == _stored).ToArray();

            Assert.AreEqual(1, listed.Length, "The stored asset is not listed once.");
            Assert.AreEqual(ConfigObjectKey, listed[0].KeyTypeName);
        }

        [Test]
        public void AnAssetStoredUnderAnotherTypesKeyIsNotListed() {
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            EditorBuildSettings.AddConfigObject(typeof(RetryTestSettings).FullName, _stored, true);

            try {
                Assert.IsFalse(PreloadedSettingsBuildStep.AssignedEntries().Any(entry => entry.Asset == _stored));
            }
            finally {
                EditorBuildSettings.RemoveConfigObject(typeof(RetryTestSettings).FullName);
            }
        }

        [Test]
        public void ASubclassAssetStoredUnderItsBaseTypeIsListedUnderTheBaseKey() {
            var derived = ScriptableObject.CreateInstance<ManifestDerivedTestSettings>();
            AssetDatabase.CreateAsset(derived, _folder.Path + "/StoredDerivedSettings.asset");
            EditorBuildSettings.AddConfigObject(BaseConfigObjectKey, derived, true);

            var listed = PreloadedSettingsBuildStep.AssignedEntries().Where(entry => entry.Asset == derived).ToArray();

            Assert.AreEqual(1, listed.Length, "The subclass asset is not listed once.");
            Assert.AreEqual(BaseConfigObjectKey, listed[0].KeyTypeName);
        }

        [Test]
        public void TheKeptDefaultIsNeverListed() {
            using var state = new SettingsLookupState(true);
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            var kept = CoreKit.Settings.Get<PreloadTestSettings>();

            var listed = PreloadedSettingsBuildStep.AssignedEntries();

            Assert.IsNotNull(kept, "No default was kept.");
            Assert.IsFalse(listed.Any(entry => entry.Asset == kept), "The kept default is listed for the build.");
        }
    }
}
