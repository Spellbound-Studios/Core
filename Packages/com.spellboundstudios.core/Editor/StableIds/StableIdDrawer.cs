// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.StableIds.Editor {
    [CustomPropertyDrawer(typeof(StableId))]
    internal sealed class StableIdDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var value = property.FindPropertyRelative(StableId.ValueFieldName);
            var field = new TextField(property.displayName) { isDelayed = true };
            field.AddToClassList(BaseField<string>.alignedFieldUssClassName);
            field.SetValueWithoutNotify(TextOf(value));
            field.RegisterValueChangedCallback(changed => {
                if (TryRead(changed.newValue, out var typed)) {
                    value.ulongValue = typed.Value;
                    value.serializedObject.ApplyModifiedProperties();
                }

                field.SetValueWithoutNotify(TextOf(value));
            });
            field.TrackPropertyValue(value, tracked => field.SetValueWithoutNotify(TextOf(tracked)));
            return field;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            var value = property.FindPropertyRelative(StableId.ValueFieldName);
            label = EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();
            var typed = EditorGUI.DelayedTextField(position, label, TextOf(value));

            if (EditorGUI.EndChangeCheck() && TryRead(typed, out var id)) {
                value.ulongValue = id.Value;
            }

            EditorGUI.EndProperty();
        }

        internal static bool TryRead(string typed, out StableId id) => StableId.TryParse(typed, out id);

        private static string TextOf(SerializedProperty value) => new StableId(value.ulongValue).ToString();
    }
}
