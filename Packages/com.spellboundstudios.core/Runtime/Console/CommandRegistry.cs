// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Spellbound.Core.Tooling;
using UnityEngine;

namespace Spellbound.Core.Console {
    public class CommandRegistry {
        private static CommandRegistry _instance;
        public static CommandRegistry Instance => _instance ??= new CommandRegistry();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() => _instance = null;

        private readonly Dictionary<string, ICommand> _commands =
                CommandRegistryUtilities.CreateCaseInsensitiveDictionary<ICommand>();

        private readonly Dictionary<string, string> _aliases =
                CommandRegistryUtilities.CreateCaseInsensitiveDictionary<string>();

        private CommandRegistry() { }
        public static CommandRegistry CreateInstance() => new();

        public void AutoRegisterCommands() {
            var assemblies = CommandRegistryUtilities.GetScannableAssemblies();

            foreach (var assembly in assemblies) {
                try {
                    AutoRegisterCommandsFromAssembly(assembly);
                }
                catch (Exception ex) {
                    CommandRegistryUtilities.LogAssemblyScanError(assembly.FullName, ex.Message);
                }
            }
        }

        public void AutoRegisterCommandsFromAssembly(Assembly assembly) {
            var commandTypes = AssemblyScanning.LoadableTypes(assembly)
                    .Where(t => t.IsClass && !t.IsAbstract && typeof(ICommand).IsAssignableFrom(t))
                    .Where(t => t.GetCustomAttribute<ConsoleCommandClassAttribute>() != null);

            foreach (var type in commandTypes) {
                try {
                    var attribute = type.GetCustomAttribute<ConsoleCommandClassAttribute>();
                    var command = (ICommand)Activator.CreateInstance(type);

                    Register(command, attribute.Aliases);
                }
                catch (Exception ex) {
                    Debug.LogError($"Failed to register command {type.Name}: {ex.Message}");
                }
            }
        }

        public void Register(ICommand command, params string[] aliases) {
            if (command == null)
                throw new ArgumentNullException(nameof(command));

            CommandRegistryUtilities.ValidateCommandName(command.Name, nameof(command.Name));

            var commandName = CommandRegistryUtilities.NormalizeCommandName(command.Name);

            if (!_commands.TryAdd(commandName, command)) {
                CommandRegistryUtilities.LogDuplicateCommand(commandName, $"ICommand: {command.GetType().Name}");

                return;
            }

            if (aliases != null) {
                foreach (var alias in aliases) {
                    var normalizedAlias = CommandRegistryUtilities.NormalizeCommandName(alias);

                    if (normalizedAlias != null)
                        _aliases[normalizedAlias] = commandName;
                }
            }
        }

        public bool Unregister(string commandName) {
            var normalizedName = CommandRegistryUtilities.NormalizeCommandName(commandName);

            if (normalizedName == null)
                return false;

            var aliasesToRemove = _aliases
                    .Where(kvp => kvp.Value == normalizedName)
                    .Select(kvp => kvp.Key)
                    .ToList();

            foreach (var alias in aliasesToRemove)
                _aliases.Remove(alias);

            return _commands.Remove(normalizedName);
        }

        public bool TryGetCommand(string name, out ICommand command) {
            var normalizedName = CommandRegistryUtilities.NormalizeCommandName(name);

            if (normalizedName == null) {
                command = null;

                return false;
            }

            if (_commands.TryGetValue(normalizedName, out command))
                return true;

            return _aliases.TryGetValue(normalizedName, out var commandName) &&
                   _commands.TryGetValue(commandName, out command);
        }

        public CommandResult ExecuteCommand(string input) {
            var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                return CommandResult.Fail("Empty command");

            var commandName = parts[0];
            var args = parts.Skip(1).ToArray();

            if (TryGetCommand(commandName, out var command))
                return command.Execute(args);

            if (AttributeCommandRegistry.HasUtilityCommand(commandName))
                return AttributeCommandRegistry.ExecuteUtilityCommand(commandName, args);

            return CommandResult.Fail($"Unknown command: '{commandName}'\nType 'help' for available commands.");
        }

        public IEnumerable<ICommand> GetAllCommands() => _commands.Values;

        public void Clear() {
            _commands.Clear();
            _aliases.Clear();
        }
    }
}