// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Window.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageFormTests {
        private const string DocumentPath = "Packages/com.spellboundstudios.core/README.md";
        private const string HolderName = "OperationsPageFormHolder";

        private OperationsPageFixture _fixture;
        private GameObject _holder;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
            _holder = new GameObject(HolderName);
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(_holder);
            _fixture.Dispose();
        }

        private static readonly Dictionary<string, string> Typed = new Dictionary<string, string> {
            { "text", "two words" }, { "count", "7" }, { "ratio", "0.1" }, { "values", "1,2,3" },
            { "flat", "1.5,-2" }, { "point", "1,2,3" }, { "four", "1,2,3,4" }, { "cell", "3,4" },
            { "block", "5,6,7" }, { "turn", "10,20,30" }, { "colour", "0.25,0.5,0.75,1" },
            { "holder", "scene:/" + HolderName }, { "document", "asset:" + DocumentPath }, { "code", "ab-12" },
            { "instance", "42" }, { "note", "hello" }, { "size", "5" }
        };

        private object[] Expected() {
            return new object[] {
                "two words", 7, 0.1f, true, FixtureTier.Rare, new[] { 1, 2, 3 }, new Vector2(1.5f, -2f),
                new Vector3(1, 2, 3), new Vector4(1, 2, 3, 4), new Vector2Int(3, 4), new Vector3Int(5, 6, 7),
                Quaternion.Euler(10, 20, 30), new Color(0.25f, 0.5f, 0.75f, 1f), _holder,
                AssetDatabase.LoadAssetAtPath<TextAsset>(DocumentPath), new FixtureFormCode("ab", 12), 42, "hello", 5
            };
        }

        private void FillEveryField() {
            foreach (var pair in Typed) {
                _fixture.Field<TextField>(pair.Key).value = pair.Value;
            }

            _fixture.Field<Toggle>("enabled").value = true;
            _fixture.Field<DropdownField>("tier").value = "Rare";
        }

        private static void AssertSameValues(IReadOnlyList<object> expected, IReadOnlyList<object> actual) {
            Assert.AreEqual(expected.Count, actual.Count);

            for (var index = 0; index < expected.Count; index++) {
                switch (expected[index]) {
                    case int[] items:
                        CollectionAssert.AreEqual(items, (int[])actual[index], "value " + index);
                        break;
                    case Quaternion rotation:
                        Assert.IsTrue(rotation == (Quaternion)actual[index], "value " + index);
                        break;
                    case Object asset:
                        Assert.AreSame(asset, actual[index], "value " + index);
                        break;
                    default:
                        Assert.AreEqual(expected[index], actual[index], "value " + index);
                        break;
                }
            }
        }

        [Test]
        public void EachArgumentGetsTheFieldItsKindCallsForWithTheTargetFirst() {
            var page = _fixture.Open();

            Assert.IsTrue(page.Pick("fixture form"));

            var fields = page.Form.Root.Children();
            var names = new List<string>();

            foreach (var field in fields) {
                names.Add(field.name);
            }

            Assert.AreEqual(OperationForm.FieldNamePrefix + "instance", names[0]);
            Assert.AreEqual(19, names.Count);
            Assert.IsInstanceOf<Toggle>(_fixture.Field<VisualElement>("enabled"));
            var tier = _fixture.Field<DropdownField>("tier");
            Assert.IsNotNull(tier);
            CollectionAssert.AreEqual(new[] { "Common", "Rare", "Epic" }, tier.choices);
            var description = _fixture.Host.Catalog.Describe("fixture", "form");

            foreach (var argument in description.Arguments) {
                if (argument.Name == "enabled" || argument.Name == "tier") {
                    continue;
                }

                var field = _fixture.Field<VisualElement>(argument.Name);
                Assert.IsInstanceOf<TextField>(field, argument.Name);
                Assert.AreEqual(_fixture.Host.Parsers.Expected(argument.Type),
                    ((TextField)field).textEdition.placeholder, argument.Name);
            }
        }

        [Test]
        public void TheLineTheFormatterWritesParsesBackToTheFieldValuesAndCopyPlacesIt() {
            var page = _fixture.Open();
            page.Pick("fixture form");
            FillEveryField();

            var line = _fixture.LineText;
            var parsed = _fixture.Host.Parse(line, null, out var failure);

            Assert.IsNotNull(parsed, failure?.Text + " " + page.FooterText);
            AssertSameValues(Expected(), parsed.Values);
            page.Copy();
            Assert.AreEqual(line, EditorGUIUtility.systemCopyBuffer);
            Assert.AreEqual("succeeded: filled", page.Run().Result.Text);
            AssertSameValues(Expected(), _fixture.Forms.Received);
            Assert.AreEqual(line, _fixture.Host.History[_fixture.Host.History.Count - 1].Line);
        }

        [Test]
        public void AnOptionalArgumentWhoseDefaultShowsAsNoneStartsEmptyAndRunsWithItsDefault() {
            var page = _fixture.Open();
            page.Pick("fixture note");

            Assert.AreEqual("none", _fixture.Host.Catalog.Describe("fixture", "note").Arguments[0].DefaultText);
            Assert.AreEqual(string.Empty, _fixture.Field<TextField>("note").value);
            Assert.AreEqual("3", _fixture.Field<TextField>("size").value);
            Assert.AreEqual("fixture note", _fixture.LineText);
            Assert.AreEqual("succeeded: no note 3", page.Run().Result.Text);
            Assert.IsNull(_fixture.Forms.Received[0]);
            Assert.AreEqual(3, _fixture.Forms.Received[1]);
        }

        [Test]
        public void ThePickedOperationAndItsFieldTextsComeBackWhenPlayModeStartsAndThePageIsCreatedAgain() {
            var page = _fixture.Open();
            page.Pick("fixture add");
            _fixture.Field<TextField>("left").value = "7";
            _fixture.Field<TextField>("right").value = "9";

            page.OnPlayModeStateChanged(PlayModeStateChange.ExitingEditMode);
            var created = _fixture.Open();

            Assert.AreNotSame(page, created);
            Assert.AreEqual("fixture add", created.PickedLine);
            Assert.AreEqual("7", _fixture.Field<TextField>("left").value);
            Assert.AreEqual("9", _fixture.Field<TextField>("right").value);
            Assert.AreEqual("fixture add 7 9", _fixture.LineText);
        }
    }
}
