// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Console {
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public class ConsoleUtilityCommandAttribute : Attribute {
        public string CommandName { get; }

        public string Description { get; }

        public ConsoleUtilityCommandAttribute(string commandName, string description = null) {
            CommandName = commandName;
            Description = description ?? $"Executes {commandName}";
        }
    }
}