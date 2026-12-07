// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spellbound.Core.Operations {
    internal static class ArgumentKinds {
        public const string Text = "text";
        public const string Integer = "integer";
        public const string Number = "number";
        public const string TrueOrFalse = "true or false";
        public const string OneOf = "one of";
        public const string ListOf = "list of";
        public const string TwoNumbers = "x,y";
        public const string ThreeNumbers = "x,y,z";
        public const string FourNumbers = "x,y,z,w";
        public const string TwoIntegers = "x,y as integers";
        public const string ThreeIntegers = "x,y,z as integers";
        public const string Rotation = "euler x,y,z";
        public const string Colour = "colour";
        public const string SceneObject = "scene object";
        public const string Asset = "asset";
        public const string Value = "value";

        public static readonly IReadOnlyList<string> All = new[] {
            Text, Integer, Number, TrueOrFalse, OneOf, ListOf, TwoNumbers, ThreeNumbers, FourNumbers, TwoIntegers,
            ThreeIntegers, Rotation, Colour, SceneObject, Asset, Value
        };

        public static string Word(Type type) {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;

            if (underlying == typeof(string)) {
                return Text;
            }

            if (underlying == typeof(bool)) {
                return TrueOrFalse;
            }

            if (underlying == typeof(int) || underlying == typeof(long) || underlying == typeof(short)
                || underlying == typeof(byte) || underlying == typeof(sbyte) || underlying == typeof(uint)
                || underlying == typeof(ulong) || underlying == typeof(ushort)) {
                return Integer;
            }

            if (underlying == typeof(float) || underlying == typeof(double) || underlying == typeof(decimal)) {
                return Number;
            }

            if (underlying.IsEnum) {
                return OneOf;
            }

            if (ElementType(underlying) != null) {
                return ListOf;
            }

            if (underlying == typeof(Vector2)) {
                return TwoNumbers;
            }

            if (underlying == typeof(Vector3)) {
                return ThreeNumbers;
            }

            if (underlying == typeof(Vector4)) {
                return FourNumbers;
            }

            if (underlying == typeof(Vector2Int)) {
                return TwoIntegers;
            }

            if (underlying == typeof(Vector3Int)) {
                return ThreeIntegers;
            }

            if (underlying == typeof(Quaternion)) {
                return Rotation;
            }

            if (underlying == typeof(Color)) {
                return Colour;
            }

            if (underlying == typeof(GameObject) || typeof(Component).IsAssignableFrom(underlying)) {
                return SceneObject;
            }

            if (typeof(UnityEngine.Object).IsAssignableFrom(underlying)) {
                return Asset;
            }

            return Value;
        }

        public static string Describe(Type type, ArgumentParserRegistry parsers) {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;
            var word = Word(underlying);

            if (word == Value && parsers != null && parsers.TryDeclaredExpected(underlying, out var declared)) {
                return declared;
            }

            if (word == OneOf) {
                return OneOf + " " + string.Join(", ", Enum.GetNames(underlying));
            }

            if (word == ListOf) {
                return ListOf + " " + Describe(ElementType(underlying), parsers);
            }

            return word;
        }

        private static Type ElementType(Type type) {
            if (type.IsArray && type.GetArrayRank() == 1) {
                return type.GetElementType();
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) {
                return type.GetGenericArguments()[0];
            }

            return null;
        }
    }
}
