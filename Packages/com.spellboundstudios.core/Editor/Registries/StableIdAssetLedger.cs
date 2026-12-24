// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Spellbound.Core.Authoring;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Logging;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Registries.Editor {
    [InitializeOnLoad]
    internal static class StableIdAssetLedger {
        private const string ReadKey = "Spellbound.Core.StableIdAssetLedger.IsRead";
        private const string RecordKey = "Spellbound.Core.StableIdAssetLedger.Record";
        private const string UnwritableKey = "Spellbound.Core.StableIdAssetLedger.Unwritable";
        private const string AssetFileExtension = ".asset";
        private const char LineBreak = '\n';

        private static readonly Dictionary<StableId, AssetObject> HolderOf = new();
        private static readonly Dictionary<AssetObject, StableId> IdOf = new();
        private static readonly HashSet<string> ReportedUnwritable = new(StringComparer.Ordinal);
        private static readonly HashSet<EntityId> AssignedUnwritten = new();
        private static readonly HashSet<EntityId> ChangedInValidation = new();
        private static bool _isRead;

        static StableIdAssetLedger() {
            StableIdAsset.KeepIdInEditor = KeepId;
            StableIdAsset.ChangedInValidationInEditor = WriteAtNextUpdate;

            if (!RestoreSession())
                EditorApplication.delayCall += ReadProjectWhenUnread;
        }

        internal static bool IsRead => _isRead;

        internal static void Receive(IReadOnlyList<string> importedPaths) {
            var arriving = new List<StableIdAsset>();

            foreach (var path in importedPaths)
                CollectStableIdAssets(path, arriving);

            if (arriving.Count == 0)
                return;

            var recordWasRead = _isRead;
            var arrivedNew = new HashSet<AssetObject>();

            Dictionary<string, Dictionary<StableId, StableId>> replacements = null;
            foreach (var asset in arriving) {
                var previous = asset.Id;
                var hasHolder = HolderOf.TryGetValue(previous, out var holder);
                Settle(asset, recordWasRead, arrivedNew);
                if (previous.IsNone || previous == asset.Id || !hasHolder)
                    continue;
                var path = AssetDatabase.GetAssetPath(asset);
                if (holder.Path == path || !AssetObject.TryOf(asset, out var copy) || !holder.SamePart(copy))
                    continue;
                replacements ??= new Dictionary<string, Dictionary<StableId, StableId>>();
                if (!replacements.TryGetValue(path, out var ids))
                    replacements.Add(path, ids = new Dictionary<StableId, StableId>());
                ids[previous] = asset.Id;
            }

            if (replacements != null) {
                foreach (var pair in replacements) {
                    var main = AssetDatabase.LoadMainAssetAtPath(pair.Key);
                    if (main is not IAuthoredDefinition || AssetDatabase.LoadAllAssetsAtPath(pair.Key).Length < 2)
                        continue;
                    foreach (var item in AssetDatabase.LoadAllAssetsAtPath(pair.Key)) {
                        if (item == main || item is StableIdAsset)
                            OwnedDefinitionAssets.RemapIdentities(item, pair.Value);
                    }
                }
            }

            WriteUnwritten();
            WriteSession();
        }

        internal static void ReadProject() {
            var found = new List<StableIdAsset>();

            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(StableIdAsset)))
                CollectStableIdAssets(AssetDatabase.GUIDToAssetPath(guid), found);

            foreach (var asset in found) {
                if (!AssetObject.TryOf(asset, out var self) || IdOf.ContainsKey(self))
                    continue;

                var path = AssetDatabase.GetAssetPath(asset);

                if (asset.Id.IsNone) {
                    if (!CanWriteIdAt(path)) {
                        ReportUnwritable(path, asset);

                        continue;
                    }

                    Assign(asset, MintUnheld());
                }

                IdOf[self] = asset.Id;

                if (HolderOf.TryGetValue(asset.Id, out var holder) && !holder.Equals(self))
                    Log.Error(SharedIdError(holder.Path, path, asset.Id), asset);
                else
                    HolderOf[asset.Id] = self;
            }

            _isRead = true;
            WriteUnwritten();
            WriteSession();
        }

        internal static bool RestoreSession() {
            foreach (var path in SessionState.GetString(UnwritableKey, string.Empty).Split(LineBreak)) {
                if (path.Length > 0)
                    ReportedUnwritable.Add(path);
            }

            if (!SessionState.GetBool(ReadKey, false))
                return false;

            foreach (var line in SessionState.GetString(RecordKey, string.Empty).Split(LineBreak)) {
                if (!AssetObject.TryParse(line, out var self, out var id))
                    continue;

                IdOf[self] = id;

                if (!HolderOf.ContainsKey(id))
                    HolderOf[id] = self;
            }

            _isRead = true;

            return true;
        }

        internal static void ForgetMemory() {
            HolderOf.Clear();
            IdOf.Clear();
            ReportedUnwritable.Clear();
            AssignedUnwritten.Clear();
            ChangedInValidation.Clear();
            _isRead = false;
        }

        internal static void ForgetSession() {
            SessionState.EraseBool(ReadKey);
            SessionState.EraseString(RecordKey);
            SessionState.EraseString(UnwritableKey);
        }

        internal static bool CanWriteIdAt(string path) => !DefinitionDrafts.IsInImmutablePackage(path);

        internal static void ReportUnwritable(string path, StableIdAsset asset) {
            if (!ReportedUnwritable.Add(path))
                return;

            SessionState.SetString(UnwritableKey, string.Join(LineBreak, ReportedUnwritable));
            Log.Error(UnwritableError(path), asset);
        }

        internal static string DuplicateWarning(string duplicatePath, string originalPath, StableId heldId,
            StableId newId) {
            return $"'{duplicatePath}' arrived holding the id {heldId} ({StoredText(heldId)} in the asset file), " +
                   $"which '{originalPath}' already holds, so it is a duplicate and now holds the new id {newId} " +
                   $"({StoredText(newId)}). '{originalPath}' keeps {heldId}.";
        }

        internal static string SharedIdError(string firstPath, string secondPath, StableId id) {
            return $"'{firstPath}' and '{secondPath}' both hold the id {id} ({StoredText(id)} in the asset file), " +
                   "and neither can be told to be the copy, so neither was changed. Keep the one other content " +
                   "refers to, then duplicate the other and delete it: the duplicate gets a new id.";
        }

        internal static string HeldIdWarning(string path, StableId heldId, StableId changedTo) {
            return $"'{path}' holds the id {heldId} for life, so the change to {changedTo} made in the editor was " +
                   "put back.";
        }

        internal static string UnwritableError(string path) {
            return $"'{path}' holds no id and is in a package this project cannot save, so no id was minted for " +
                   "it. The package's author must open it in the package's own project, where the id is minted " +
                   "and written to the file.";
        }

        private static string StoredText(StableId id) => "value: " + id.Value.ToString(CultureInfo.InvariantCulture);

        private static void ReadProjectWhenUnread() {
            if (!_isRead)
                ReadProject();
        }

        private static bool KeepId(StableIdAsset asset) {
            var path = AssetDatabase.GetAssetPath(asset);

            if (!CanWriteIdAt(path)) {
                if (asset.Id.IsNone)
                    ReportUnwritable(path, asset);

                return true;
            }

            if (!AssetObject.TryOf(asset, out var self) || !IdOf.TryGetValue(self, out var held))
                return false;

            if (asset.Id != held && !EditorApplication.isUpdating) {
                var changedTo = asset.Id;
                asset.AssignId(held);
                Log.Warn(HeldIdWarning(path, held, changedTo), asset);
            }

            return true;
        }

        private static void CollectStableIdAssets(string path, List<StableIdAsset> into) {
            var mainType = AssetDatabase.GetMainAssetTypeAtPath(path);

            if (mainType == null)
                return;

            if (!typeof(ScriptableObject).IsAssignableFrom(mainType) &&
                !path.EndsWith(AssetFileExtension, StringComparison.OrdinalIgnoreCase))
                return;

            foreach (var loaded in AssetDatabase.LoadAllAssetsAtPath(path)) {
                if (loaded is StableIdAsset asset)
                    into.Add(asset);
            }
        }

        private static void Settle(StableIdAsset asset, bool recordWasRead, HashSet<AssetObject> arrivedNew) {
            if (!AssetObject.TryOf(asset, out var self))
                return;

            var path = AssetDatabase.GetAssetPath(asset);
            var wasKnown = !recordWasRead || IdOf.ContainsKey(self);
            var id = asset.Id;

            if (id.IsNone) {
                if (!CanWriteIdAt(path)) {
                    ReportUnwritable(path, asset);

                    return;
                }

                Assign(asset, MintUnheld());
                Hold(self, asset.Id, wasKnown, arrivedNew);

                return;
            }

            if (!HolderOf.TryGetValue(id, out var holder) || holder.IsAt(self, path) || !holder.StillHolds(id)) {
                Hold(self, id, wasKnown, arrivedNew);

                return;
            }

            if (!wasKnown && !arrivedNew.Contains(holder)) {
                var newId = MintUnheld();
                Assign(asset, newId);
                if (path != OwnedDefinitionAssets.RevisionPath)
                    asset.RaiseDuplicated();
                Hold(self, newId, false, arrivedNew);
                Log.Warn(DuplicateWarning(path, holder.Path, id, newId), asset);

                return;
            }

            IdOf[self] = id;

            if (!wasKnown)
                arrivedNew.Add(self);

            Log.Error(SharedIdError(holder.Path, path, id), asset);
        }

        private static void Hold(AssetObject self, StableId id, bool wasKnown, HashSet<AssetObject> arrivedNew) {
            if (IdOf.TryGetValue(self, out var previous) && previous != id &&
                HolderOf.TryGetValue(previous, out var previousHolder) && previousHolder.Equals(self))
                HolderOf.Remove(previous);

            IdOf[self] = id;
            HolderOf[id] = self;

            if (!wasKnown)
                arrivedNew.Add(self);
        }

        private static void Forget(AssetObject self) {
            if (IdOf.TryGetValue(self, out var id) && HolderOf.TryGetValue(id, out var holder) &&
                holder.Equals(self))
                HolderOf.Remove(id);

            IdOf.Remove(self);
        }

        private static void WriteSession() {
            if (!_isRead)
                return;

            var record = new StringBuilder();
            var gone = new List<AssetObject>();

            foreach (var entry in IdOf) {
                if (string.IsNullOrEmpty(entry.Key.Path)) {
                    gone.Add(entry.Key);

                    continue;
                }

                entry.Key.AppendLine(record, entry.Value);
            }

            foreach (var self in gone)
                Forget(self);

            SessionState.SetString(RecordKey, record.ToString());
            SessionState.SetBool(ReadKey, true);
        }

        private static void Assign(StableIdAsset asset, StableId id) {
            asset.AssignId(id);
            AssignedUnwritten.Add(asset.GetEntityId());
        }

        private static void WriteAtNextUpdate(StableIdAsset asset) {
            ChangedInValidation.Add(asset.GetEntityId());
            EditorApplication.delayCall -= WriteUnwritten;
            EditorApplication.delayCall += WriteUnwritten;
        }

        private static void WriteUnwritten() {
            var writing = new List<EntityId>(AssignedUnwritten);

            foreach (var entityId in ChangedInValidation) {
                if (EditorUtility.EntityIdToObject(entityId) is StableIdAsset asset && !EditorUtility.IsDirty(asset))
                    writing.Add(entityId);
            }

            AssignedUnwritten.Clear();
            ChangedInValidation.Clear();

            foreach (var entityId in writing) {
                if (EditorUtility.EntityIdToObject(entityId) is not StableIdAsset asset ||
                    !CanWriteIdAt(AssetDatabase.GetAssetPath(asset)))
                    continue;

                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
        }

        private static StableId MintUnheld() {
            StableId minted;

            do {
                minted = StableId.Mint();
            } while (HolderOf.ContainsKey(minted));

            return minted;
        }

        private readonly struct AssetObject : IEquatable<AssetObject> {
            private const char Separator = ' ';

            private readonly string _guid;
            private readonly long _localId;

            private AssetObject(string guid, long localId) {
                _guid = guid;
                _localId = localId;
            }

            public string Path => AssetDatabase.GUIDToAssetPath(_guid);

            public static bool TryOf(StableIdAsset asset, out AssetObject assetObject) {
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var guid, out long localId)) {
                    assetObject = new AssetObject(guid, localId);

                    return true;
                }

                assetObject = default;

                return false;
            }

            public static bool TryParse(string line, out AssetObject assetObject, out StableId id) {
                assetObject = default;
                id = StableId.None;
                var parts = line.Split(Separator);

                if (parts.Length != 3 || parts[0].Length == 0 ||
                    !long.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                        out var localId) ||
                    !ulong.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                    return false;

                assetObject = new AssetObject(parts[0], localId);
                id = new StableId(value);

                return true;
            }

            public void AppendLine(StringBuilder record, StableId id) {
                record.Append(_guid).Append(Separator)
                    .Append(_localId.ToString(CultureInfo.InvariantCulture)).Append(Separator)
                    .Append(id.Value.ToString(CultureInfo.InvariantCulture)).Append(LineBreak);
            }

            public bool IsAt(AssetObject other, string otherPath) =>
                Equals(other) || (_localId == other._localId && Path == otherPath);

            internal bool SamePart(AssetObject other) => _localId == other._localId;

            public bool StillHolds(StableId id) {
                var path = Path;

                if (string.IsNullOrEmpty(path))
                    return false;

                foreach (var loaded in AssetDatabase.LoadAllAssetsAtPath(path)) {
                    if (loaded is StableIdAsset asset && TryOf(asset, out var found) && Equals(found))
                        return asset.Id == id;
                }

                return false;
            }

            public bool Equals(AssetObject other) =>
                _localId == other._localId && string.Equals(_guid, other._guid, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is AssetObject other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(_guid, _localId);
        }
    }
}
