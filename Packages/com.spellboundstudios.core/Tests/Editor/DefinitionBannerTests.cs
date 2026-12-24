// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Controls.Editor;
using Spellbound.Core.Editor.Tests.AuthoringFixture;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Packages.Editor;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class DefinitionBannerTests {
        private const int StillnessWaitMilliseconds = 3000;

        private AuthoringTestFolder _folder;
        private Object _previousSelection;
        private readonly List<IDisposable> _windows = new List<IDisposable>();
        private readonly List<EditorWindow> _testWindows = new List<EditorWindow>();
        private readonly List<UnityEditor.Editor> _editors = new List<UnityEditor.Editor>();

        [SetUp]
        public void SetUp() {
            _folder = new AuthoringTestFolder();
            _previousSelection = Selection.activeObject;
            DefinitionReportCache.Clear();
        }

        [TearDown]
        public void TearDown() {
            foreach (var window in _windows) {
                window.Dispose();
            }

            foreach (var window in _testWindows) {
                window.Close();
            }

            foreach (var editor in _editors) {
                Object.DestroyImmediate(editor);
            }

            _windows.Clear();
            _testWindows.Clear();
            _editors.Clear();
            Selection.activeObject = _previousSelection;
            _folder.Dispose();
            DefinitionReportCache.Clear();
        }

        [UnityTest]
        public IEnumerator ALockedInspectorKeepsTheReportOfItsOwnAsset() {
            var first = CreatePolicy("PolicyA", 0);
            var second = CreatePolicy("PolicyB", 2);
            Selection.activeObject = first;
            var locked = OpenInspector();
            yield return InspectorTestWindow.Frames();
            locked.IsLocked = true;
            Selection.activeObject = second;
            var following = OpenInspector();
            yield return InspectorTestWindow.Frames();

            DefinitionInspectorBanner.Refresh();
            DefinitionInspectorBanner.RunChecks(first);
            DefinitionInspectorBanner.RunChecks(second);

            Assert.AreEqual(AssetDatabase.GetAssetPath(first), ShownSubject(locked));
            Assert.AreEqual(AssetDatabase.GetAssetPath(second), ShownSubject(following));
        }

        [UnityTest]
        public IEnumerator EachBannerRefreshesOnceForItsOwnAssetWhenItsFolderIsValidated() {
            var assets = new[] {
                _folder.Create("One", "one", 1), _folder.Create("Two", "two", 2), _folder.Create("Three", "three", 3)
            };
            var root = new VisualElement();
            var banners = assets.Select(asset => new DefinitionBanner(asset)).ToList();
            banners.ForEach(root.Add);
            OpenTestWindow(root);
            yield return null;

            foreach (var asset in assets) {
                DefinitionInspectorBanner.RunChecks(asset);
            }

            var shown = banners.Select(_ => new List<string>()).ToList();

            for (var index = 0; index < banners.Count; index++) {
                var subjects = shown[index];
                banners[index].Shown += run => subjects.Add(run.Subject);
            }

            var settings = ScriptableObject.CreateInstance<OperationSettings>();

            try {
                var host = new OperationHost(
                    new OperationCatalog(() => new[] {
                        typeof(OperationHost).Assembly, typeof(AuthoringOperations).Assembly
                    }), () => settings);
                Assert.IsTrue(host.Run("core validate --path " + _folder.Path, OperationCaller.Development(),
                    ObservationContext.Discard).Result.Succeeded);
            }
            finally {
                Object.DestroyImmediate(settings);
            }

            for (var index = 0; index < banners.Count; index++) {
                CollectionAssert.AreEqual(new[] { AssetDatabase.GetAssetPath(assets[index]) }, shown[index]);
            }
        }

        [UnityTest]
        public IEnumerator ClickingAnUnfoldedRowSelectsItsFieldInThatInspector() {
            var policy = CreatePolicy("Unrepaired", 0);
            Selection.activeObject = null;
            var root = InspectorRootFor(policy, out var banner);
            OpenTestWindow(root);
            yield return InspectorTestWindow.Frames();
            DefinitionInspectorBanner.RunChecks(policy);
            Click(banner.FoldLine);
            Assert.IsTrue(banner.Unfolded);

            var row = RowFor(banner, GuardPolicy.RepairsUnderOneCode);
            Assert.AreEqual("at repairs", row.Q<Label>(className: DefinitionBanner.LocationClassName).text);
            Click(row);

            var field = root.Query<PropertyField>().ToList()
                .Single(each => each.bindingPath == nameof(GuardPolicy.repairs));
            var focused = root.panel.focusController.focusedElement as VisualElement;
            Assert.IsNotNull(focused, "nothing is focused after the click");
            Assert.IsTrue(field == focused || field.Contains(focused), "focused " + focused.name);
        }

        [UnityTest]
        public IEnumerator ClickingTheFoldLineAgainFoldsTheListBack() {
            var policy = CreatePolicy("Folding", 0);
            var root = InspectorRootFor(policy, out var banner);
            OpenTestWindow(root);
            yield return null;
            DefinitionInspectorBanner.RunChecks(policy);
            Assert.IsFalse(banner.Unfolded);
            Assert.AreEqual(DisplayStyle.None, banner.Report.resolvedStyle.display);

            Click(banner.FoldLine);
            yield return null;
            Assert.IsTrue(banner.Unfolded);
            Assert.AreEqual(DisplayStyle.Flex, banner.Report.resolvedStyle.display);

            Click(banner.FoldLine);
            yield return null;
            Assert.IsFalse(banner.Unfolded);
            Assert.AreEqual(DisplayStyle.None, banner.Report.resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator AnApprovedDraftKeepsItsBannerOnItsNewPath() {
            var settings = ScriptableObject.CreateInstance<OperationSettings>();
            settings.draftsFolder = _folder.Path + "/Drafts";

            try {
                var draft = DefinitionDrafts.Create<FixtureDefinition>("Approved", definition => {
                    definition.title = "approved";
                    definition.threshold = 1;
                }, settings);
                var banner = new DefinitionBanner(draft.Asset);
                OpenTestWindow(banner);
                yield return null;
                DefinitionInspectorBanner.RunChecks(draft.Asset);

                Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, _folder.Subfolder("Approved"), settings,
                    out var approvedPath, out var refusal), refusal);
                DefinitionInspectorBanner.RunChecks(draft.Asset);

                Assert.AreEqual(approvedPath, banner.AssetPath);
                Assert.AreEqual(approvedPath, banner.Run.Subject);
            }
            finally {
                Object.DestroyImmediate(settings);
            }
        }

        [UnityTest]
        public IEnumerator AnUnlockedOrLaterOpenedInspectorTakesTheBannerOfTheSelectionOnTheNextReport() {
            var first = CreatePolicy("Kept", 0);
            var second = CreatePolicy("Chosen", 2);
            Selection.activeObject = first;
            var locked = OpenInspector();
            yield return InspectorTestWindow.Frames();
            locked.IsLocked = true;
            Selection.activeObject = second;
            yield return InspectorTestWindow.Frames();
            DefinitionInspectorBanner.RunChecks(first);
            Assert.AreEqual(AssetDatabase.GetAssetPath(first), ShownSubject(locked));

            var later = OpenInspector();
            locked.IsLocked = false;
            yield return InspectorTestWindow.Frames();
            DefinitionInspectorBanner.RunChecks(second);

            Assert.AreEqual(AssetDatabase.GetAssetPath(second), ShownSubject(locked));
            Assert.AreEqual(AssetDatabase.GetAssetPath(second), ShownSubject(later));
        }

        [UnityTest]
        public IEnumerator ClickingARowSelectsAFieldInsideAFoldedList() {
            var weighted = ScriptableObject.CreateInstance<FixtureWeightedDefinition>();
            weighted.entries.Add(new FixtureWeightedEntry { label = "light", weight = 1 });
            weighted.entries.Add(new FixtureWeightedEntry { label = "heavy", weight = -1 });
            weighted.entries.Add(new FixtureWeightedEntry { label = "even", weight = 2 });
            AssetDatabase.CreateAsset(weighted, _folder.Path + "/Weighted.asset");
            AssetDatabase.SaveAssets();
            var root = InspectorRootFor(weighted, out var banner);
            OpenTestWindow(root);
            yield return InspectorTestWindow.Frames();
            DefinitionInspectorBanner.RunChecks(weighted);
            Click(banner.FoldLine);

            Click(RowFor(banner, FixtureWeightedDefinition.WeightNegativeCode));
            var stopwatch = Stopwatch.StartNew();
            PropertyField field = null;
            VisualElement focused = null;

            while (stopwatch.ElapsedMilliseconds < StillnessWaitMilliseconds
                   && (field == null || !(focused is ListView list) || list.selectedIndex != 1)) {
                yield return null;
                field = root.Query<PropertyField>().ToList()
                    .FirstOrDefault(each => each.bindingPath == "entries.Array.data[1].weight");
                focused = root.panel.focusController.focusedElement as VisualElement;
            }

            Assert.IsNotNull(field, "the weight of the second entry was never drawn");
            var entries = focused as ListView;
            Assert.IsNotNull(entries, "the entries list does not hold the focus");
            Assert.IsTrue(entries.Contains(field));
            Assert.AreEqual(1, entries.selectedIndex);
        }

        [UnityTest]
        public IEnumerator TheReportRunsAgainOnceTheAssetHasBeenStillAfterAnEdit() {
            var policy = CreatePolicy("Edited", 0);
            var banner = new DefinitionBanner(policy);
            OpenTestWindow(banner);
            DefinitionInspectorBanner.RunChecks(policy);
            CollectionAssert.Contains(CodesIn(banner), GuardPolicy.RepairsUnderOneCode);
            var shown = 0;
            banner.Shown += _ => shown++;

            var serialized = new SerializedObject(policy);
            serialized.FindProperty(nameof(GuardPolicy.repairs)).intValue = 2;
            serialized.ApplyModifiedProperties();
            CollectionAssert.Contains(CodesIn(banner), GuardPolicy.RepairsUnderOneCode);
            var stopwatch = Stopwatch.StartNew();

            while (shown == 0 && stopwatch.ElapsedMilliseconds < StillnessWaitMilliseconds) {
                yield return null;
            }

            Assert.AreEqual(1, shown, "the banner did not run again after the asset was still");
            CollectionAssert.DoesNotContain(CodesIn(banner), GuardPolicy.RepairsUnderOneCode);
        }

        [Test]
        public void APackageIdentityFaultShowsInTheDefinitionBannerAndTheInspectorBuildsNoReport() {
            var identity = ScriptableObject.CreateInstance<PackageIdentity>();
            identity.kind = "library";
            identity.layer = "mechanism";
            var path = _folder.Path + "/Identity.asset";
            AssetDatabase.CreateAsset(identity, path);
            AssetDatabase.SaveAssets();
            var banner = new DefinitionBanner(identity);
            OpenTestWindow(banner);

            DefinitionInspectorBanner.RunChecks(identity);

            CollectionAssert.Contains(banner.Report.FindingRows
                    .Select(row => row.Q<Label>(className: ReportView.CodeClassName).text).ToList(),
                PackageIdentity.JobEmptyCode);
            var editor = UnityEditor.Editor.CreateEditor(identity);
            _editors.Add(editor);
            Assert.IsNull(editor.CreateInspectorGUI().Q<ReportView>());
        }

        private FixturePart[] CreateParts(ScriptableObject owner) {
            AssetDatabase.CreateAsset(owner, _folder.Path + "/Parts.asset");
            var first = StableIdAsset.Create<FixturePart>(StableId.Mint());
            var second = StableIdAsset.Create<FixturePart>(StableId.Mint());
            first.name = "First";
            second.name = "Second";
            second.threshold = -1;
            AssetDatabase.AddObjectToAsset(first, owner);
            AssetDatabase.AddObjectToAsset(second, owner);
            EditorUtility.SetDirty(first);
            EditorUtility.SetDirty(second);
            AssetDatabase.SaveAssets();
            DefinitionReportCache.Clear();
            return new[] { first, second };
        }

        [UnityTest]
        public IEnumerator APartFindingSelectsOnlyItsOwnField() {
            var parts = CreateParts(StableIdAsset.Create<FixtureStableIdDefinition>(StableId.Mint()));
            foreach (var part in parts) {
                var root = InspectorRootFor(part, out var banner);
                OpenTestWindow(root);
                yield return InspectorTestWindow.Frames();
                DefinitionInspectorBanner.RunChecks(part);
                Click(banner.FoldLine);
                var row = RowFor(banner, "fixture.threshold");
                var field = root.Query<PropertyField>().ToList().Single(each => each.bindingPath == "threshold");
                banner.FoldLine.focusable = true;
                banner.FoldLine.Focus();
                Click(row);
                var focused = root.panel.focusController.focusedElement as VisualElement;
                Assert.AreEqual(part == parts[1], focused != null && (field == focused || field.Contains(focused)));
                StringAssert.Contains("Second", row.Q<Label>(className: DefinitionBanner.LocationClassName).text);
            }
        }

        [Test]
        public void CheckingPartsInAPlainContainerRefreshesTheBanner() {
            var parts = CreateParts(ScriptableObject.CreateInstance<FixturePlainAsset>());
            var banner = new DefinitionBanner(parts[1]);
            OpenTestWindow(banner);
            DefinitionInspectorBanner.RunChecks(parts[1]);
            Assert.NotNull(banner.Run);
            CollectionAssert.Contains(CodesIn(banner), "fixture.threshold");
            parts[1].threshold = 1;
            DefinitionInspectorBanner.RunChecks(parts[0]);
            CollectionAssert.DoesNotContain(CodesIn(banner), "fixture.threshold");
            parts[0].threshold = -1;
            DefinitionInspectorBanner.RunChecks(parts[0]);
            CollectionAssert.Contains(CodesIn(banner), "fixture.threshold");
            StringAssert.Contains("First", banner.Run.Report.ToText());
        }

        [UnityTest]
        public IEnumerator ApprovedPartWarningSelectsItsFieldAtTheDestination() {
            var settings = ScriptableObject.CreateInstance<OperationSettings>();
            try {
                settings.draftsFolder = _folder.Subfolder("Drafts");
                var draft = DefinitionDrafts.Create<FixtureStableIdDefinition>("Moved", value => value.title = "Moved",
                    settings);
                var part = StableIdAsset.Create<FixturePart>(StableId.Mint());
                part.name = "Layer";
                part.threshold = int.MaxValue;
                AssetDatabase.AddObjectToAsset(part, draft.Definition);
                EditorUtility.SetDirty(part);
                AssetDatabase.SaveAssets();
                Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Definition, _folder.Path + "/Content", settings,
                    out var path, out var refusal), refusal);
                Assert.IsTrue(DefinitionReportCache.TryGet(path, out var report));
                StringAssert.Contains(path, report.Report.Findings.Single(f => f.Code == "fixture.limit").Subject);
                var root = InspectorRootFor(part, out var banner);
                OpenTestWindow(root);
                yield return InspectorTestWindow.Frames();
                Click(banner.FoldLine);
                var row = RowFor(banner, "fixture.limit");
                StringAssert.Contains("Layer", row.Q<Label>(className: DefinitionBanner.LocationClassName).text);
                banner.FoldLine.focusable = true;
                banner.FoldLine.Focus();
                Click(row);
                var field = root.Query<PropertyField>().ToList().Single(each => each.bindingPath == "threshold");
                var focused = root.panel.focusController.focusedElement as VisualElement;
                Assert.IsTrue(focused != null && (field == focused || field.Contains(focused)));
            }
            finally {
                Object.DestroyImmediate(settings);
            }
        }

        [UnityTest]
        public IEnumerator CarriedFindingTargetsTheRenamedPart() {
            var owner = StableIdAsset.Create<FixtureStableIdDefinition>(StableId.Mint());
            owner.title = "Parts";
            var parts = CreateParts(owner);
            parts[1].threshold = 732;
            var roots = parts.Select(part => InspectorRootFor(part, out _)).ToArray();
            foreach (var root in roots)
                OpenTestWindow(root);
            yield return InspectorTestWindow.Frames();
            var runner = new DefinitionValidationRunner();
            runner.ValidateAsset(owner);
            parts[1].name = "Renamed";
            parts[0].name = "Second";
            var run = runner.ValidateAsset(owner, ValidationScope.Editing(new BannerSchedule(0, 1000), DateTime.Now));
            Assert.IsTrue(run.Timings.Any(timing => timing.Carried && timing.Stale));
            foreach (var root in roots) {
                var banner = root.Q<DefinitionBanner>();
                banner.Show();
                Assert.IsTrue(banner.Run.Timings.Any(timing => timing.Carried && timing.Stale));
                Click(banner.FoldLine);
                var row = RowFor(banner, "fixture.saved");
                StringAssert.StartsWith("Renamed [", row.Q<Label>(className: DefinitionBanner.LocationClassName).text);
                banner.FoldLine.focusable = true;
                banner.FoldLine.Focus();
                Click(row);
                var field = root.Query<PropertyField>().ToList().Single(each => each.bindingPath == "threshold");
                var focused = root.panel.focusController.focusedElement as VisualElement;
                Assert.AreEqual(banner.Asset == parts[1],
                    focused != null && (field == focused || field.Contains(focused)));
            }
        }

        private GuardPolicy CreatePolicy(string name, int repairs) {
            var policy = ScriptableObject.CreateInstance<GuardPolicy>();
            policy.repairs = repairs;
            AssetDatabase.CreateAsset(policy, _folder.Path + "/" + name + ".asset");
            AssetDatabase.SaveAssets();
            return policy;
        }

        private InspectorTestWindow OpenInspector() {
            var window = InspectorTestWindow.Open();
            _windows.Add(window);
            return window;
        }

        private void OpenTestWindow(VisualElement root) {
            _testWindows.Add(ControlTestWindow.Open(root));
        }

        private VisualElement InspectorRootFor(ScriptableObject asset, out DefinitionBanner banner) {
            var editor = UnityEditor.Editor.CreateEditor(asset);
            _editors.Add(editor);
            var root = new VisualElement();
            root.Add(new InspectorElement(editor));
            banner = DefinitionInspectorBanner.Attach(root, asset);
            Assert.IsNotNull(banner);
            Assert.AreSame(banner, root[0]);
            return root;
        }

        private static string ShownSubject(InspectorTestWindow inspector) {
            var banner = inspector.Banner;
            Assert.IsNotNull(banner, "no definition banner in the Inspector");
            var report = banner.Q<ReportView>();
            Assert.IsNotNull(report, "the banner holds no report");
            return report.Run.Subject;
        }

        private static VisualElement RowFor(DefinitionBanner banner, string code) {
            return banner.Report.FindingRows.Single(row =>
                row.Q<Label>(className: ReportView.CodeClassName).text == code);
        }

        private static List<string> CodesIn(DefinitionBanner banner) {
            return banner.Report.FindingRows
                .Select(row => row.Q<Label>(className: ReportView.CodeClassName).text).ToList();
        }

        private static void Click(VisualElement element) {
            using (var click = ClickEvent.GetPooled()) {
                click.target = element;
                element.SendEvent(click);
            }
        }
    }
}
