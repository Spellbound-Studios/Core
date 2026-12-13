// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Tooling {
    [CustomPropertyDrawer(typeof(ImmutableAttribute))]
    public class ImmutableDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var value = StableIdValueOf(property);

            if (value == null)
                return null;

            var field = new TextField(property.displayName) { isReadOnly = true };
            field.AddToClassList(BaseField<string>.alignedFieldUssClassName);
            field.SetValueWithoutNotify(TextOf(value));
            field.TrackPropertyValue(value, tracked => field.SetValueWithoutNotify(TextOf(tracked)));
            return field;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            var value = StableIdValueOf(property);

            if (value != null) {
                EditorGUI.SelectableLabel(EditorGUI.PrefixLabel(position, label), TextOf(value),
                    EditorStyles.textField);
                return;
            }

            var old = GUI.enabled;

            if (old)
                GUI.enabled = false;

            EditorGUI.PropertyField(position, property, label);

            if (old)
                GUI.enabled = true;
        }

        private static SerializedProperty StableIdValueOf(SerializedProperty property) {
            if (property.propertyType != SerializedPropertyType.Generic || property.type != nameof(StableId))
                return null;

            var value = property.FindPropertyRelative(StableId.ValueFieldName);
            return value != null && value.propertyType == SerializedPropertyType.Integer ? value : null;
        }

        private static string TextOf(SerializedProperty value) => new StableId(value.ulongValue).ToString();
    }
}
