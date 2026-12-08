// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Operations {
    public static class OperationLineFormatter {
        private const string ScenePrefix = "scene:";
        private const string AssetPrefix = "asset:";

        public static string Format(OperationDescription operation, IReadOnlyList<object> values,
            ArgumentParserRegistry parsers, bool confirmed = false, bool dryRun = false) {
            if (operation == null) {
                throw new ArgumentNullException(nameof(operation));
            }

            var given = values ?? Array.Empty<object>();

            if (given.Count != operation.Arguments.Count) {
                throw new ArgumentException(operation.Line + " takes " + operation.Arguments.Count + " values; "
                                            + given.Count + " were given.", nameof(values));
            }

            var tokens = new List<LineToken> {
                new LineToken(operation.Group, false), new LineToken(operation.Name, false)
            };
            var positional = true;

            for (var index = 0; index < given.Count; index++) {
                var argument = operation.Arguments[index];
                var value = given[index];

                if (argument.HasDefault && Equals(value, argument.Default)) {
                    positional = false;
                    continue;
                }

                if (value == null) {
                    throw new ArgumentException("--" + argument.Name + " of " + operation.Line
                                                + " has no value a line can carry.", nameof(values));
                }

                if (!positional) {
                    tokens.Add(new LineToken("--" + argument.Name, false));
                }

                tokens.Add(new LineToken(FormatValue(value, argument.Type, parsers), true));
            }

            if (confirmed) {
                tokens.Add(new LineToken("--" + ArgumentBinder.ConfirmFlag, false));
            }

            if (dryRun) {
                tokens.Add(new LineToken("--" + ArgumentBinder.DryRunFlag, false));
            }

            return LineTokenizer.Join(tokens);
        }

        internal static string FormatValue(object value, ArgumentParserRegistry parsers = null) {
            return FormatValue(value, null, parsers);
        }

        internal static string FormatValue(object value, Type declaredType, ArgumentParserRegistry parsers) {
            if (parsers != null && parsers.TryFormat(value, declaredType, out var written)) {
                return written;
            }

            switch (value) {
                case null:
                    return string.Empty;
                case string text:
                    return text;
                case bool flag:
                    return flag ? "true" : "false";
                case Enum member:
                    return member.ToString();
                case float number:
                    return number.ToString("R", CultureInfo.InvariantCulture);
                case double number:
                    return number.ToString("R", CultureInfo.InvariantCulture);
                case Vector2 vector:
                    return Components(vector.x, vector.y);
                case Vector3 vector:
                    return Components(vector.x, vector.y, vector.z);
                case Vector4 vector:
                    return Components(vector.x, vector.y, vector.z, vector.w);
                case Vector2Int vector:
                    return Components(vector.x, vector.y);
                case Vector3Int vector:
                    return Components(vector.x, vector.y, vector.z);
                case Quaternion rotation:
                    var euler = rotation.eulerAngles;
                    return Components(euler.x, euler.y, euler.z);
                case Color colour:
                    return Components(colour.r, colour.g, colour.b, colour.a);
                case GameObject sceneObject:
                    return ScenePrefix + ScenePath(sceneObject.transform);
                case Component component:
                    return ScenePrefix + ScenePath(component.transform);
                case Object asset:
                    return AssetPrefix + AssetReference(asset);
                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.InvariantCulture);
                case IEnumerable items:
                    return Items(items, ElementType(declaredType), parsers);
                default:
                    return value.ToString();
            }
        }

        private static string Components(params float[] components) {
            var texts = new string[components.Length];

            for (var index = 0; index < components.Length; index++) {
                texts[index] = components[index].ToString("R", CultureInfo.InvariantCulture);
            }

            return string.Join(",", texts);
        }

        private static string Components(params int[] components) {
            var texts = new string[components.Length];

            for (var index = 0; index < components.Length; index++) {
                texts[index] = components[index].ToString(CultureInfo.InvariantCulture);
            }

            return string.Join(",", texts);
        }

        private static Type ElementType(Type declaredType) {
            if (declaredType == null) {
                return null;
            }

            if (declaredType.IsArray) {
                return declaredType.GetElementType();
            }

            return declaredType.IsGenericType && declaredType.GetGenericTypeDefinition() == typeof(List<>)
                ? declaredType.GetGenericArguments()[0]
                : null;
        }

        private static string Items(IEnumerable items, Type elementType, ArgumentParserRegistry parsers) {
            var builder = new StringBuilder();
            var first = true;

            foreach (var item in items) {
                if (!first) {
                    builder.Append(',');
                }

                builder.Append(FormatValue(item, elementType, parsers));
                first = false;
            }

            return builder.ToString();
        }

        private static string ScenePath(Transform transform) {
            var builder = new StringBuilder();

            for (var current = transform; current != null; current = current.parent) {
                builder.Insert(0, "/" + current.name);
            }

            return builder.ToString();
        }

        private static string AssetReference(Object asset) {
#if UNITY_EDITOR
            var path = UnityEditor.AssetDatabase.GetAssetPath(asset);

            if (!string.IsNullOrEmpty(path)) {
                return path;
            }
#endif
            return asset.name;
        }
    }
}
