// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Operations;
using Spellbound.Core.Window.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public sealed class OperationsPageFixture : IDisposable {
        private readonly List<EditorWindow> _windows = new List<EditorWindow>();
        private readonly List<OperationHost> _hosts = new List<OperationHost>();
        private readonly string _clipboard = EditorGUIUtility.systemCopyBuffer;

        public OperationsPageFixture() {
            Settings = ScriptableObject.CreateInstance<OperationSettings>();
            Forms = new FixtureFormOperations();
            Host = CreateHost(Forms);
            Prefix = "Spellbound.Core.Editor.Tests.OperationsPage." + Guid.NewGuid().ToString("N") + ".";
        }

        public OperationSettings Settings { get; }
        public FixtureFormOperations Forms { get; }
        public OperationHost Host { get; }
        public string Prefix { get; }
        public OperationsPage Page { get; private set; }
        public VisualElement Content { get; private set; }

        public OperationHost CreateHost(FixtureFormOperations forms) {
            var host = new OperationHost(new OperationCatalog(() => new[] {
                typeof(FixtureOperations).Assembly, typeof(OperationHost).Assembly,
                typeof(Spellbound.Core.Operations.Editor.AssetArgumentTypeParser).Assembly
            }), () => Settings);
            host.Catalog.Register(forms);
            host.Parsers.Register(new FixtureFormCodeParser());
            host.Parsers.Register(new FixtureShapeParser());
            _hosts.Add(host);
            return host;
        }

        public OperationsPage Open(Func<OperationHost> hostSource = null) {
            Page = new OperationsPage(hostSource ?? (() => Host), Prefix);
            Content = Page.CreateContent();
            _windows.Add(ControlTestWindow.Open(Content));
            return Page;
        }

        public T Field<T>(string argument) where T : VisualElement {
            return Content.Q<T>(OperationForm.FieldNamePrefix + argument);
        }

        public Button Named(string name) {
            return Content.Q<Button>(name);
        }

        public string LineText => Content.Q<Label>(OperationsPage.LineName).text;

        public List<VisualElement> HistoryRows() {
            return Content.Query<VisualElement>(OperationsPage.HistoryEntryName).ToList();
        }

        public void Dispose() {
            foreach (var window in _windows) {
                if (window != null) {
                    window.Close();
                }
            }

            foreach (var host in _hosts) {
                foreach (var group in host.Catalog.Groups) {
                    foreach (var operation in group.Operations) {
                        SessionState.EraseString(Prefix + "Operation");

                        foreach (var argument in operation.Arguments) {
                            SessionState.EraseString(Prefix + "Field." + operation.Line + "." + argument.Name);
                        }
                    }
                }
            }

            EditorGUIUtility.systemCopyBuffer = _clipboard;
            Object.DestroyImmediate(Settings);
        }
    }
}
