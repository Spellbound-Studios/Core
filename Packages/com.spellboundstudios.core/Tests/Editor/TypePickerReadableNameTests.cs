// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Controls.Editor;
using UnityEditor;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class TypePickerReadableNameTests {
        private const string MeadowNamespace = "Spellbound.Core.Editor.Tests.ScatterMeadow";
        private const string QuarryNamespace = "Spellbound.Core.Editor.Tests.ScatterQuarry";

        [Test]
        public void TheChoicesReadAsTheWordsTheInspectorMakesFromTheTypeNames() {
            var field = new TypePickerField("Module", typeof(ScatterModule));
            var labels = new List<string> { TypePickerField.NoneLabel, "Grass Scatter Module", "Rock Scatter Module" };
            Assert.AreEqual(labels, field.Labels);
            Assert.AreEqual(labels, field.Q<DropdownField>().choices);
            Assert.AreEqual(ObjectNames.NicifyVariableName(nameof(GrassScatterModule)), labels[1]);
            Assert.AreEqual(new[] { typeof(GrassScatterModule), typeof(RockScatterModule) }, field.Choices);
        }

        [Test]
        public void TwoTypesSharingAShortNameShowTheReadableNameAndTheNamespaceInBrackets() {
            var field = new TypePickerField("Module", typeof(SharedNameScatterModule));
            var labels = new List<string> {
                TypePickerField.NoneLabel, "Stone Scatter Module (" + MeadowNamespace + ")",
                "Stone Scatter Module (" + QuarryNamespace + ")"
            };
            Assert.AreEqual(labels, field.Labels);
            var choices = new[] { typeof(ScatterMeadow.StoneScatterModule), typeof(ScatterQuarry.StoneScatterModule) };
            Assert.AreEqual(choices, field.Choices);
        }

        [Test]
        public void ACallersOwnDisplayNameIsShownUnchanged() {
            var field = new TypePickerField("Module", typeof(ScatterModule));
            field.DisplayName = type => type.Name;
            field.RefreshChoices();
            Assert.AreEqual(new List<string> { TypePickerField.NoneLabel, "GrassScatterModule", "RockScatterModule" },
                field.Q<DropdownField>().choices);
        }

        [Test]
        public void PickingTheReadableNameGivesTheType() {
            var field = new TypePickerField("Module", typeof(ScatterModule));
            var window = ControlTestWindow.Open(field);

            try {
                Assert.IsNotNull(field.panel, "the test window gave the field no panel");
                field.Q<DropdownField>().value = "Rock Scatter Module";
                Assert.AreEqual(typeof(RockScatterModule), field.value);
            }
            finally {
                window.Close();
            }
        }

        private abstract class ScatterModule { }

        private sealed class GrassScatterModule : ScatterModule { }

        private sealed class RockScatterModule : ScatterModule { }
    }

    internal abstract class SharedNameScatterModule { }
}

namespace Spellbound.Core.Editor.Tests.ScatterMeadow {
    internal sealed class StoneScatterModule : SharedNameScatterModule { }
}

namespace Spellbound.Core.Editor.Tests.ScatterQuarry {
    internal sealed class StoneScatterModule : SharedNameScatterModule { }
}
