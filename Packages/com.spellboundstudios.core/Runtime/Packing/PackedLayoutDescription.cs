// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Spellbound.Core.Packing {
    internal static class PackedLayoutDescription {
        private const BindingFlags FieldFlags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly string[] NonExpandedAssemblyPrefixes = {
            "System", "mscorlib", "netstandard", "UnityEngine", "Unity."
        };

        public static string Describe(Type type) {
            if (type == null) {
                throw new ArgumentNullException(nameof(type));
            }

            var builder = new StringBuilder();
            builder.Append(TypeName(type, true));
            var expanding = new List<Type> { type };
            AppendFields(builder, type, 1, expanding, true);
            return builder.ToString();
        }

        public static string DescribeShape(Type type) {
            if (type == null) {
                throw new ArgumentNullException(nameof(type));
            }

            var builder = new StringBuilder();
            builder.Append(TypeName(type, false));
            var element = InnermostElementType(type);

            if (element != type) {
                if (ShouldExpand(element)) {
                    AppendFields(builder, element, 1, new List<Type> { element }, false);
                }

                return builder.ToString();
            }

            AppendFields(builder, type, 1, new List<Type> { type }, false);
            return builder.ToString();
        }

        public static List<FieldInfo> OrderedFields(Type type) {
            var chain = new List<Type>();
            for (var current = type;
                 current != null && current != typeof(object) && current != typeof(ValueType);
                 current = current.BaseType) {
                chain.Add(current);
            }

            chain.Reverse();
            var ordered = new List<FieldInfo>();
            foreach (var declaringType in chain) {
                var fields = declaringType.GetFields(FieldFlags);
                Array.Sort(fields, (left, right) => left.MetadataToken.CompareTo(right.MetadataToken));
                ordered.AddRange(fields);
            }

            return ordered;
        }

        public static Type InnermostElementType(Type type) {
            while (true) {
                if (type.IsArray) {
                    type = type.GetElementType();
                }
                else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) {
                    type = type.GetGenericArguments()[0];
                }
                else {
                    return type;
                }
            }
        }

        public static bool IsFromEngineOrRuntime(Type type) {
            var assemblyName = type.Assembly.GetName().Name;
            foreach (var prefix in NonExpandedAssemblyPrefixes) {
                if (assemblyName.StartsWith(prefix, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }

        private static void AppendFields(StringBuilder builder, Type type, int depth, List<Type> expanding,
            bool withNames) {
            foreach (var field in OrderedFields(type)) {
                AppendField(builder, field, depth, expanding, withNames);
            }
        }

        private static void AppendField(StringBuilder builder, FieldInfo field, int depth, List<Type> expanding,
            bool withNames) {
            var fieldType = field.FieldType;
            builder.Append('\n').Append(' ', depth * 2);
            if (withNames) {
                builder.Append(field.Name).Append(" : ");
            }

            if (fieldType.IsEnum) {
                if (withNames) {
                    builder.Append(TypeName(fieldType, true));
                }

                builder.Append('(')
                    .Append(TypeName(Enum.GetUnderlyingType(fieldType), withNames))
                    .Append(')');
                return;
            }

            builder.Append(TypeName(fieldType, withNames));
            var expandedType = InnermostElementType(fieldType);
            if (ShouldExpand(expandedType) && !expanding.Contains(expandedType)) {
                expanding.Add(expandedType);
                AppendFields(builder, expandedType, depth + 1, expanding, withNames);
                expanding.RemoveAt(expanding.Count - 1);
            }
        }

        private static bool ShouldExpand(Type type) {
            if (!type.IsValueType || type.IsPrimitive || type.IsEnum || type.IsGenericType || type.IsPointer) {
                return false;
            }

            return !IsFromEngineOrRuntime(type);
        }

        private static string TypeName(Type type, bool withNames) {
            if (type.IsArray) {
                return TypeName(type.GetElementType(), withNames) + "[]";
            }

            if (type.IsGenericType && !type.IsGenericTypeDefinition) {
                var definitionName = type.GetGenericTypeDefinition().FullName ?? type.Name;
                var backtick = definitionName.IndexOf('`');
                if (backtick >= 0) {
                    definitionName = definitionName.Substring(0, backtick);
                }

                if (!withNames && !IsFromEngineOrRuntime(type)) {
                    definitionName = type.IsValueType ? "struct" : "class";
                }

                var arguments = type.GetGenericArguments();
                var names = new string[arguments.Length];
                for (var index = 0; index < arguments.Length; index++) {
                    names[index] = TypeName(arguments[index], withNames);
                }

                return definitionName + "<" + string.Join(", ", names) + ">";
            }

            if (!withNames && !type.IsPrimitive && !type.IsPointer && !IsFromEngineOrRuntime(type)) {
                if (type.IsEnum) {
                    return "(" + TypeName(Enum.GetUnderlyingType(type), false) + ")";
                }

                return type.IsValueType ? "struct" : "class";
            }

            return type.FullName ?? type.Name;
        }
    }
}
