// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Console {
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class ConsoleCommandClassAttribute : Attribute {
        public string Name { get; }
        public string[] Aliases { get; }

        public ConsoleCommandClassAttribute(string name, params string[] aliases) {
            Name = name;
            Aliases = aliases ?? Array.Empty<string>();
        }
    }
}