// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.Logging;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Settings.Editor {
    internal sealed class PreloadedSettingsBuildStep : IPreprocessBuildWithContext, IPostprocessBuildWithContext {
        internal const int Order = 0;
        internal const string SettingsFolder = "Assets/Settings";
        internal const string ManifestFolder = SettingsFolder + "/Build";
        internal const string ManifestPath = ManifestFolder + "/SettingsManifest.asset";

        private static SettingsManifest _manifestForCurrentBuild;
        private static bool _settingsFolderMade;

        public int callbackOrder => Order;

        public void OnPreprocessBuild(BuildCallbackContext context) {
            var preloadedAssets = new List<Object>(PlayerSettings.GetPreloadedAssets());
            var countBefore = preloadedAssets.Count;
            var entries = AssignedEntries();
            _manifestForCurrentBuild = null;

            if (entries.Count == 0) {
                DeleteManifest();

                if (SweepLeftovers(preloadedAssets) > 0)
                    PlayerSettings.SetPreloadedAssets(preloadedAssets.ToArray());

                return;
            }

            var manifest = CreateManifest(entries);
            SaveManifest(manifest);

            if (PrepareForBuild(preloadedAssets, manifest) || preloadedAssets.Count != countBefore)
                PlayerSettings.SetPreloadedAssets(preloadedAssets.ToArray());

            _manifestForCurrentBuild = manifest;
        }

        public void OnPostprocessBuild(BuildCallbackContext context) {
            if (_manifestForCurrentBuild == null)
                return;

            var preloadedAssets = new List<Object>(PlayerSettings.GetPreloadedAssets());

            if (RemoveAdded(preloadedAssets, _manifestForCurrentBuild))
                PlayerSettings.SetPreloadedAssets(preloadedAssets.ToArray());

            _manifestForCurrentBuild = null;
            DeleteManifest();
        }

        internal static bool PrepareForBuild(List<Object> preloadedAssets, SettingsManifest manifest) {
            SweepLeftovers(preloadedAssets);

            if (manifest == null || preloadedAssets.Contains(manifest))
                return false;

            preloadedAssets.Add(manifest);
            return true;
        }

        internal static int SweepLeftovers(List<Object> preloadedAssets) =>
            preloadedAssets.RemoveAll(asset => asset is SettingsAsset || asset is SettingsManifest);

        internal static bool RemoveAdded(List<Object> preloadedAssets, SettingsManifest manifest) {
            var index = preloadedAssets.FindIndex(asset => ReferenceEquals(asset, manifest));

            if (index < 0)
                return false;

            preloadedAssets.RemoveAt(index);
            return true;
        }

        internal static List<SettingsManifestEntry> AssignedEntries() {
            var keys = new HashSet<string>(EditorBuildSettings.GetConfigObjectNames());
            var entries = new List<SettingsManifestEntry>();

            foreach (var settingsType in SettingsTypes.InProject()) {
                var key = settingsType.FullName;

                if (!keys.Contains(key))
                    continue;

                EditorBuildSettings.TryGetConfigObject(key, out Object stored);

                if (stored == null) {
                    Log.Emit(LogLevel.Warning, "The settings key " + key + " holds a missing asset, so the build "
                                               + "leaves it out and uses " + settingsType.Name + "'s defaults. "
                                               + "Assign an asset under Project Settings > Spellbound.");
                    continue;
                }

                var asset = SettingsConfigObjects.Find(settingsType);

                if (asset != null && EditorUtility.IsPersistent(asset))
                    entries.Add(new SettingsManifestEntry(key, asset));
            }

            return entries;
        }

        internal static SettingsManifest CreateManifest(IReadOnlyList<SettingsManifestEntry> entries) {
            var listed = new Dictionary<string, SettingsAsset>();

            foreach (var entry in entries) {
                if (listed.TryGetValue(entry.KeyTypeName, out var first)) {
                    throw new BuildFailedException("Two settings assets are assigned under " + entry.KeyTypeName
                                                   + ": '" + AssetName(first) + "' and '" + AssetName(entry.Asset)
                                                   + "'. A build carries one settings asset per settings type.");
                }

                listed.Add(entry.KeyTypeName, entry.Asset);
            }

            var manifest = ScriptableObject.CreateInstance<SettingsManifest>();
            manifest.List(entries);
            return manifest;
        }

        internal static void SaveManifest(SettingsManifest manifest) {
            if (!AssetDatabase.IsValidFolder(SettingsFolder)) {
                AssetDatabase.CreateFolder("Assets", SettingsFolder.Substring("Assets/".Length));
                _settingsFolderMade = true;
            }

            if (!AssetDatabase.IsValidFolder(ManifestFolder))
                AssetDatabase.CreateFolder(SettingsFolder, ManifestFolder.Substring(SettingsFolder.Length + 1));

            AssetDatabase.DeleteAsset(ManifestPath);
            AssetDatabase.CreateAsset(manifest, ManifestPath);
            AssetDatabase.SaveAssetIfDirty(manifest);
        }

        internal static void DeleteManifest() {
            AssetDatabase.DeleteAsset(ManifestPath);

            if (IsEmptyFolder(ManifestFolder))
                AssetDatabase.DeleteAsset(ManifestFolder);

            if (_settingsFolderMade && IsEmptyFolder(SettingsFolder))
                AssetDatabase.DeleteAsset(SettingsFolder);

            _settingsFolderMade = false;
        }

        private static bool IsEmptyFolder(string folder) =>
            AssetDatabase.IsValidFolder(folder) && AssetDatabase.FindAssets(string.Empty, new[] { folder }).Length == 0;

        private static string AssetName(Object asset) {
            if (asset == null)
                return "none";

            var path = AssetDatabase.GetAssetPath(asset);
            return string.IsNullOrEmpty(path) ? asset.name : path;
        }
    }
}
