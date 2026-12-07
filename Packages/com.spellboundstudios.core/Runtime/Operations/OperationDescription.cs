// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Spellbound.Core.Hashing;

namespace Spellbound.Core.Operations {
    public sealed class OperationDescription {
        public string Group { get; }
        public string Name { get; }
        public string Summary { get; }
        public OperationEffect Effect { get; }
        public string Audience { get; }
        public OperationAvailability Availability { get; }
        public IReadOnlyList<ArgumentDescription> Arguments { get; }
        public ArgumentDescription Target { get; }
        public uint Identifier { get; }
        public string Line => Group + " " + Name;

        internal MethodInfo Method { get; }
        internal object Instance { get; }
        internal int ContextParameterIndex { get; }
        internal bool CanPreview => ContextParameterIndex >= 0;
        internal string AssemblyName => Method.DeclaringType?.Assembly.GetName().Name;

        internal OperationDescription(string group, OperationAttribute attribute, MethodInfo method, object instance,
            IReadOnlyList<ArgumentDescription> arguments, int contextParameterIndex) {
            Group = group;
            Name = attribute.Name;
            Summary = attribute.Description;
            Effect = attribute.Effect;
            Audience = string.IsNullOrWhiteSpace(attribute.Audience)
                ? OperationAudiences.Developer
                : attribute.Audience;
            Availability = attribute.Availability;
            Arguments = arguments;
            Target = FirstTarget(arguments);
            Method = method;
            Instance = instance;
            ContextParameterIndex = contextParameterIndex;
            Identifier = ComputeIdentifier(group, attribute.Name);
        }

        private static ArgumentDescription FirstTarget(IReadOnlyList<ArgumentDescription> arguments) {
            if (arguments == null) {
                return null;
            }

            foreach (var argument in arguments) {
                if (argument.IsTarget) {
                    return argument;
                }
            }

            return null;
        }

        public static uint ComputeIdentifier(string group, string name) {
            return StableHash.Fnv1A32(group + "." + name);
        }

        public string Usage() {
            return Usage(null);
        }

        public string Usage(ArgumentParserRegistry parsers) {
            var builder = new StringBuilder(Line);

            foreach (var argument in Arguments) {
                builder.Append(' ');

                if (argument.HasDefault) {
                    builder.Append("[--").Append(argument.Name).Append(" <")
                        .Append(ArgumentKinds.Describe(argument.Type, parsers)).Append('>');

                    if (argument.Default != null) {
                        builder.Append(" = ").Append(argument.DefaultText);
                    }

                    builder.Append(']');
                }
                else {
                    builder.Append("--").Append(argument.Name).Append(" <")
                        .Append(ArgumentKinds.Describe(argument.Type, parsers)).Append('>');
                }
            }

            return builder.ToString();
        }

        public override string ToString() {
            return Line;
        }
    }
}
