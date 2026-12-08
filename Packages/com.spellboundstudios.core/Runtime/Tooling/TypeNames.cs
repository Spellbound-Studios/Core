// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Text;

namespace Spellbound.Core.Tooling {
    public static class TypeNames {
        public static string Readable(Type type) {
            if (type == null) {
                return "void";
            }

            if (type.IsByRef) {
                return Readable(type.GetElementType());
            }

            var nullable = Nullable.GetUnderlyingType(type);

            if (nullable != null) {
                return Readable(nullable) + "?";
            }

            if (type.IsArray) {
                return Readable(type.GetElementType()) + "[]";
            }

            if (type.IsGenericType) {
                var name = type.Name;
                var tick = name.IndexOf('`');
                var builder = new StringBuilder(tick > 0 ? name.Substring(0, tick) : name).Append('<');
                var arguments = type.GetGenericArguments();

                for (var index = 0; index < arguments.Length; index++) {
                    builder.Append(index > 0 ? ", " : string.Empty).Append(Readable(arguments[index]));
                }

                return builder.Append('>').ToString();
            }

            return Keywords.TryGetValue(type, out var keyword) ? keyword : type.Name;
        }

        private static readonly Dictionary<Type, string> Keywords = new Dictionary<Type, string> {
            { typeof(void), "void" },
            { typeof(string), "string" },
            { typeof(bool), "bool" },
            { typeof(int), "int" },
            { typeof(uint), "uint" },
            { typeof(long), "long" },
            { typeof(ulong), "ulong" },
            { typeof(short), "short" },
            { typeof(ushort), "ushort" },
            { typeof(byte), "byte" },
            { typeof(sbyte), "sbyte" },
            { typeof(float), "float" },
            { typeof(double), "double" },
            { typeof(decimal), "decimal" },
            { typeof(char), "char" },
            { typeof(object), "object" }
        };
    }
}
