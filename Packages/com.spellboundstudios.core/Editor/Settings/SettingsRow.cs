// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Controls.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Spellbound.Core.Settings.Editor {
    internal sealed class SettingsRow : SectionCard {
        private const string AssignLabel = "Assign";
        private const string CreateLabel = "Create";

        public SettingsRow(Type settingsType, string owner) : base(ObjectNames.NicifyVariableName(settingsType.Name)) {
            SettingsType = settingsType;
            Owner = owner ?? string.Empty;
            name = settingsType.FullName;
            tooltip = settingsType.FullName;
            AddToClassList(SettingsPage.RowClassName);
            OwnerLabel = new Label(Owner);
            OwnerLabel.AddToClassList(SettingsPage.OwnerClassName);
            Add(OwnerLabel);
            AssetLabel = new Label();
            AssetLabel.AddToClassList(SettingsPage.AssetClassName);
            Add(AssetLabel);
            AssignField = new ObjectField(AssignLabel) { objectType = settingsType, allowSceneObjects = false };
            AssignField.AddToClassList(SettingsPage.AssignClassName);
            AssignField.RegisterValueChangedCallback(change => Assign(change.newValue as SettingsAsset));
            Add(AssignField);
            CreateButton = new Button(Create) { text = CreateLabel };
            CreateButton.AddToClassList(SettingsPage.CreateClassName);
            Header.Add(CreateButton);
            Refresh();
        }

        public Type SettingsType { get; }
        public string Owner { get; }
        public Label OwnerLabel { get; }
        public Label AssetLabel { get; }
        public ObjectField AssignField { get; }
        public Button CreateButton { get; }

        public void CreateAt(string path) {
            SettingsAssignments.CreateAt(SettingsType, path);
            Refresh();
        }

        public void Refresh() {
            var assigned = SettingsAssignments.Assigned(SettingsType);
            AssetLabel.text = assigned != null ? AssetDatabase.GetAssetPath(assigned) : SettingsPage.DefaultsText;
            AssignField.SetValueWithoutNotify(assigned);
        }

        private void Assign(SettingsAsset asset) {
            SettingsAssignments.Assign(SettingsType, asset);
            Refresh();
        }

        private void Create() {
            var path = SettingsAssignments.PathFromDialog(SettingsType);

            if (!string.IsNullOrEmpty(path)) {
                CreateAt(path);
            }
        }
    }
}
