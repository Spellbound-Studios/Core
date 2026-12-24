// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Authoring.Editor {
    internal static class DefinitionReferences {
        private const string StoredElement = ".Array.data[";

        internal static string RevisionLinkRefusal(ScriptableObject asset, string folder) {
            var ownerPath = AssetDatabase.GetAssetPath(asset);
            var revisions = new SortedSet<string>(System.StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("l:" + DefinitionDrafts.RevisionLabel))
                revisions.Add(AssetDatabase.GUIDToAssetPath(guid));
            revisions.Remove(ownerPath);
            var targets = new Dictionary<StableId, ScriptableObject>();
            foreach (var path in revisions)
                AddIdentities(path);
            foreach (var (field, target, path) in ExternalLinks(asset, targets)) {
                if (DefinitionDrafts.IsMarkedRevision(target))
                    return field + " references another revision at " + path + "; point it to the original instead";
            }
            if (!DefinitionDrafts.IsMarkedRevision(asset))
                return null;
            targets.Clear();
            AddIdentities(ownerPath);
            if (AssetDatabase.IsValidFolder(folder))
                revisions.UnionWith(DefinitionAssets.FindInFolder(folder));
            revisions.Remove(ownerPath);
            foreach (var sourcePath in revisions) {
                var source = AssetDatabase.LoadMainAssetAtPath(sourcePath) as ScriptableObject;
                if (!DefinitionAssets.IsDefinition(source))
                    continue;
                foreach (var (field, _, path) in ExternalLinks(source, targets)) {
                    if (path == ownerPath)
                        return sourcePath + " / " + field + " references this revision at " + ownerPath
                               + "; point it to the original before approval";
                }
            }
            return null;

            void AddIdentities(string path) {
                foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path)) {
                    if (item is Registries.StableIdAsset part && !part.Id.IsNone)
                        targets[part.Id] = part;
                }
            }
        }

        internal static IEnumerable<DefinitionReference> OutsideFolder(ScriptableObject asset, string folder) {
            foreach (var (field, linked, path) in ExternalLinks(asset)) {
                if (ProjectPaths.IsInside(path, folder))
                    continue;
                var target = linked;
                if (AssetDatabase.IsSubAsset(target)) {
                    var owner = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;
                    if (DefinitionAssets.IsDefinition(owner))
                        target = owner;
                }
                if (DefinitionAssets.IsDefinition(target))
                    yield return new DefinitionReference(field, target, PackageLabel.Of(target.GetType()));
            }
        }

        private static IEnumerable<(string, ScriptableObject, string)> ExternalLinks(ScriptableObject asset,
            Dictionary<StableId, ScriptableObject> targets = null) {
            var ownerPath = AssetDatabase.GetAssetPath(asset);
            foreach (var link in Links(asset, ""))
                yield return link;
            if (!AssetDatabase.IsMainAsset(asset))
                yield break;
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(ownerPath)) {
                if (item == asset || !(item is Registries.StableIdAsset part))
                    continue;
                var identifier = GlobalObjectId.GetGlobalObjectIdSlow(part).targetObjectId;
                foreach (var link in Links(part, $"[{identifier}] {part.name}."))
                    yield return link;
            }

            IEnumerable<(string, ScriptableObject, string)> Links(ScriptableObject source, string prefix) {
                using var serialized = new SerializedObject(source);
                var property = serialized.GetIterator();
                var visited = new HashSet<long>();
                var descend = true;
                while (property.Next(descend)) {
                    descend = property.propertyType != SerializedPropertyType.ManagedReference ||
                              visited.Add(property.managedReferenceId);
                    ScriptableObject target;
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                        target = property.objectReferenceValue as ScriptableObject;
                    else if (targets != null && property.propertyType == SerializedPropertyType.Generic &&
                             !property.isArray && property.type == nameof(StableId) &&
                             property.boxedValue is StableId id && !id.IsNone) {
                        descend = false;
                        targets.TryGetValue(id, out target);
                    }
                    else
                        continue;
                    if (target == null || target == source)
                        continue;

                    var path = ProjectPaths.Normalize(AssetDatabase.GetAssetPath(target));

                    if (path.Length != 0 && path != ownerPath)
                        yield return (prefix + FieldName(property.propertyPath), target, path);
                }
            }
        }

        private static string FieldName(string propertyPath) {
            return propertyPath.Replace(StoredElement, "[");
        }
    }
}
