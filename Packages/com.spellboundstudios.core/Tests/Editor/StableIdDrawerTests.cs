// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using Spellbound.Core.StableIds.Editor;
using Spellbound.Core.Tooling;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class StableIdDrawerTests {
        private static readonly StableId Typed = new StableId(0x0123456789ABCDEFUL);

        private StableIdHolder _holder;
        private SerializedObject _serialized;
        private EditorWindow _window;

        [SetUp]
        public void OpenAWindowOverAHolder() {
            _holder = ScriptableObject.CreateInstance<StableIdHolder>();
            _holder.id = new StableId(0x00FEDCBA98765432UL);
            _serialized = new SerializedObject(_holder);
            _window = ScriptableObject.CreateInstance<EditorWindow>();
            ChangeTheWindow(_window.Show);
        }

        [TearDown]
        public void CloseTheWindow() {
            ChangeTheWindow(_window.Close);
            _serialized.Dispose();
            Object.DestroyImmediate(_holder);
        }

        [Test]
        public void AStableIdFieldTakesSixteenHexadecimalDigitsAndRefusesAnythingElse() {
            var field = Draw(_serialized, nameof(StableIdHolder.id));
            Assert.AreEqual("00FEDCBA98765432", field.value);
            Assert.IsTrue(field.enabledInHierarchy, "the field cannot be edited");
            Assert.IsFalse(field.isReadOnly, "the field is read only");
            Assert.IsTrue(field.isDelayed, "the field commits on every keystroke");

            field.value = "0123456789abcdef";
            Assert.AreEqual(Typed, _holder.id, "lower case digits were refused");
            Assert.AreEqual("0123456789ABCDEF", field.value);

            foreach (var refused in new[] {
                         "", "0123456789ABCDE", "0123456789ABCDEF0", "0123456789ABCDEG", " 123456789ABCDEF",
                         "0x23456789ABCDEF", "-123456789ABCDEF"
                     }) {
                field.value = refused;
                Assert.AreEqual(Typed, _holder.id, "'" + refused + "' was taken");
                Assert.AreEqual("0123456789ABCDEF", field.value, "'" + refused + "' stayed in the field");
            }

            field.value = "0000000000000000";
            Assert.IsTrue(_holder.id.IsNone, "sixteen zeros are not None");
            Assert.AreEqual("0000000000000000", field.value);
        }

        [Test]
        public void AStableIdFieldMarkedImmutableShowsSixteenDigitsThatCanBeCopiedButNotEdited() {
            var minted = new StableId(0xF123456789ABCDEFUL);
            var asset = StableIdAsset.Create<StableIdTestAsset>(minted);

            try {
                using var serialized = new SerializedObject(asset);
                var field = Draw(serialized, "id");
                Assert.AreEqual("F123456789ABCDEF", field.value);
                Assert.IsTrue(field.enabledInHierarchy, "the asset's own id cannot be selected to copy");
                Assert.IsTrue(field.isReadOnly, "the asset's own id is not read only");

                field.value = "0123456789ABCDEF";
                serialized.Update();
                Assert.AreEqual(minted, asset.Id, "a typed id reached the asset's own id");
            }
            finally {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void AFieldMarkedImmutableThatIsNotAStableIdIsLeftToTheDisabledInspectorDrawing() {
            var property = _serialized.FindProperty(nameof(StableIdHolder.revision));
            Assert.IsNull(new ImmutableDrawer().CreatePropertyGUI(property), "a plain field was redrawn");

            var drawn = new PropertyField(property);
            _window.rootVisualElement.Add(drawn);
            drawn.Bind(_serialized);
            Assert.IsNotNull(drawn.Q<IMGUIContainer>(), "the field was not left to the disabled inspector drawing");
            Assert.IsNull(drawn.Q<IntegerField>(), "the field was drawn as an editable number");
        }

        [TestCase("0123456789ABCDEF", 0x0123456789ABCDEFUL)]
        [TestCase("0123456789abcdef", 0x0123456789ABCDEFUL)]
        [TestCase("f123456789AbCdEf", 0xF123456789ABCDEFUL)]
        [TestCase("0000000000000000", 0UL)]
        public void TypedTextOfSixteenDigitsInEitherCaseIsTaken(string typed, ulong expected) {
            Assert.IsTrue(StableIdDrawer.TryRead(typed, out var id));
            Assert.AreEqual(new StableId(expected), id);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("0123456789ABCDE")]
        [TestCase("0123456789ABCDEF0")]
        [TestCase("0123456789ABCDEG")]
        [TestCase(" 123456789ABCDEF")]
        [TestCase("0x23456789ABCDEF")]
        public void TypedTextThatIsNotSixteenDigitsIsRefused(string typed) {
            Assert.IsFalse(StableIdDrawer.TryRead(typed, out var id));
            Assert.AreEqual(StableId.None, id);
        }

        private static void ChangeTheWindow(Action change) {
            var headless = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;

            if (headless)
                LogAssert.ignoreFailingMessages = true;

            try {
                change();
            }
            finally {
                if (headless)
                    LogAssert.ignoreFailingMessages = false;
            }
        }

        private TextField Draw(SerializedObject serialized, string path) {
            var drawn = new PropertyField(serialized.FindProperty(path));
            _window.rootVisualElement.Add(drawn);
            drawn.Bind(serialized);
            var field = drawn.Q<TextField>();
            Assert.IsNotNull(field, "the inspector drew no text field for " + path);
            return field;
        }
    }
}
