// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Spellbound.Core.Controls.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Authoring.Editor {
    public sealed class DefinitionBanner : VisualElement {
        internal const string FoldLineClassName = DefinitionInspectorBanner.ClassName + "__fold";
        internal const string LocationClassName = DefinitionInspectorBanner.ClassName + "__location";
        internal const string LocationPrefix = "at ";

        private const int UnfoldRetryMilliseconds = 30;
        private const int UnfoldAttempts = 40;
        private const int SteadyAttempts = 3;

        private static readonly List<DefinitionBanner> AttachedBanners = new List<DefinitionBanner>();
        private static readonly Regex StoredElement = new Regex(@"\[(\d+)\]", RegexOptions.Compiled);
        private static readonly Regex ListElement = new Regex(@"\.Array\.data\[(\d+)\]", RegexOptions.Compiled);

        private bool _unfolded;

        public DefinitionBanner(ScriptableObject asset) {
            Asset = asset;
            name = DefinitionInspectorBanner.ElementName;
            AddToClassList(DefinitionInspectorBanner.ClassName);
            EditorLook.Dress(this);
            Header = new HeaderBar(DefinitionInspectorBanner.NotRunText);
            Header.Add(new Button(() => DefinitionInspectorBanner.RunChecks(Asset)) {
                text = DefinitionInspectorBanner.RunChecksText
            });
            FoldLine = new HeaderBar();
            FoldLine.AddToClassList(FoldLineClassName);
            FoldLine.RegisterCallback<ClickEvent>(_ => Unfolded = !Unfolded);
            Report = new ReportView();
            Report.RegisterCallback<ClickEvent>(SelectClickedField);
            Report.style.display = DisplayStyle.None;
            Add(Header);
            RegisterCallback<AttachToPanelEvent>(_ => AttachedBanners.Add(this));
            RegisterCallback<DetachFromPanelEvent>(_ => AttachedBanners.Remove(this));
            Show();
        }

        public ScriptableObject Asset { get; }
        public string AssetPath => Asset != null ? AssetDatabase.GetAssetPath(Asset) : string.Empty;
        internal HeaderBar Header { get; }
        internal HeaderBar FoldLine { get; }
        internal ReportView Report { get; }
        internal ValidationRun Run => Report.Run;

        internal bool Unfolded {
            get => _unfolded;
            set {
                _unfolded = value;
                Report.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        internal static IReadOnlyList<DefinitionBanner> Attached => AttachedBanners;

        internal event Action<ValidationRun> Shown;

        internal void Show() {
            if (!DefinitionReportCache.TryGet(AssetPath, out var run)) {
                Header.Title = DefinitionInspectorBanner.NotRunText;
                Header.Sentence = string.Empty;
                FoldLine.RemoveFromHierarchy();
                Report.RemoveFromHierarchy();
                DefinitionInspectorBanner.ScheduleFirstRun(Asset, AssetPath);
                return;
            }

            var shown = run.Annotated(DefinitionInspectorBanner.Schedule);
            Header.Title = "Validation at " + shown.Finished.ToString(ValidationRun.TimeFormat);
            Header.Sentence = shown.CheckNotes();
            Report.Bind(shown);
            ShowLocations(shown.Report.Ordered());
            ShowFoldLine(shown);
            Add(FoldLine);
            Add(Report);
            Shown?.Invoke(shown);
        }

        internal bool SelectField(string location) {
            if (string.IsNullOrEmpty(location)) {
                return false;
            }

            var propertyPath = StoredElement.Replace(location, ".Array.data[$1]");

            if (FocusField(location, propertyPath)) {
                return true;
            }

            var attempts = 0;
            var steady = 0;
            schedule.Execute(() => {
                attempts++;

                if (HoldsFocus(location, propertyPath)) {
                    steady++;
                    return;
                }

                steady = 0;
                OpenFoldsAlong(propertyPath);
                FocusField(location, propertyPath);
            }).Every(UnfoldRetryMilliseconds).Until(() => steady >= SteadyAttempts || attempts >= UnfoldAttempts);
            return false;
        }

        private bool HoldsFocus(string location, string propertyPath) {
            var field = FindField(InspectorRoot(), location, propertyPath);
            var focused = field?.panel?.focusController?.focusedElement as VisualElement;

            if (focused == null) {
                return false;
            }

            if (focused == field || field.Contains(focused)) {
                return true;
            }

            return focused is BaseVerticalCollectionView list && list.Contains(field)
                   && list.selectedIndex == ElementIndexIn(list, propertyPath);
        }

        private bool FocusField(string location, string propertyPath) {
            var field = FindField(InspectorRoot(), location, propertyPath);
            var target = field != null ? FirstFocusable(field) : null;

            if (target == null) {
                return false;
            }

            var list = field.GetFirstAncestorOfType<BaseVerticalCollectionView>();
            var index = list != null ? ElementIndexIn(list, propertyPath) : -1;

            if (index >= 0 && list.selectedIndex != index) {
                list.SetSelectionWithoutNotify(new[] { index });
            }

            target.Focus();
            field.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(field);
            return HoldsFocus(location, propertyPath);
        }

        private static int ElementIndexIn(BaseVerticalCollectionView list, string propertyPath) {
            var listPath = (list as IBindable)?.bindingPath;

            if (string.IsNullOrEmpty(listPath)) {
                return -1;
            }

            var match = ListElement.Match(propertyPath, 0);

            while (match.Success) {
                if (string.Equals(propertyPath.Substring(0, match.Index), listPath, StringComparison.Ordinal)) {
                    return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                }

                match = match.NextMatch();
            }

            return -1;
        }

        private void OpenFoldsAlong(string propertyPath) {
            var root = InspectorRoot();
            var end = propertyPath.IndexOf('.');

            while (true) {
                var prefix = end < 0 ? propertyPath : propertyPath.Substring(0, end);
                var holder = FindField(root, prefix, prefix);
                var fold = holder?.Q<Foldout>();

                if (fold != null && !fold.value) {
                    fold.value = true;
                }

                if (end < 0) {
                    return;
                }

                end = propertyPath.IndexOf('.', end + 1);
            }
        }

        private void ShowLocations(IReadOnlyList<ValidationFinding> ordered) {
            var rows = Report.FindingRows;
            var prefix = AssetPath + " / ";

            for (var index = 0; index < rows.Count && index < ordered.Count; index++) {
                var location = ordered[index].Location;
                var subject = ordered[index].Subject;
                var part = subject.StartsWith(prefix, StringComparison.Ordinal) ? subject.Substring(prefix.Length) : "";
                if (string.IsNullOrEmpty(location) && part.Length == 0) {
                    continue;
                }

                var field = string.IsNullOrEmpty(location) ? "" : LocationPrefix + location;
                var label = new Label((part + " " + field).Trim());
                label.AddToClassList(LocationClassName);
                rows[index].Add(label);
            }
        }

        private void ShowFoldLine(ValidationRun shown) {
            var ordered = shown.Report.Ordered();
            var title = shown.Summary();

            if (ordered.Count > 0) {
                title += ": " + ordered[0].Code + " " + ordered[0].Message;
                FoldLine.tooltip = ordered[0].ToText();
            }
            else {
                FoldLine.tooltip = null;
            }

            FoldLine.Title = title;
            FoldLine.State = Report.State;
        }

        private void SelectClickedField(ClickEvent click) {
            var ordered = Run?.Report.Ordered();

            if (ordered == null || !(click.target is VisualElement clicked)) {
                return;
            }

            var rows = Report.FindingRows;

            for (var index = 0; index < rows.Count && index < ordered.Count; index++) {
                if (rows[index] == clicked || rows[index].Contains(clicked)) {
                    if (Asset != null && IsInspectedSubject(ordered[index].Subject))
                        SelectField(ordered[index].Location);
                    return;
                }
            }
        }

        private bool IsInspectedSubject(string subject) {
            if (!AssetDatabase.IsSubAsset(Asset))
                return subject == DefinitionValidationRunner.FindingSubject(Asset, AssetPath);
            var identifier = GlobalObjectId.GetGlobalObjectIdSlow(Asset).targetObjectId;
            return subject.StartsWith(AssetPath + " / ", StringComparison.Ordinal) &&
                   subject.EndsWith($" [{identifier}]", StringComparison.Ordinal);
        }

        private VisualElement InspectorRoot() {
            if (panel != null) {
                return panel.visualTree;
            }

            VisualElement root = this;

            while (root.hierarchy.parent != null) {
                root = root.hierarchy.parent;
            }

            return root;
        }

        private VisualElement FindField(VisualElement root, string location, string propertyPath) {
            foreach (var element in root.Query<VisualElement>().ToList()) {
                if (element is IBindable bindable && !Contains(element)
                                                  && (bindable.bindingPath == location
                                                      || bindable.bindingPath == propertyPath)) {
                    return element;
                }
            }

            return null;
        }

        private static VisualElement FirstFocusable(VisualElement field) {
            foreach (var element in field.Query<VisualElement>().ToList()) {
                if (element.focusable && element.enabledInHierarchy) {
                    return element;
                }
            }

            return null;
        }
    }
}
