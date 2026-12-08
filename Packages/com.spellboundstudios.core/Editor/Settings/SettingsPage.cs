// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Controls.Editor;
using UnityEngine.UIElements;

namespace Spellbound.Core.Settings.Editor {
    internal sealed class SettingsPage : VisualElement {
        public const string ClassName = "sb-settings-page";
        public const string RowClassName = ClassName + "__row";
        public const string OwnerClassName = ClassName + "__owner";
        public const string AssetClassName = ClassName + "__asset";
        public const string AssignClassName = ClassName + "__assign";
        public const string CreateClassName = ClassName + "__create";
        public const string DefaultsText = "Defaults";
        public const string Title = "Spellbound";

        private const string Sentence =
            "Each settings type reads the asset assigned here, or its class's own values where it shows Defaults.";

        private readonly List<SettingsRow> _rows = new List<SettingsRow>();

        public SettingsPage(IEnumerable<Type> settingsTypes, Func<Type, string> ownerOf) {
            if (settingsTypes == null) {
                throw new ArgumentNullException(nameof(settingsTypes));
            }

            if (ownerOf == null) {
                throw new ArgumentNullException(nameof(ownerOf));
            }

            AddToClassList(ClassName);
            EditorLook.Dress(this);
            Header = new HeaderBar(Title) { Sentence = Sentence };
            Add(Header);

            foreach (var settingsType in settingsTypes) {
                _rows.Add(new SettingsRow(settingsType, ownerOf(settingsType)));
            }

            _rows.Sort(CompareRows);

            foreach (var row in _rows) {
                Add(row);
            }
        }

        public HeaderBar Header { get; }
        public IReadOnlyList<SettingsRow> Rows => _rows;

        public void Refresh() {
            foreach (var row in _rows) {
                row.Refresh();
            }
        }

        private static int CompareRows(SettingsRow left, SettingsRow right) {
            var byOwner = string.CompareOrdinal(left.Owner, right.Owner);
            return byOwner != 0
                ? byOwner
                : string.CompareOrdinal(left.SettingsType.FullName, right.SettingsType.FullName);
        }
    }
}
