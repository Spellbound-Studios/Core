// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Settings;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class PreloadedSettingsBuildStepTests {
        private const string InputActionsTypeName = "UnityEngine.InputSystem.InputActionAsset, Unity.InputSystem";
        private const string SettingsFolder = "Assets/Settings";

        private ScriptableObject _actions;
        private PreloadTestSettings _assigned;
        private RetryTestSettings _otherAssigned;
        private SettingsManifest _manifest;
        private SettingsManifest _leftover;

        [SetUp]
        public void CreateTheActionsAssetTwoSettingsAssetsAndTwoManifests() {
            var actionsType = Type.GetType(InputActionsTypeName);
            Assert.IsNotNull(actionsType, "The Input System's actions asset type is not loaded.");
            _actions = ScriptableObject.CreateInstance(actionsType);
            _assigned = ScriptableObject.CreateInstance<PreloadTestSettings>();
            _otherAssigned = ScriptableObject.CreateInstance<RetryTestSettings>();
            _manifest = ScriptableObject.CreateInstance<SettingsManifest>();
            _leftover = ScriptableObject.CreateInstance<SettingsManifest>();
        }

        [TearDown]
        public void DestroyTheAssets() {
            Object.DestroyImmediate(_actions);
            Object.DestroyImmediate(_assigned);
            Object.DestroyImmediate(_otherAssigned);
            Object.DestroyImmediate(_manifest);
            Object.DestroyImmediate(_leftover);
        }

        [Test]
        public void DuringABuildTheListHoldsTheActionsAssetAndTheManifestOnceEach() {
            var preloaded = new List<Object> { _actions };

            Assert.IsTrue(PreloadedSettingsBuildStep.PrepareForBuild(preloaded, _manifest));

            CollectionAssert.AreEqual(new Object[] { _actions, _manifest }, preloaded);
        }

        [Test]
        public void AfterABuildTheListHoldsTheActionsAssetAlone() {
            var preloaded = new List<Object> { _actions };

            PreloadedSettingsBuildStep.PrepareForBuild(preloaded, _manifest);
            PreloadedSettingsBuildStep.RemoveAdded(preloaded, _manifest);

            CollectionAssert.AreEqual(new Object[] { _actions }, preloaded);
        }

        [Test]
        public void AnAssetAnotherStepAddsDuringTheBuildStaysForThatStepToRemove() {
            var preloaded = new List<Object>();

            PreloadedSettingsBuildStep.PrepareForBuild(preloaded, _manifest);
            preloaded.Add(_actions);
            PreloadedSettingsBuildStep.RemoveAdded(preloaded, _manifest);

            CollectionAssert.AreEqual(new Object[] { _actions }, preloaded);
        }

        [Test]
        public void AfterACancelledBuildTheNextBuildSweepsTheLeftoverManifestBeforeAdding() {
            var preloaded = new List<Object> { _actions, _leftover };

            PreloadedSettingsBuildStep.PrepareForBuild(preloaded, _manifest);
            PreloadedSettingsBuildStep.RemoveAdded(preloaded, _manifest);

            CollectionAssert.AreEqual(new Object[] { _actions }, preloaded,
                "The leftover manifest from the cancelled build was not swept.");
        }

        [Test]
        public void TheSweepRemovesEveryManifestAndSettingsAssetAndNothingElse() {
            var preloaded = new List<Object> { _assigned, _actions, _leftover };

            var swept = PreloadedSettingsBuildStep.SweepLeftovers(preloaded);

            Assert.AreEqual(2, swept);
            CollectionAssert.AreEqual(new Object[] { _actions }, preloaded);
        }

        [Test]
        public void RemovingTheAddedManifestLeavesAManifestItDidNotAdd() {
            var preloaded = new List<Object> { _actions };

            PreloadedSettingsBuildStep.PrepareForBuild(preloaded, _manifest);
            preloaded.Add(_leftover);

            Assert.IsTrue(PreloadedSettingsBuildStep.RemoveAdded(preloaded, _manifest));
            CollectionAssert.AreEqual(new Object[] { _actions, _leftover }, preloaded);
        }

        [Test]
        public void TheManifestListsEachAssignedAssetUnderItsKey() {
            var entries = new[] {
                new SettingsManifestEntry(typeof(PreloadTestSettings).FullName, _assigned),
                new SettingsManifestEntry(typeof(RetryTestSettings).FullName, _otherAssigned)
            };

            var manifest = PreloadedSettingsBuildStep.CreateManifest(entries);

            try {
                Assert.IsNotNull(manifest, "No manifest was made.");
                CollectionAssert.AreEqual(entries, manifest.Entries);
            }
            finally {
                Object.DestroyImmediate(manifest);
            }
        }

        [Test]
        public void ASecondEntryForOneKeyFailsTheBuild() {
            var key = typeof(PreloadTestSettings).FullName;
            var second = ScriptableObject.CreateInstance<PreloadTestSettings>();
            var entries = new[] { new SettingsManifestEntry(key, _assigned), new SettingsManifestEntry(key, second) };

            try {
                var failure =
                    Assert.Throws<BuildFailedException>(() => PreloadedSettingsBuildStep.CreateManifest(entries));
                StringAssert.Contains(key, failure.Message);
            }
            finally {
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void TheSavedManifestLivesInTheBuildFolderAndGoesWithItsFolder() {
            var settingsFolderExisted = AssetDatabase.IsValidFolder(SettingsFolder);
            var manifest = PreloadedSettingsBuildStep.CreateManifest(Array.Empty<SettingsManifestEntry>());

            PreloadedSettingsBuildStep.SaveManifest(manifest);
            var savedPath = AssetDatabase.GetAssetPath(manifest);
            PreloadedSettingsBuildStep.DeleteManifest();

            Assert.AreEqual(PreloadedSettingsBuildStep.ManifestPath, savedPath);
            Assert.IsFalse(AssetDatabase.IsValidFolder(PreloadedSettingsBuildStep.ManifestFolder),
                "The manifest's folder outlived the build.");
            Assert.AreEqual(settingsFolderExisted, AssetDatabase.IsValidFolder(SettingsFolder),
                "The build step left the settings folder other than it found it.");
        }

        [Test]
        public void SavingOverALeftoverManifestReplacesIt() {
            var leftover = PreloadedSettingsBuildStep.CreateManifest(Array.Empty<SettingsManifestEntry>());
            PreloadedSettingsBuildStep.SaveManifest(leftover);
            var manifest = PreloadedSettingsBuildStep.CreateManifest(Array.Empty<SettingsManifestEntry>());

            try {
                PreloadedSettingsBuildStep.SaveManifest(manifest);

                Assert.AreEqual(PreloadedSettingsBuildStep.ManifestPath, AssetDatabase.GetAssetPath(manifest));
                Assert.AreEqual(1, AssetDatabase.FindAssets("t:" + nameof(SettingsManifest),
                    new[] { PreloadedSettingsBuildStep.ManifestFolder }).Length);
            }
            finally {
                PreloadedSettingsBuildStep.DeleteManifest();
            }
        }
    }
}
