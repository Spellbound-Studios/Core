// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Spellbound.Core.Hashing;

namespace Spellbound.Core.Packing {
    public static class PackedLayoutFingerprint {
        public const ulong ReferenceLayoutFingerprint = 0xb212d38abf866316UL;

        public static ulong Of(Type type) => Of(type, out _);

        public static ulong Of(Type type, out bool coversEncoding) {
            if (type == null) {
                throw new ArgumentNullException(nameof(type));
            }

            var shape = StableHash.Fnv1A64(PackedLayoutDescription.DescribeShape(type));
            coversEncoding = TrySampleBytes(PackedLayoutDescription.InnermostElementType(type), out var sampleBytes);
            return StableHash.Fnv1A64(sampleBytes, shape);
        }

        private static bool TrySampleBytes(Type type, out byte[] sampleBytes) {
            sampleBytes = Array.Empty<byte>();

            if (!typeof(IPacker).IsAssignableFrom(type) || type.IsAbstract || type.IsInterface) {
                return false;
            }

            try {
                var counter = 0;
                var sample = (IPacker)Sample(type, ref counter, new List<Type>());

                if (sample == null) {
                    return false;
                }

                sampleBytes = Packer.ToBytes(in sample);
                return true;
            }
            catch (Exception) {
                return false;
            }
        }

        private static object Sample(Type type, ref int counter, List<Type> filling) {
            if (type == typeof(string)) {
                return (++counter).ToString(CultureInfo.InvariantCulture);
            }

            if (type.IsEnum) {
                return Enum.ToObject(type, ++counter);
            }

            if (type.IsPrimitive || type == typeof(decimal)) {
                return Primitive(type, ++counter);
            }

            if (type.IsArray) {
                var element = type.GetElementType();
                var single = !filling.Contains(element) && type.GetArrayRank() == 1;
                var array = Array.CreateInstance(element, single ? 1 : 0);

                if (single) {
                    array.SetValue(Sample(element, ref counter, filling), 0);
                }

                return array;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) {
                var element = type.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(type);

                if (!filling.Contains(element)) {
                    list.Add(Sample(element, ref counter, filling));
                }

                return list;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>)) {
                var arguments = type.GetGenericArguments();
                var dictionary = (IDictionary)Activator.CreateInstance(type);

                if (!filling.Contains(arguments[0]) && !filling.Contains(arguments[1])) {
                    var key = Sample(arguments[0], ref counter, filling);
                    var value = Sample(arguments[1], ref counter, filling);

                    if (key != null && value != null) {
                        dictionary.Add(key, value);
                    }
                }

                return dictionary;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(HashSet<>)) {
                var element = type.GetGenericArguments()[0];
                var hashSet = Activator.CreateInstance(type);

                if (!filling.Contains(element)) {
                    var sample = Sample(element, ref counter, filling);

                    if (sample != null) {
                        type.GetMethod(nameof(HashSet<object>.Add)).Invoke(hashSet, new[] { sample });
                    }
                }

                return hashSet;
            }

            if (type.IsPointer || type.IsInterface || type.IsAbstract || type.ContainsGenericParameters) {
                return null;
            }

            if (!type.IsValueType && (PackedLayoutDescription.IsFromEngineOrRuntime(type)
                                      || type.GetConstructor(Type.EmptyTypes) == null)) {
                return null;
            }

            var instance = Activator.CreateInstance(type);

            if (filling.Contains(type)) {
                return type.IsValueType ? instance : null;
            }

            filling.Add(type);

            foreach (var field in PackedLayoutDescription.OrderedFields(type)) {
                field.SetValue(instance, Sample(field.FieldType, ref counter, filling));
            }

            filling.RemoveAt(filling.Count - 1);
            return instance;
        }

        private static object Primitive(Type type, int value) {
            if (type == typeof(bool)) {
                return (value & 1) == 1;
            }

            if (type == typeof(char)) {
                return (char)('A' + value % 26);
            }

            if (type == typeof(float)) {
                return value + 0.5f;
            }

            if (type == typeof(double)) {
                return value + 0.5d;
            }

            if (type == typeof(IntPtr) || type == typeof(UIntPtr)) {
                return Activator.CreateInstance(type);
            }

            return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
        }
    }
}
