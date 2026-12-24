// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using Spellbound.Core.Logging;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Authoring.Editor {
    [InitializeOnLoad]
    public static class DefinitionInspectorBanner {
        public const string InspectorWindowTypeName = "UnityEditor.InspectorWindow";
        public const string ElementName = "spellbound-definition-banner";
        public const string ClassName = "sb-definition-banner";
        public const string RunChecksText = "Run checks";
        public const string NotRunText = "Validation: not run yet";

        internal const string MainContainerClassName = "unity-inspector-main-container";

        private const string TrackerProperty = "tracker";
        private const string TrackerUnreadableSessionKey = "Spellbound.Core.DefinitionBanner.TrackerUnreadable";

        private static readonly HashSet<string> Pending = new HashSet<string>(StringComparer.Ordinal);
        private static BannerSchedule _schedule;

        static DefinitionInspectorBanner() {
            Selection.selectionChanged += RefreshAfterSelection;
            DefinitionReportCache.Changed += ShowChanged;
            ObjectChangeEvents.changesPublished += NoteChanges;
            EditorApplication.update += RunWhenStill;
            EditorApplication.delayCall += Refresh;
        }

        internal static BannerSchedule Schedule => _schedule ??= new BannerSchedule(
            ValidationSession.Settings.stillnessDelayMilliseconds, ValidationSession.Settings.checkBudgetMilliseconds,
            ValidationSession.DemotionsSessionKey);

        public static void Refresh() {
            foreach (var window in InspectorWindows()) {
                var root = window.rootVisualElement;

                if (root != null) {
                    Attach(root, InspectedAsset(window));
                }
            }
        }

        public static ScriptableObject InspectedAsset(EditorWindow inspector) {
            if (inspector == null) {
                return null;
            }

            var property = inspector.GetType()
                .GetProperty(TrackerProperty, BindingFlags.Instance | BindingFlags.Public);

            if (!(property?.GetValue(inspector) is ActiveEditorTracker tracker)) {
                WarnTrackerUnreadable();
                return Selection.activeObject as ScriptableObject;
            }

            foreach (var editor in tracker.activeEditors) {
                if (editor != null && !(editor.target is AssetImporter) && editor.target is ScriptableObject asset) {
                    return asset;
                }
            }

            return null;
        }

        private static void WarnTrackerUnreadable() {
            if (SessionState.GetBool(TrackerUnreadableSessionKey, false)) {
                return;
            }

            SessionState.SetBool(TrackerUnreadableSessionKey, true);
            Log.Warn("The Inspector of Unity " + Application.unityVersion + " has no readable editor tracker, so the"
                     + " definition banner shows the selected asset in every Inspector, a locked one included.");
        }

        internal static DefinitionBanner Attach(VisualElement inspectorRoot, ScriptableObject asset) {
            var banner = inspectorRoot.Q<DefinitionBanner>(ElementName);
            var path = asset != null ? AssetDatabase.GetAssetPath(asset) : null;

            if (!DefinitionAssets.IsDefinition(asset) || string.IsNullOrEmpty(path)) {
                banner?.RemoveFromHierarchy();
                return null;
            }

            if (banner != null && banner.Asset == asset) {
                return banner;
            }

            banner?.RemoveFromHierarchy();
            banner = new DefinitionBanner(asset);
            Host(inspectorRoot).Insert(0, banner);
            return banner;
        }

        internal static void ScheduleFirstRun(ScriptableObject asset, string path) {
            if (string.IsNullOrEmpty(path) || !Pending.Add(path)) {
                return;
            }

            EditorApplication.delayCall += () => {
                Pending.Remove(path);

                if (asset != null) {
                    RunChecks(asset);
                }
            };
        }

        private static void RefreshAfterSelection() {
            EditorApplication.delayCall += Refresh;
        }

        private static void ShowChanged(string path) {
            var attached = new List<DefinitionBanner>(DefinitionBanner.Attached);
            Refresh();

            foreach (var banner in attached) {
                if (banner.panel == null) {
                    continue;
                }

                if (path == null || string.Equals(banner.AssetPath, path, StringComparison.Ordinal)) {
                    banner.Show();
                }
            }
        }

        private static void NoteChanges(ref ObjectChangeEventStream stream) {
            for (var index = 0; index < stream.length; index++) {
                if (stream.GetEventType(index) != ObjectChangeKind.ChangeAssetObjectProperties) {
                    continue;
                }

                stream.GetChangeAssetObjectPropertiesEvent(index, out var change);

                foreach (var banner in DefinitionBanner.Attached) {
                    if (!string.IsNullOrEmpty(banner.AssetPath)
                        && AssetDatabase.GUIDFromAssetPath(banner.AssetPath) == change.guid) {
                        Schedule.Changed(banner.AssetPath, DateTime.Now);
                        break;
                    }
                }
            }
        }

        private static void RunWhenStill() {
            if (_schedule == null || !_schedule.IsWaiting) {
                return;
            }

            var path = _schedule.Due(DateTime.Now);
            var asset = path != null ? AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject : null;

            if (path != null && !DefinitionAssets.IsDefinition(asset)) {
                foreach (var banner in DefinitionBanner.Attached) {
                    if (banner.AssetPath != path)
                        continue;
                    asset = banner.Asset;
                    break;
                }
            }
            if (DefinitionAssets.IsDefinition(asset)) {
                Runner().ValidateAsset(asset, ValidationScope.Editing(_schedule, _schedule.ChangedAt(path)));
            }
        }

        public static ValidationRun RunChecks(ScriptableObject asset) {
            if (asset == null)
                return null;
            if (AssetDatabase.IsSubAsset(asset)) {
                var owner = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(asset)) as ScriptableObject;
                if (DefinitionAssets.IsDefinition(owner))
                    asset = owner;
            }
            return Runner().ValidateAsset(asset);
        }

        private static DefinitionValidationRunner Runner() {
            return new DefinitionValidationRunner(null, ValidationSession.BannerObservations,
                ValidationSession.Settings);
        }

        private static VisualElement Host(VisualElement root) {
            return root.Q<VisualElement>(className: MainContainerClassName) ?? root;
        }

        public static IReadOnlyList<EditorWindow> InspectorWindows() {
            var windows = new List<EditorWindow>();

            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>()) {
                if (window != null
                    && string.Equals(window.GetType().FullName, InspectorWindowTypeName, StringComparison.Ordinal)) {
                    windows.Add(window);
                }
            }

            return windows;
        }
    }
}
