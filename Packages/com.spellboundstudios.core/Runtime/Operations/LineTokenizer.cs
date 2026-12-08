// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.Text;

namespace Spellbound.Core.Operations {
    internal static class LineTokenizer {
        public static bool TryTokenize(string line, out List<LineToken> tokens, out string error) {
            tokens = new List<LineToken>();
            error = null;

            if (string.IsNullOrWhiteSpace(line)) {
                return true;
            }

            var current = new StringBuilder();
            var inQuotes = false;
            var hasToken = false;
            var sawQuote = false;

            for (var i = 0; i < line.Length; i++) {
                var character = line[i];

                if (inQuotes) {
                    if (character == '\\' && i + 1 < line.Length && (line[i + 1] == '"' || line[i + 1] == '\\')) {
                        current.Append(line[i + 1]);
                        i++;
                        continue;
                    }

                    if (character == '"') {
                        inQuotes = false;
                        continue;
                    }

                    current.Append(character);
                    continue;
                }

                if (character == '"') {
                    inQuotes = true;
                    hasToken = true;
                    sawQuote = true;
                    continue;
                }

                if (char.IsWhiteSpace(character)) {
                    if (hasToken) {
                        tokens.Add(new LineToken(current.ToString(), sawQuote));
                        current.Clear();
                        hasToken = false;
                        sawQuote = false;
                    }

                    continue;
                }

                current.Append(character);
                hasToken = true;
            }

            if (inQuotes) {
                error = "the line has an unclosed quote";
                return false;
            }

            if (hasToken) {
                tokens.Add(new LineToken(current.ToString(), sawQuote));
            }

            return true;
        }

        public static bool TryFillPlaceholders(List<LineToken> tokens, IReadOnlyDictionary<string, string> placeholders,
            out bool filledAny, out string error) {
            error = null;
            filledAny = false;

            for (var i = 0; i < tokens.Count; i++) {
                var token = tokens[i];
                var text = token.Text;

                if (text.IndexOf('{') < 0 && text.IndexOf('}') < 0) {
                    continue;
                }

                var result = new StringBuilder();
                var filled = false;
                var index = 0;

                while (index < text.Length) {
                    var character = text[index];

                    if (token.Literal && IsBrace(character) && index + 1 < text.Length
                        && text[index + 1] == character) {
                        result.Append(character);
                        index += 2;
                        continue;
                    }

                    var close = character == '{' ? text.IndexOf('}', index + 1) : -1;

                    if (close < 0) {
                        result.Append(character);
                        index++;
                        continue;
                    }

                    var name = text.Substring(index + 1, close - index - 1);

                    if (placeholders == null || !placeholders.TryGetValue(name, out var value)) {
                        var supplied = placeholders == null || placeholders.Count == 0
                            ? "none"
                            : string.Join(", ", placeholders.Keys);
                        error = "placeholder {" + name + "} has no value (supplied: " + supplied + ")";
                        return false;
                    }

                    result.Append(value);
                    filled = true;
                    index = close + 1;
                }

                if (filled || result.Length != text.Length) {
                    tokens[i] = new LineToken(result.ToString(), token.Literal || filled);
                    filledAny |= filled;
                }
            }

            return true;
        }

        public static string Join(IReadOnlyList<LineToken> tokens) {
            var line = new StringBuilder();

            for (var index = 0; index < tokens.Count; index++) {
                if (index > 0) {
                    line.Append(' ');
                }

                var token = tokens[index];

                if (!NeedsQuotes(token)) {
                    line.Append(token.Text);
                    continue;
                }

                line.Append('"')
                    .Append(token.Text.Replace("\\", "\\\\").Replace("\"", "\\\"")
                        .Replace("{", "{{").Replace("}", "}}"))
                    .Append('"');
            }

            return line.ToString();
        }

        private static bool NeedsQuotes(LineToken token) {
            if (token.Text.Length == 0 || (token.Literal && new LineToken(token.Text, false).IsOption)) {
                return true;
            }

            foreach (var character in token.Text) {
                if (character == '"' || IsBrace(character) || char.IsWhiteSpace(character)) {
                    return true;
                }
            }

            return false;
        }

        private static bool IsBrace(char character) {
            return character == '{' || character == '}';
        }
    }
}
