// Copyright (c) Spellbound Studios. All rights reserved.

using System.IO;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class OperationSettingsReloadTests {
        private const string ShortLimit = "maximumLineLength: 5";
        private static readonly string ConfigObjectKey = typeof(OperationSettings).FullName;

        private SettingsLookupState _state;
        private AuthoringTestFolder _folder;
        private Object _previouslyAssigned;

        [SetUp]
        public void AssignNoOperationSettings() {
            _state = new SettingsLookupState(true);
            _folder = new AuthoringTestFolder();

            if (EditorBuildSettings.TryGetConfigObject(ConfigObjectKey, out Object assigned)) {
                _previouslyAssigned = assigned;
                EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            }

            CoreKit.Operations.Settings = null;
        }

        [TearDown]
        public void RestoreTheAssignedOperationSettings() {
            CoreKit.Operations.Settings = null;
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);

            if (_previouslyAssigned != null) {
                EditorBuildSettings.AddConfigObject(ConfigObjectKey, _previouslyAssigned, true);
                _previouslyAssigned = null;
            }

            _folder.Dispose();
            _state.Dispose();
        }

        [Test]
        public void AnAssetChangedOnDiskAndReimportedIsReadByTheNextLine() {
            var path = AssignNewAsset();
            Assert.AreEqual(4096, CoreKit.Operations.Settings.maximumLineLength);
            StringAssert.StartsWith("succeeded: ", Run("core help"));

            WriteShortLimit(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            Assert.AreEqual(5, CoreKit.Operations.Settings.maximumLineLength);
            StringAssert.Contains("the maximum is set in OperationSettings (5)", Run("core help"));
        }

        [Test]
        public void DeletingTheAssetReturnsTheHostToTheDefaults() {
            var path = AssignNewAsset();
            WriteShortLimit(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            StringAssert.Contains("the maximum is set in OperationSettings (5)", Run("core help"));

            AssetDatabase.DeleteAsset(path);

            Assert.AreSame(OperationSettings.Load(), CoreKit.Operations.Settings);
            Assert.AreEqual(4096, CoreKit.Operations.Settings.maximumLineLength);
            StringAssert.StartsWith("succeeded: ", Run("core help"));
        }

        [Test]
        public void AHostWhoseSettingsATestSetKeepsThemWhenAnotherAssetIsImported() {
            var path = AssignNewAsset();
            var chosen = ScriptableObject.CreateInstance<OperationSettings>();
            chosen.maximumLineLength = 7;
            CoreKit.Operations.Settings = chosen;

            var unrelated = _folder.Path + "/Unrelated.txt";
            File.WriteAllText(unrelated, "unrelated");
            AssetDatabase.ImportAsset(unrelated, ImportAssetOptions.ForceUpdate);
            WriteShortLimit(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            Assert.AreSame(chosen, CoreKit.Operations.Settings);
            Object.DestroyImmediate(chosen);
        }

        [Test]
        public void AHostWithNoLoaderFollowsSettingsOverriddenAfterItsFirstRead() {
            var host = new OperationHost(new OperationCatalog(() => new[] { typeof(OperationHost).Assembly }), null);
            var kept = host.Settings;
            Assert.AreSame(OperationSettings.Load(), kept);
            var overriding = ScriptableObject.CreateInstance<OperationSettings>();

            try {
                using (CoreKit.Settings.Override(overriding)) {
                    Assert.AreSame(overriding, host.Settings);
                }

                Assert.AreSame(kept, host.Settings);
            }
            finally {
                Object.DestroyImmediate(overriding);
            }
        }

        [Test]
        public void AHostWithNoLoaderFollowsAnAssetAssignedAfterItsFirstRead() {
            var host = new OperationHost(new OperationCatalog(() => new[] { typeof(OperationHost).Assembly }), null);
            Assert.AreSame(OperationSettings.Load(), host.Settings);
            var asset = ScriptableObject.CreateInstance<OperationSettings>();
            AssetDatabase.CreateAsset(asset, _folder.Path + "/AssignedOperationSettings.asset");

            SettingsAssignments.Assign(typeof(OperationSettings), asset);

            Assert.AreSame(asset, host.Settings);
        }

        private string AssignNewAsset() {
            var asset = ScriptableObject.CreateInstance<OperationSettings>();
            var path = _folder.Path + "/ReloadedOperationSettings.asset";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, asset, true);
            Assert.AreSame(asset, CoreKit.Operations.Settings, "The host did not read the assigned asset.");
            return path;
        }

        private static void WriteShortLimit(string path) {
            var text = File.ReadAllText(path);
            StringAssert.Contains("maximumLineLength: 4096", text);
            File.WriteAllText(path, text.Replace("maximumLineLength: 4096", ShortLimit));
        }

        private static string Run(string line) {
            return CoreKit.Operations.Run(line, OperationCaller.Development(), ObservationContext.Discard).Result.Text;
        }
    }
}
