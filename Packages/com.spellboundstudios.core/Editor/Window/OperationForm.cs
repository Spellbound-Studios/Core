// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Operations;
using UnityEngine.UIElements;

namespace Spellbound.Core.Window.Editor {
    internal sealed class OperationForm {
        internal const string FieldNamePrefix = "argument-";

        private readonly List<ArgumentDescription> _arguments = new List<ArgumentDescription>();
        private readonly Dictionary<string, VisualElement> _fields =
            new Dictionary<string, VisualElement>(StringComparer.OrdinalIgnoreCase);

        public OperationForm(OperationDescription operation, ArgumentParserRegistry parsers) {
            Operation = operation ?? throw new ArgumentNullException(nameof(operation));
            Root = new VisualElement();

            if (operation.Target != null) {
                _arguments.Add(operation.Target);
            }

            foreach (var argument in operation.Arguments) {
                if (argument != operation.Target) {
                    _arguments.Add(argument);
                }
            }

            foreach (var argument in _arguments) {
                var field = CreateField(argument, parsers);
                field.name = FieldNamePrefix + argument.Name;
                field.tooltip = argument.Summary;
                _fields[argument.Name] = field;
                Root.Add(field);
            }
        }

        public event Action Changed;

        public OperationDescription Operation { get; }
        public VisualElement Root { get; }
        public IReadOnlyList<ArgumentDescription> Arguments => _arguments;

        public VisualElement FieldOf(string argument) {
            return _fields.TryGetValue(argument, out var field) ? field : null;
        }

        public string TextOf(string argument) {
            switch (FieldOf(argument)) {
                case Toggle toggle:
                    return toggle.value ? "true" : "false";
                case DropdownField choice:
                    return choice.value ?? string.Empty;
                case TextField text:
                    return text.value ?? string.Empty;
                default:
                    return string.Empty;
            }
        }

        public void SetText(string argument, string text) {
            switch (FieldOf(argument)) {
                case Toggle toggle:
                    toggle.SetValueWithoutNotify(string.Equals(text, "true", StringComparison.OrdinalIgnoreCase));
                    break;
                case DropdownField choice:
                    choice.SetValueWithoutNotify(text ?? string.Empty);
                    break;
                case TextField field:
                    field.SetValueWithoutNotify(text ?? string.Empty);
                    break;
            }
        }

        public bool TryBind(ArgumentParserRegistry parsers, out object[] values, out string failure) {
            var tokens = new List<LineToken>();

            foreach (var argument in Operation.Arguments) {
                var text = TextOf(argument.Name);

                if (string.IsNullOrEmpty(text)) {
                    continue;
                }

                tokens.Add(new LineToken("--" + argument.Name, false));
                tokens.Add(new LineToken(text, true));
            }

            try {
                if (ArgumentBinder.TryBind(Operation, tokens, parsers, out var bound, out failure)) {
                    values = bound.Values;
                    return true;
                }
            }
            catch (OperationException exception) {
                failure = string.IsNullOrWhiteSpace(exception.Hint)
                    ? exception.Message
                    : exception.Message + "\n" + exception.Hint;
            }

            values = null;
            return false;
        }

        public static string DefaultText(ArgumentDescription argument, ArgumentParserRegistry parsers) {
            if (!argument.HasDefault || argument.Default == null) {
                return string.Empty;
            }

            var type = Nullable.GetUnderlyingType(argument.Type) ?? argument.Type;
            var value = type.IsEnum && !(argument.Default is Enum)
                ? Enum.ToObject(type, argument.Default)
                : argument.Default;
            return OperationLineFormatter.FormatValue(value, argument.Type, parsers);
        }

        private VisualElement CreateField(ArgumentDescription argument, ArgumentParserRegistry parsers) {
            if (argument.Type == typeof(bool)) {
                var toggle = new Toggle(argument.Name) { value = argument.Default is bool flag && flag };
                toggle.RegisterValueChangedCallback(_ => Changed?.Invoke());
                return toggle;
            }

            var choices = Choices(argument, parsers);

            if (choices.Count > 0) {
                if (argument.HasDefault) {
                    choices.Insert(0, string.Empty);
                }

                var choice = new DropdownField(argument.Name) { choices = choices };
                choice.SetValueWithoutNotify(DefaultText(argument, parsers));
                choice.RegisterValueChangedCallback(_ => Changed?.Invoke());
                return choice;
            }

            var field = new TextField(argument.Name) { value = DefaultText(argument, parsers) };
            field.textEdition.placeholder = parsers.Expected(argument.Type);
            field.RegisterValueChangedCallback(_ => Changed?.Invoke());
            return field;
        }

        private static List<string> Choices(ArgumentDescription argument, ArgumentParserRegistry parsers) {
            if (argument.LegalValues.Count > 0) {
                return new List<string>(argument.LegalValues);
            }

            if (ArgumentKinds.Word(argument.Type) == ArgumentKinds.ListOf) {
                return new List<string>();
            }

            return new List<string>(parsers.LegalValues(argument.Type));
        }
    }
}
