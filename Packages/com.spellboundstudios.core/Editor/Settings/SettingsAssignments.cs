// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Logging;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Settings.Editor {
    internal static class SettingsAssignments {
        internal const string DialogFolder = "Assets/Settings";

        private const string ConflictSessionKeyPrefix = "Spellbound.Core.SettingsAssignments.Conflict ";

        internal static SettingsAsset Assigned(Type settingsType) {
            return SettingsConfigObjects.Find(settingsType);
        }

        internal static void Assign(Type settingsType, SettingsAsset asset) {
            if (asset == null) {
                EditorBuildSettings.RemoveConfigObject(settingsType.FullName);
            }
            else {
                if (!settingsType.IsInstanceOfType(asset)) {
                    throw new ArgumentException("The asset '" + asset.name + "' is not a " + settingsType.FullName
                                                + ".", nameof(asset));
                }

                if (!EditorUtility.IsPersistent(asset)) {
                    throw new ArgumentException("The asset '" + asset.name + "' is not saved in the project.",
                        nameof(asset));
                }

                EditorBuildSettings.AddConfigObject(settingsType.FullName, asset, true);
            }

            SettingsLookup.RaiseChangedForStoredAsset(settingsType);
        }

        internal static SettingsAsset CreateAt(Type settingsType, string path) {
            var asset = (SettingsAsset)ScriptableObject.CreateInstance(settingsType);
            AssetDatabase.CreateAsset(asset, path);
            Assign(settingsType, asset);
            return asset;
        }

        internal static string PathFromDialog(Type settingsType) {
            var folderMade = false;

            if (!AssetDatabase.IsValidFolder(DialogFolder)) {
                AssetDatabase.CreateFolder("Assets", DialogFolder.Substring("Assets/".Length));
                folderMade = true;
            }

            var title = "Create " + ObjectNames.NicifyVariableName(settingsType.Name);
            var path = EditorUtility.SaveFilePanelInProject(title, settingsType.Name, "asset",
                "Choose where to save the new settings asset.", DialogFolder);

            if (string.IsNullOrEmpty(path) && folderMade && AssetDatabase.FindAssets(string.Empty,
                    new[] { DialogFolder }).Length == 0) {
                AssetDatabase.DeleteAsset(DialogFolder);
            }

            return path;
        }

        internal static string ConflictSessionKey(string oldKey, string newKey) {
            return ConflictSessionKeyPrefix + oldKey + " " + newKey;
        }

        internal static int MoveAssetsOfRenamedTypes(bool conflictWarnedOncePerSession) {
            var typeNames = SettingsTypes.FullNames();
            var moved = 0;

            foreach (var key in EditorBuildSettings.GetConfigObjectNames()) {
                if (typeNames.Contains(key) || !EditorBuildSettings.TryGetConfigObject(key, out Object stored)) {
                    continue;
                }

                if (!(stored is SettingsAsset asset)) {
                    continue;
                }

                var settingsType = asset.GetType();
                var newKey = settingsType.FullName;

                if (EditorBuildSettings.TryGetConfigObject(newKey, out Object holding) && holding != null
                    && holding != asset) {
                    WarnOfConflict(key, asset, newKey, holding, conflictWarnedOncePerSession);
                    continue;
                }

                EditorBuildSettings.AddConfigObject(newKey, asset, true);
                EditorBuildSettings.RemoveConfigObject(key);
                Log.Emit(LogLevel.Warning, "The settings asset '" + AssetDatabase.GetAssetPath(asset)
                                           + "' was assigned under " + key + ", which no longer names a settings type,"
                                           + " so it is now assigned under " + newKey + ".", asset);
                SettingsLookup.RaiseChangedForStoredAsset(settingsType);
                moved++;
            }

            return moved;
        }

        private static void WarnOfConflict(string oldKey, SettingsAsset asset, string newKey, Object holding,
            bool oncePerSession) {
            var sessionKey = ConflictSessionKey(oldKey, newKey);

            if (oncePerSession && SessionState.GetBool(sessionKey, false)) {
                return;
            }

            SessionState.SetBool(sessionKey, true);
            Log.Emit(LogLevel.Warning, "The settings asset '" + AssetDatabase.GetAssetPath(asset)
                                       + "' is assigned under " + oldKey + ", which no longer names a settings type,"
                                       + " but " + newKey + " already holds '" + AssetDatabase.GetAssetPath(holding)
                                       + "'. Both stay as they are: assign the one to keep under Project Settings > "
                                       + "Spellbound.", asset);
        }
    }
}
