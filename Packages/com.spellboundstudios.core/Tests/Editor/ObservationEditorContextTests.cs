// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEditor;
using UnityEngine.TestTools;

namespace Spellbound.Core.Editor.Tests {
    public class ObservationEditorContextTests {
        private static readonly Counter Reports = CoreKit.Observations.Counter("editorcontexttests.server.reports",
            "A report the editor context tests count.");

        private readonly List<ObservationContext> _created = new List<ObservationContext>();
        private List<ObservationContext> _liveBefore;
        private object _bannerBefore;

        [SetUp]
        public void SetAsideLiveWorlds() {
            _liveBefore = new List<ObservationContext>(ObservationContexts.All);
            _bannerBefore = BannerField().GetValue(null);
            BannerField().SetValue(null, null);

            foreach (var context in _liveBefore) {
                ObservationContexts.Remove(context);
            }
        }

        [TearDown]
        public void RestoreLiveWorlds() {
            foreach (var context in _created) {
                context.Dispose();
            }

            var banner = (ObservationContext)BannerField().GetValue(null);

            if (banner != null && !ReferenceEquals(banner, _bannerBefore)) {
                banner.Dispose();
            }

            BannerField().SetValue(null, _bannerBefore);

            foreach (var context in _liveBefore) {
                ObservationContexts.Add(context);
            }
        }

        private ObservationContext World(string name) {
            var context = CoreKit.Observations.CreateContext(name);
            _created.Add(context);
            return context;
        }

        private static FieldInfo BannerField() {
            var field = typeof(ValidationSession).GetField("_bannerObservations",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field);
            return field;
        }

        private static string Run(string line) {
            return new OperationHost().Run(line, OperationCaller.Development(), ObservationContext.Discard).Result.Text;
        }

        [Test]
        public void TheBannersContextIsNotCountedAsAWorld() {
            var server = World("server");
            var banner = ValidationSession.BannerObservations;

            Assert.AreEqual(1, ObservationContexts.All.Count);
            Assert.AreSame(server, ObservationContexts.All[0]);
            CollectionAssert.DoesNotContain(ObservationContexts.All, banner);
        }

        [Test]
        public void TheObservationsOperationAnswersTheOneWorldBesideTheBanner() {
            var server = World("server");
            Reports.Add(server);
            Assert.IsNotNull(ValidationSession.BannerObservations);

            var text = Run("core observations --prefix editorcontexttests");

            StringAssert.StartsWith("succeeded:", text);
            StringAssert.Contains("in world 'server'", text);
            StringAssert.DoesNotContain("several worlds are live", text);
        }

        [Test]
        public void TheLiveWorldsLineNamesTheWorldsAndNotTheBanner() {
            World("server");
            World("client");
            Assert.IsNotNull(ValidationSession.BannerObservations);

            var text = Run("core observations");

            StringAssert.Contains("several worlds are live", text);
            StringAssert.Contains("Live worlds: server, client", text);
            StringAssert.DoesNotContain(ValidationSession.BannerObservationsName, text);
        }

        [Test]
        public void TheWorldOptionReachesTheBannersContextWhenNamedExactly() {
            World("server");
            Reports.Add(ValidationSession.BannerObservations);

            var text = Run("core observations --prefix editorcontexttests --world "
                           + ValidationSession.BannerObservationsName);

            StringAssert.StartsWith("succeeded:", text);
            StringAssert.Contains("'" + ValidationSession.BannerObservationsName + "'", text);
            StringAssert.StartsWith("invalid:", Run("core observations --world core.definition"));
        }

        [Test]
        public void TheBannersContextIsAnEditorContextAndHoldsTheValidationTimings() {
            var banner = ValidationSession.BannerObservations;

            Assert.AreEqual(ObservationContextKind.Editor, banner.Kind);
            Assert.AreNotEqual(ObservationContextKind.World, banner.Kind);
            Assert.AreSame(banner, ValidationSession.BannerObservations);

            using (var folder = new AuthoringTestFolder()) {
                var asset = folder.Create("Timed", "timed", 5);
                new DefinitionValidationRunner(null, banner, ValidationSession.Settings).ValidateAsset(asset);
            }

            var readings = new List<ObservationReading>();
            banner.Read(readings);
            var timings = readings.FindAll(reading => reading.Key.Name.EndsWith(".validate_milliseconds"));
            CollectionAssert.IsNotEmpty(timings);
        }

        [UnityTest]
        public IEnumerator OpeningAndClosingAnInspectorLeavesTheWorldCountAlone() {
            World("server");
            var before = ObservationContexts.All.Count;

            using (var folder = new AuthoringTestFolder()) {
                var previous = Selection.activeObject;
                var asset = folder.Create("Inspected", "inspected", 5);
                Selection.activeObject = asset;
                var inspector = InspectorTestWindow.Open();
                int during;

                try {
                    yield return InspectorTestWindow.Frames();
                    DefinitionInspectorBanner.Refresh();
                    Assert.IsNotNull(inspector.Banner, "no definition banner in the Inspector");
                    Assert.IsNotNull(DefinitionInspectorBanner.RunChecks(asset));
                    Assert.IsNotNull(BannerField().GetValue(null), "the banner opened no observation context");
                    during = ObservationContexts.All.Count;
                }
                finally {
                    inspector.Dispose();
                    Selection.activeObject = previous;
                }

                yield return InspectorTestWindow.Frames();
                Assert.AreEqual(before, during);
                Assert.AreEqual(before, ObservationContexts.All.Count);
            }
        }
    }
}
