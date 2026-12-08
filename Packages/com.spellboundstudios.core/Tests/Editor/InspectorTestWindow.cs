// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using NUnit.Framework;
using Spellbound.Core.Authoring.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public sealed class InspectorTestWindow : IDisposable {
        private const int FramesToShow = 30;

        private static readonly Type InspectorType =
            typeof(UnityEditor.Editor).Assembly.GetType(DefinitionInspectorBanner.InspectorWindowTypeName);

        private InspectorTestWindow(EditorWindow window) {
            Window = window;
        }

        public EditorWindow Window { get; }
        public VisualElement Root => Window.rootVisualElement;
        public VisualElement MainContainer =>
            Root.Q<VisualElement>(className: DefinitionInspectorBanner.MainContainerClassName);
        public VisualElement Banner => Root.Q<VisualElement>(DefinitionInspectorBanner.ElementName);

        public bool IsLocked {
            get => (bool)InspectorType.GetProperty("isLocked").GetValue(Window);
            set => InspectorType.GetProperty("isLocked").SetValue(Window, value);
        }

        public static InspectorTestWindow Open() {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) {
                Assert.Ignore("An Inspector needs a graphics device; run this in an editor with one.");
            }

            var window = (EditorWindow)ScriptableObject.CreateInstance(InspectorType);
            window.Show();
            return new InspectorTestWindow(window);
        }

        public static IEnumerator Frames() {
            for (var frame = 0; frame < FramesToShow; frame++) {
                yield return null;
            }
        }

        public void Dispose() {
            if (Window == null) {
                return;
            }

            IsLocked = false;
            Window.Close();
        }
    }
}
