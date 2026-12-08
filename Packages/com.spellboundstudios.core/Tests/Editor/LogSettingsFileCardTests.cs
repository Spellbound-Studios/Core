// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Logging.Editor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class LogSettingsFileCardTests {
        private LogConfig _config;
        private UnityEditor.Editor _inspector;

        [SetUp]
        public void SetUp() {
            _config = ScriptableObject.CreateInstance<LogConfig>();
        }

        [TearDown]
        public void TearDown() {
            if (_inspector != null) {
                Object.DestroyImmediate(_inspector);
            }

            Object.DestroyImmediate(_config);
        }

        [Test]
        public void TheFileCardBindsTheSizeCapAfterTheQueueLimit() {
            _config.maximumFileBytes = 131072;
            _inspector = UnityEditor.Editor.CreateEditor(_config);
            var card = _inspector.CreateInspectorGUI().Q<VisualElement>(LogSettingsInspector.FileCardName);

            var numbers = card.Query<IntegerField>().ToList();

            CollectionAssert.AreEqual(
                new[] { nameof(LogConfig.fileQueueLimit), nameof(LogConfig.maximumFileBytes) },
                numbers.Select(field => field.bindingPath).ToArray());
            Assert.AreEqual("Largest file in bytes", numbers[1].label);
            Assert.AreEqual(131072, numbers[1].value);
        }
    }
}
