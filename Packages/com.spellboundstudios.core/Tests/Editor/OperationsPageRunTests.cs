// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Window.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageRunTests {
        private OperationsPageFixture _fixture;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
        }

        [TearDown]
        public void TearDown() {
            _fixture.Dispose();
        }

        private OperationResult WindowRun(string line, params string[] audiences) {
            return _fixture.Host.Run(line, new OperationCaller("window", audiences), ObservationContext.Discard).Result;
        }

        private static string Prose(OperationResult result) {
            return result.Text.Substring(OperationResult.StatusWord(result.Status).Length + 2);
        }

        private string Console(string line) {
            return _fixture.Host.Run(line, OperationCaller.Development(), ObservationContext.Discard).Result.Text;
        }

        [Test]
        public void TheWindowAudiencesDefaultToDeveloperAndApprover() {
            var settings = ScriptableObject.CreateInstance<OperationSettings>();

            CollectionAssert.AreEqual(new[] { OperationAudiences.Developer, OperationAudiences.Approver },
                settings.windowAudiences);
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void RunningCoreAboutShowsTheHostsStatusWordAndText() {
            var page = _fixture.Open();
            page.Pick("core about");

            var result = page.Run().Result;
            var console = Console("core about");

            Assert.AreEqual("succeeded", _fixture.Content.Q<Label>(OperationsPage.StatusName).text);
            Assert.AreEqual(console, _fixture.Content.Q<Label>(OperationsPage.ResultTextName).text);
            Assert.AreEqual(console, result.Text);
        }

        [Test]
        public void TheHostSeesACallerNamedWindowHoldingDeveloperAndApproverAndNotAuthority() {
            var page = _fixture.Open();
            page.Pick("fixture caller");

            page.Run();

            var caller = _fixture.Forms.LastCaller;
            Assert.AreEqual("window", caller.Name);
            CollectionAssert.AreEquivalent(new[] { OperationAudiences.Developer, OperationAudiences.Approver },
                caller.Audiences);
            Assert.IsFalse(caller.Holds(OperationAudiences.Authority));
            Assert.AreEqual("window", _fixture.Host.History[_fixture.Host.History.Count - 1].Caller);
        }

        [Test]
        public void TheWindowRunsWithTheAudiencesTheSettingsName() {
            _fixture.Settings.windowAudiences = new[] { OperationAudiences.Developer };
            var page = _fixture.Open();
            page.Pick("fixture secret");

            var result = page.Run().Result;

            Assert.AreEqual(OperationStatus.Refused, result.Status);
            var text = _fixture.Content.Q<Label>(OperationsPage.ResultTextName).text;
            StringAssert.StartsWith(
                "refused: fixture secret needs audience 'approver'; the caller 'window' holds 'developer'", text);
            Assert.AreEqual(WindowRun("fixture secret", OperationAudiences.Developer).Text, text);
        }

        [Test]
        public void ARequiredFieldLeftEmptySwitchesRunOffWithTheConsolesWording() {
            var page = _fixture.Open();
            page.Pick("fixture echo");

            Assert.IsFalse(_fixture.Named(OperationsPage.RunName).enabledSelf);
            Assert.AreEqual("--text is required (expected: text)", page.FooterText);
            StringAssert.StartsWith("invalid: " + page.FooterText, Console("fixture echo"));
            _fixture.Field<TextField>("text").value = "hi";
            Assert.IsTrue(_fixture.Named(OperationsPage.RunName).enabledSelf);
            Assert.AreEqual(string.Empty, page.FooterText);
        }

        [Test]
        public void AnOperationTheHostCannotPreviewHasPreviewOffWithTheReason() {
            var page = _fixture.Open();
            page.Pick("fixture stamp");

            Assert.IsFalse(_fixture.Named(OperationsPage.PreviewName).enabledSelf);
            Assert.IsTrue(_fixture.Named(OperationsPage.RunName).enabledSelf);
            StringAssert.StartsWith(
                "fixture stamp cannot preview; it takes no OperationContext, so --dry-run would run it",
                page.FooterText);
            StringAssert.StartsWith("invalid: " + page.FooterText, Console("fixture stamp --dry-run"));
        }

        [Test]
        public void PreviewingAWritingOperationReadsPreviewedAndChangesNothing() {
            var page = _fixture.Open();
            page.Pick("fixture tally");

            Assert.IsTrue(_fixture.Named(OperationsPage.PreviewName).enabledSelf);
            var result = page.Preview().Result;

            Assert.AreEqual(OperationStatus.Previewed, result.Status);
            Assert.AreEqual("previewed", _fixture.Content.Q<Label>(OperationsPage.StatusName).text);
            Assert.AreEqual(0, _fixture.Forms.Total);
            Assert.AreEqual("fixture tally --dry-run", _fixture.Host.History[_fixture.Host.History.Count - 1].Line);
        }

        [Test]
        public void ATableValueIsDrawnInPlaceOfTheTextCutToTheSameLimit() {
            _fixture.Settings.maximumResultLines = 2;
            var page = _fixture.Open();
            page.Pick("fixture rows");

            var result = page.Run().Result;

            var lines = result.Text.Split('\n');
            Assert.AreEqual(3, lines.Length);
            Assert.AreEqual(DisplayStyle.None,
                _fixture.Content.Q<Label>(OperationsPage.ResultTextName).style.display.value);
            var table = _fixture.Content.Q(OperationsPage.TableName);
            Assert.AreEqual(DisplayStyle.Flex, table.style.display.value);
            var rows = table.Query<VisualElement>(OperationsPage.TableRowName).ToList();
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("apples", rows[0].Q<Label>().text);
            Assert.AreEqual(lines[2], table.Q<Label>(OperationsPage.MoreName).text);
        }

        [Test]
        public void AResultWithProseAndATableShowsTheProseAboveTheTable() {
            var page = _fixture.Open();
            page.Pick("fixture fruits");

            page.Run();

            var text = _fixture.Content.Q<Label>(OperationsPage.ResultTextName);
            Assert.AreEqual(DisplayStyle.Flex, text.style.display.value);
            Assert.AreEqual("succeeded: two fruits", text.text);
            var table = _fixture.Content.Q(OperationsPage.TableName);
            Assert.AreEqual(DisplayStyle.Flex, table.style.display.value);
            Assert.AreEqual(2, table.Query<VisualElement>(OperationsPage.TableRowName).ToList().Count);
        }

        [Test]
        public void ATableIsCutByTheSettingsLimitEvenWhenItsTextIsProse() {
            _fixture.Settings.maximumResultLines = 2;
            var page = _fixture.Open();
            page.Pick("fixture fruits");

            page.Run();

            var table = _fixture.Content.Q(OperationsPage.TableName);
            var rows = table.Query<VisualElement>(OperationsPage.TableRowName).ToList();
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("apples", rows[0].Q<Label>().text);
            Assert.AreEqual("... 1 more; the maximum is set in OperationSettings",
                table.Q<Label>(OperationsPage.MoreName).text);
        }

        [Test]
        public void TheFooterShowsTheHostsRefusalForASwitchedOffGroup() {
            _fixture.Settings.disabledGroups = new[] { "fixture" };
            var page = _fixture.Open();
            page.Pick("fixture counts");

            Assert.IsFalse(_fixture.Named(OperationsPage.RunName).enabledSelf);
            Assert.AreEqual(Prose(WindowRun("fixture counts", OperationAudiences.Developer)), page.FooterText);
        }

        [Test]
        public void TheFooterShowsTheHostsRefusalForAnOperationThatRunsOnlyWhilePlaying() {
            var page = _fixture.Open();
            page.Pick("fixture playing-only");

            Assert.IsFalse(_fixture.Named(OperationsPage.RunName).enabledSelf);
            Assert.AreEqual(Prose(WindowRun("fixture playing-only", OperationAudiences.Developer)), page.FooterText);
        }

        [Test]
        public void TheFooterShowsTheHostsRefusalForAMissingAudience() {
            _fixture.Settings.windowAudiences = new[] { OperationAudiences.Developer };
            var page = _fixture.Open();
            page.Pick("fixture secret");

            Assert.IsFalse(_fixture.Named(OperationsPage.RunName).enabledSelf);
            Assert.AreEqual(Prose(WindowRun("fixture secret", OperationAudiences.Developer)), page.FooterText);
        }

        [Test]
        public void AuthorityListedInTheWindowAudiencesIsStrippedFromTheCallerWithOneWarning() {
            _fixture.Settings.windowAudiences = new[] { OperationAudiences.Developer, OperationAudiences.Authority };
            var suspension = Log.SuspendSinks();
            var recording = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(recording, null, LogLevel.Verbose);

            try {
                var page = _fixture.Open();
                page.Pick("fixture caller");
                page.Run();
                page.Run();
            }
            finally {
                Log.RemoveSink(recording);
                suspension.Dispose();
            }

            Assert.IsFalse(_fixture.Forms.LastCaller.Holds(OperationAudiences.Authority));
            Assert.IsTrue(_fixture.Forms.LastCaller.Holds(OperationAudiences.Developer));
            Assert.AreEqual(1, recording.CountOf(LogLevel.Warning));
            Assert.IsTrue(recording.Contains(LogLevel.Warning, "windowAudiences"));
        }

        [Test]
        public void AWholeTableIsDrawnWhenItFitsTheLimit() {
            var page = _fixture.Open();
            page.Pick("fixture rows");

            page.Run();

            var table = _fixture.Content.Q(OperationsPage.TableName);
            Assert.AreEqual(2, table.Query<VisualElement>(OperationsPage.TableRowName).ToList().Count);
            Assert.IsNull(table.Q<Label>(OperationsPage.MoreName));
        }

        [Test]
        public void AfterPlayModeStartsRunGoesToTheHostTheEditorHoldsNow() {
            var before = _fixture.Host;
            var now = _fixture.CreateHost(new OperationFixture.FixtureFormOperations());
            var current = before;
            var page = _fixture.Open(() => current);
            page.Pick("fixture echo");
            _fixture.Field<TextField>("text").value = "hi";

            current = now;
            page.OnPlayModeStateChanged(PlayModeStateChange.EnteredPlayMode);
            page.Run();

            Assert.AreEqual(0, before.History.Count);
            Assert.AreEqual(1, now.History.Count);
            Assert.AreEqual("fixture echo hi", now.History[0].Line);
            Assert.AreEqual("hi", _fixture.Field<TextField>("text").value);
        }
    }
}
