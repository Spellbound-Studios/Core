// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Settings;
using UnityEngine;

namespace Spellbound.Core.Operations {
    public sealed class OperationHost {
        private const string TraceSource = "OperationHost";
        private const string ApproveLine = "core approve";

        private readonly Func<OperationSettings> _settingsLoader;
        private readonly List<OperationHistoryEntry> _history = new List<OperationHistoryEntry>();
        private readonly Dictionary<string, OperationStatistic> _statistics =
            new Dictionary<string, OperationStatistic>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, OperationGroupObservations> _groupObservations =
            new Dictionary<string, OperationGroupObservations>(StringComparer.OrdinalIgnoreCase);
        private OperationSettings _settings;
        private bool _settingsChosen;

        public OperationCatalog Catalog { get; }
        public ArgumentParserRegistry Parsers { get; }
        public ResultRendererRegistry Renderers { get; }
        public IReadOnlyList<OperationHistoryEntry> History => _history;
        public IOperationRouter Router { get; set; }

        internal event Action HistoryChanged;

        public IReadOnlyList<OperationStatistic> Statistics {
            get {
                var snapshot = new List<OperationStatistic>(_statistics.Values);
                snapshot.Sort((left, right) => string.CompareOrdinal(left.Line, right.Line));
                return snapshot;
            }
        }

        public OperationSettings Settings {
            get {
                if (_settings == null) {
                    _settings = (_settingsLoader != null ? _settingsLoader() : null) ?? OperationSettings.Load();
                }

                return _settings;
            }
            set {
                _settings = value;
                _settingsChosen = value != null;
            }
        }

        public OperationHost() : this(null, null) { }

        public OperationHost(OperationCatalog catalog, Func<OperationSettings> settingsLoader) {
            Catalog = catalog ?? new OperationCatalog();
            Parsers = new ArgumentParserRegistry(Catalog.MarkedAssemblies);
            Renderers = new ResultRendererRegistry(Catalog.MarkedAssemblies);
            _settingsLoader = settingsLoader;

            foreach (var group in Catalog.Groups) {
                GroupObservations(group.Name, group);
            }

            if (settingsLoader == null) {
                SettingsFollower.Follow(this);
            }
        }

        private void ForgetProjectSettings() {
            if (!_settingsChosen) {
                _settings = null;
            }
        }

        public OperationRun Run(string line, OperationCaller caller, ObservationContext observations) {
            return Run(line, caller, null, observations);
        }

        public OperationRun Run(string line, OperationCaller caller, IReadOnlyDictionary<string, string> placeholders,
            ObservationContext observations) {
            return RunLine(line, caller, placeholders, observations, true);
        }

        public OperationRun RunHere(string line, OperationCaller caller, ObservationContext observations) {
            return RunLine(line, caller, null, observations, false);
        }

        public OperationRun Run(OperationInvocation invocation, OperationCaller caller,
            ObservationContext observations) {
            return RunInvocation(invocation, caller, observations, true);
        }

        public OperationRun RunHere(OperationInvocation invocation, OperationCaller caller,
            ObservationContext observations) {
            return RunInvocation(invocation, caller, observations, false);
        }

        private OperationRun RunLine(string line, OperationCaller caller,
            IReadOnlyDictionary<string, string> placeholders, ObservationContext observations, bool askRouter) {
            if (caller == null) {
                throw new ArgumentNullException(nameof(caller));
            }

            if (observations == null) {
                throw new ArgumentNullException(nameof(observations));
            }

            var run = new OperationRun();
            var text = line ?? string.Empty;

            if (!TryPrepare(text, placeholders, out var description, out var bound, out var ran, out var failure)) {
                Finish(run, ran, caller, observations, failure, null, null);
                return run;
            }

            var invocation = new OperationInvocation(description.Identifier, bound.Values, ran, bound.Confirmed,
                bound.DryRun, TargetOf(description, bound.Values));
            return Execute(run, description, invocation, bound.Values, ran, caller, observations, askRouter,
                CancellationToken.None);
        }

        private OperationRun RunInvocation(OperationInvocation invocation, OperationCaller caller,
            ObservationContext observations, bool askRouter) {
            if (invocation == null) {
                throw new ArgumentNullException(nameof(invocation));
            }

            if (caller == null) {
                throw new ArgumentNullException(nameof(caller));
            }

            if (observations == null) {
                throw new ArgumentNullException(nameof(observations));
            }

            var run = new OperationRun();
            var settings = Settings;
            var text = invocation.Line ?? ("#" + invocation.Identifier);
            var tooLong = invocation.Line != null ? LineTooLong(invocation.Line, settings) : null;

            if (tooLong != null) {
                Finish(run, text, caller, observations, tooLong, null, null);
                return run;
            }

            var description = Catalog.Describe(invocation.Identifier);

            if (description == null) {
                Finish(run, text, caller, observations,
                    OperationResult.Invalid("no operation has the identifier " + invocation.Identifier),
                    null, null);
                return run;
            }

            var disabled = GroupDisabled(description, settings);

            if (disabled != null) {
                Finish(run, text, caller, observations, disabled, null, null);
                return run;
            }

            if (!ArgumentBinder.TryBindValues(description, invocation.Values, out var values, out var error)) {
                Finish(run, text, caller, observations, OperationResult.Invalid(error), description, null);
                return run;
            }

            return Execute(run, description, CarryingTarget(invocation, description, values), values,
                invocation.Line ?? description.Line, caller, observations, askRouter, CancellationToken.None);
        }

        public OperationRun RunAll(IReadOnlyList<string> lines, OperationCaller caller,
            ObservationContext observations) {
            return RunAll(lines, caller, null, observations);
        }

        public OperationRun RunAll(IReadOnlyList<string> lines, OperationCaller caller,
            IReadOnlyDictionary<string, string> placeholders, ObservationContext observations) {
            if (lines == null) {
                throw new ArgumentNullException(nameof(lines));
            }

            if (observations == null) {
                throw new ArgumentNullException(nameof(observations));
            }

            var chain = new OperationRun();

            if (lines.Count == 0) {
                chain.Complete(OperationResult.Success("no lines to run"));
                return chain;
            }

            RunFrom(chain, lines, 0, caller, placeholders, observations);
            return chain;
        }

        public OperationRun Replay(IReadOnlyList<OperationHistoryEntry> entries, OperationCaller caller,
            ObservationContext observations) {
            if (entries == null) {
                throw new ArgumentNullException(nameof(entries));
            }

            if (caller == null) {
                throw new ArgumentNullException(nameof(caller));
            }

            if (observations == null) {
                throw new ArgumentNullException(nameof(observations));
            }

            var lines = new List<string>(entries.Count);

            for (var index = 0; index < entries.Count; index++) {
                if (entries[index].Status == OperationStatus.Succeeded) {
                    lines.Add(entries[index].Line);
                }
            }

            var replay = new OperationRun();
            replay.Report("replayed " + lines.Count + ", skipped " + (entries.Count - lines.Count));
            var chain = RunAll(lines, caller, observations);

            chain.WhenDone(result => {
                foreach (var line in chain.Lines) {
                    replay.Report(line);
                }

                for (var index = 0; index < chain.Results.Count - 1; index++) {
                    replay.Append(chain.Results[index]);
                }

                replay.Complete(result);
            });

            return replay;
        }

        public int WriteHistory(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                throw new ArgumentException("The history needs a file path to be written to.", nameof(path));
            }

            var folder = Path.GetDirectoryName(Path.GetFullPath(path));

            if (!string.IsNullOrEmpty(folder)) {
                Directory.CreateDirectory(folder);
            }

            var lines = new string[_history.Count];

            for (var index = 0; index < lines.Length; index++) {
                lines[index] = _history[index].Line;
            }

            File.WriteAllLines(path, lines);
            return lines.Length;
        }

        public OperationInvocation Parse(string line, IReadOnlyDictionary<string, string> placeholders,
            out OperationResult failure) {
            if (!TryPrepare(line ?? string.Empty, placeholders, out var description, out var bound, out _,
                    out failure)) {
                return null;
            }

            return new OperationInvocation(description.Identifier, bound.Values, line, bound.Confirmed, bound.DryRun,
                TargetOf(description, bound.Values));
        }

        internal static OperationInvocation CarryingTarget(OperationInvocation invocation,
            OperationDescription description, object[] values) {
            if (description.Target == null || invocation.Target != null) {
                return invocation;
            }

            return new OperationInvocation(invocation.Identifier, values, invocation.Line, invocation.Confirmed,
                invocation.DryRun, TargetOf(description, values));
        }

        private static object TargetOf(OperationDescription description, object[] values) {
            if (description.Target == null) {
                return null;
            }

            for (var index = 0; index < description.Arguments.Count; index++) {
                if (description.Arguments[index] == description.Target) {
                    return index < values.Length ? values[index] : null;
                }
            }

            return null;
        }

        private void RunFrom(OperationRun chain, IReadOnlyList<string> lines, int index, OperationCaller caller,
            IReadOnlyDictionary<string, string> placeholders, ObservationContext observations) {
            var run = Run(lines[index], caller, placeholders, observations);

            run.WhenDone(result => {
                foreach (var line in run.Lines) {
                    chain.Report(line);
                }

                if (result.Status != OperationStatus.Succeeded || index == lines.Count - 1) {
                    chain.Complete(result);
                    return;
                }

                chain.Append(result);
                RunFrom(chain, lines, index + 1, caller, placeholders, observations);
            });
        }

        private bool TryPrepare(string line, IReadOnlyDictionary<string, string> placeholders,
            out OperationDescription description, out ArgumentBinder.Bound bound, out string ran,
            out OperationResult failure) {
            description = null;
            bound = null;
            ran = line;
            failure = null;
            var settings = Settings;

            failure = LineTooLong(line, settings);

            if (failure != null) {
                return false;
            }

            if (!LineTokenizer.TryTokenize(line, out var tokens, out var error)) {
                failure = OperationResult.Invalid(error);
                return false;
            }

            if (tokens.Count == 0) {
                failure = OperationResult.Invalid("the line is empty\nRun: core help");
                return false;
            }

            if (!LineTokenizer.TryFillPlaceholders(tokens, placeholders, out var filled, out error)) {
                failure = OperationResult.Invalid(error);
                return false;
            }

            if (filled) {
                ran = LineTokenizer.Join(tokens);
            }

            if (!TryResolve(tokens, out description, out var consumed, out failure)) {
                return false;
            }

            failure = GroupDisabled(description, settings);

            if (failure != null) {
                return false;
            }

            tokens.RemoveRange(0, consumed);

            if (!ArgumentBinder.TryBind(description, tokens, Parsers, out bound, out error)) {
                failure = OperationResult.Invalid(error + "\nRun: core help --group " + description.Group);
                return false;
            }

            return true;
        }

        private static OperationResult LineTooLong(string line, OperationSettings settings) {
            if (line.Length <= settings.maximumLineLength) {
                return null;
            }

            return OperationResult.Invalid("the line is " + line.Length.ToString("N0")
                                           + " characters; the maximum is set in OperationSettings ("
                                           + settings.maximumLineLength.ToString("N0") + ")");
        }

        private static OperationResult GroupDisabled(OperationDescription description, OperationSettings settings) {
            return settings.IsGroupDisabled(description.Group)
                ? OperationResult.Refused(GroupDisabledText(description))
                : null;
        }

        internal string Refusal(OperationDescription description, OperationCaller caller, bool dryRun,
            bool confirmed) {
            if (description == null) {
                throw new ArgumentNullException(nameof(description));
            }

            if (caller == null) {
                throw new ArgumentNullException(nameof(caller));
            }

            if (Settings.IsGroupDisabled(description.Group)) {
                return GroupDisabledText(description);
            }

            return AvailabilityRefusal(description) ?? AudienceRefusal(description, caller)
                ?? (dryRun ? PreviewRefusal(description, confirmed) : null);
        }

        internal string MoreLine(int more, OperationDescription description, object value) {
            var maximum = Settings.maximumResultLines;
            var table = value as OperationTable;
            var countsLines = table != null || (value is IEnumerable && !(value is string));
            var hasPaging = countsLines && description != null && HasArgument(description, "offset")
                            && HasArgument(description, "limit");
            var hint = !hasPaging || (table != null && maximum < 2)
                ? "the maximum is set in OperationSettings"
                : table != null
                    ? "add --offset " + (table.FirstRow + maximum - 1) + " --limit " + (maximum - 1)
                    : "add --offset " + maximum + " --limit " + maximum;
            return "... " + more.ToString("N0") + " more; " + hint;
        }

        private static string GroupDisabledText(OperationDescription description) {
            return "the group '" + description.Group + "' is disabled in OperationSettings";
        }

        private static string AvailabilityRefusal(OperationDescription description) {
            if (description.Availability == OperationAvailability.WhilePlaying && !Application.isPlaying) {
                return description.Line + " is available only while playing\nRun editor_play first (Unity CLI)";
            }

            if (description.Availability == OperationAvailability.WhileEditing && Application.isPlaying) {
                return description.Line + " is available only while editing\nRun editor_stop first (Unity CLI)";
            }

            return null;
        }

        private static string AudienceRefusal(OperationDescription description, OperationCaller caller) {
            var audience = description.Audience;

            if (caller.Holds(audience)) {
                return null;
            }

            var held = caller.Audiences.Count == 0 ? "nothing" : "'" + string.Join("', '", caller.Audiences) + "'";
            var wayForward = string.Empty;

            if (string.Equals(audience, OperationAudiences.Approver, StringComparison.Ordinal)) {
                wayForward = "\nA person runs: " + description.Line;

                if (string.Equals(description.Line, ApproveLine, StringComparison.Ordinal)) {
                    wayForward += "\nA person approves drafts: report the validation and the preview, and ask a"
                                  + " person to approve it.";
                }
            }
            return description.Line + " needs audience '" + audience + "'; the caller '" + caller.Name + "' holds "
                   + held + wayForward;
        }

        private static string PreviewRefusal(OperationDescription description, bool confirmed) {
            if (description.Effect == OperationEffect.Reads || description.CanPreview) {
                return null;
            }

            var hint = description.Effect == OperationEffect.Destroys && !confirmed
                ? "Run it with --confirm and without --dry-run to apply it"
                : "Run it without --dry-run to apply it";
            return description.Line + " cannot preview; it takes no OperationContext, so --dry-run would run it\n"
                   + hint;
        }

        private bool TryResolve(List<LineToken> tokens, out OperationDescription description, out int consumed,
            out OperationResult failure) {
            description = null;
            consumed = 0;
            failure = null;
            var first = tokens[0].Text;
            var group = Catalog.Group(first);

            if (group != null) {
                if (tokens.Count < 2 || tokens[1].IsOption) {
                    failure = OperationResult.Invalid("'" + first + "' is a group; name an operation after it"
                                                      + "\nRun: core help --group " + group.Name);
                    return false;
                }

                description = group.Find(tokens[1].Text);
                consumed = 2;

                if (description != null) {
                    return true;
                }

                failure = OperationResult.Invalid(Unknown(first + " " + tokens[1].Text, group));
                return false;
            }

            var candidates = Catalog.FindByName(first);

            if (candidates.Count == 1) {
                description = candidates[0];
                consumed = 1;
                return true;
            }

            if (candidates.Count > 1) {
                var lines = new string[candidates.Count];

                for (var i = 0; i < lines.Length; i++) {
                    lines[i] = candidates[i].Line;
                }

                failure = OperationResult.Invalid("'" + first + "' matches " + string.Join(" and ", lines)
                                                  + "; write the group");
                return false;
            }

            var typed = tokens.Count >= 2 && !tokens[1].IsOption ? first + " " + tokens[1].Text : first;
            failure = OperationResult.Invalid(Unknown(typed, null));
            return false;
        }

        private string Unknown(string typed, OperationGroupDescription group) {
            var suggestion = Suggest(typed, group);
            var text = "no operation '" + typed + "'.";

            if (suggestion != null) {
                text += " Did you mean '" + suggestion + "'?";
            }

            return text + "\nRun: core help" + (group != null ? " --group " + group.Name : string.Empty);
        }

        private string Suggest(string typed, OperationGroupDescription group) {
            string best = null;
            var bestDistance = int.MaxValue;
            var groups = group != null ? new List<OperationGroupDescription> { group } : ListedGroups();

            foreach (var candidateGroup in groups) {
                foreach (var operation in candidateGroup.Operations) {
                    var distance = Math.Min(EditDistance(typed, operation.Line),
                        EditDistance(typed, operation.Name) + 1);

                    if (distance < bestDistance) {
                        bestDistance = distance;
                        best = operation.Line;
                    }
                }
            }

            return bestDistance <= Math.Max(2, typed.Length / 3) ? best : null;
        }

        private List<OperationGroupDescription> ListedGroups() {
            var listed = new List<OperationGroupDescription>();

            foreach (var candidate in Catalog.Groups) {
                if (candidate.Listed) {
                    listed.Add(candidate);
                }
            }

            return listed;
        }

        private static int EditDistance(string left, string right) {
            left = left.ToLowerInvariant();
            right = right.ToLowerInvariant();
            var previous = new int[right.Length + 1];
            var current = new int[right.Length + 1];

            for (var j = 0; j <= right.Length; j++) {
                previous[j] = j;
            }

            for (var i = 1; i <= left.Length; i++) {
                current[0] = i;

                for (var j = 1; j <= right.Length; j++) {
                    var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
                }

                var swap = previous;
                previous = current;
                current = swap;
            }

            return previous[right.Length];
        }

        private OperationRun Execute(OperationRun run, OperationDescription description,
            OperationInvocation invocation, object[] values, string line, OperationCaller caller,
            ObservationContext observations, bool askRouter, CancellationToken cancellationToken) {
            var confirmed = invocation.Confirmed;
            var dryRun = invocation.DryRun;
            var watch = Stopwatch.StartNew();
            var gate = Gate(description, caller, confirmed, dryRun);

            if (gate != null) {
                Finish(run, line, caller, observations, gate, description, watch);
                return run;
            }

            if (askRouter && Router != null && description.Effect != OperationEffect.Reads) {
                var routing = new OperationInvocation(invocation.Identifier, values, line, confirmed, dryRun,
                    invocation.Target);

                if (Router.TryRoute(routing, description, caller, out var routed)) {
                    return routed;
                }
            }

            var context = new OperationContext(this, run, caller, observations, dryRun, confirmed, cancellationToken);
            var arguments = new object[values.Length + (description.CanPreview ? 1 : 0)];
            var valueIndex = 0;

            for (var i = 0; i < arguments.Length; i++) {
                arguments[i] = i == description.ContextParameterIndex ? context : values[valueIndex++];
            }

            object returned;

            try {
                returned = description.Method.Invoke(description.Instance, arguments);
            }
            catch (TargetInvocationException exception) {
                var inner = exception.InnerException ?? exception;
                Finish(run, line, caller, observations, FromException(inner, description), description, watch);
                return run;
            }
            catch (Exception exception) {
                Finish(run, line, caller, observations, FromException(exception, description), description, watch);
                return run;
            }

            if (returned is Task task) {
                AwaitTask(run, task, description, line, caller, observations, dryRun, watch);
                return run;
            }

            Finish(run, line, caller, observations, Render(returned, description, dryRun), description, watch);
            return run;
        }

        private void AwaitTask(OperationRun run, Task task, OperationDescription description, string line,
            OperationCaller caller, ObservationContext observations, bool dryRun, Stopwatch watch) {
            var scheduler = SynchronizationContext.Current != null
                ? TaskScheduler.FromCurrentSynchronizationContext()
                : TaskScheduler.Default;

            task.ContinueWith(completed => {
                if (completed.IsFaulted) {
                    var inner = completed.Exception?.InnerException ?? completed.Exception;
                    Finish(run, line, caller, observations, FromException(inner, description), description, watch);
                    return;
                }

                if (completed.IsCanceled) {
                    Finish(run, line, caller, observations, OperationResult.Failed(description.Line + " was cancelled"),
                        description, watch);
                    return;
                }

                object value = null;
                var resultProperty = completed.GetType().GetProperty("Result");

                if (resultProperty != null && completed.GetType().IsGenericType) {
                    value = resultProperty.GetValue(completed);

                    if (value != null && value.GetType().Name == "VoidTaskResult") {
                        value = null;
                    }
                }

                Finish(run, line, caller, observations, Render(value, description, dryRun), description, watch);
            }, CancellationToken.None, TaskContinuationOptions.None, scheduler);
        }

        private OperationResult Gate(OperationDescription description, OperationCaller caller, bool confirmed,
            bool dryRun) {
            var refusal = AvailabilityRefusal(description) ?? AudienceRefusal(description, caller);

            if (refusal != null) {
                return OperationResult.Refused(refusal);
            }

            var previewRefusal = dryRun ? PreviewRefusal(description, confirmed) : null;

            if (previewRefusal != null) {
                return OperationResult.Invalid(previewRefusal);
            }

            if (description.Effect == OperationEffect.Destroys && !confirmed && !dryRun) {
                var wayForward = description.CanPreview
                    ? "Add --dry-run to preview or --confirm to apply"
                    : "Add --confirm to apply";
                return OperationResult.Refused("this operation deletes data\n" + wayForward);
            }

            return null;
        }

        private OperationResult Render(object returned, OperationDescription description, bool dryRun) {
            OperationResult result;

            if (returned is OperationResult ready) {
                result = ready;
            }
            else {
                var text = Renderers.Render(returned);
                result = OperationResult.Success(Cut(text, description, returned), returned);
            }

            return dryRun ? result.AsPreviewed() : result;
        }

        private string Cut(string text, OperationDescription description, object returned) {
            var maximum = Settings.maximumResultLines;

            if (maximum <= 0 || string.IsNullOrEmpty(text)) {
                return text;
            }

            var lines = text.Split('\n');
            var footer = (returned as OperationTable)?.Footer;
            var content = footer != null && lines[lines.Length - 1] == footer ? lines.Length - 1 : lines.Length;

            if (content <= maximum) {
                return text;
            }

            var kept = string.Join("\n", lines, 0, maximum) + "\n" + MoreLine(content - maximum, description, returned);
            return content < lines.Length ? kept + "\n" + footer : kept;
        }

        private static bool HasArgument(OperationDescription description, string name) {
            foreach (var argument in description.Arguments) {
                if (string.Equals(argument.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }

        private static OperationResult FromException(Exception exception, OperationDescription description) {
            if (exception is OperationException refusal) {
                var text = refusal.Message;

                if (!string.IsNullOrWhiteSpace(refusal.Hint)) {
                    text += "\n" + refusal.Hint;
                }

                return refusal.IsInvalidArgument ? OperationResult.Invalid(text) : OperationResult.Failed(text);
            }

            Log.Error(description.Line + " threw " + exception.GetType().Name + ": " + exception.Message + "\n"
                      + exception.StackTrace);
            return OperationResult.Failed(description.Line + " threw " + exception.GetType().Name + ": "
                                          + exception.Message);
        }

        private void Finish(OperationRun run, string line, OperationCaller caller, ObservationContext observations,
            OperationResult result,
            OperationDescription description, Stopwatch watch) {
            Record(line, caller, observations, result, description, watch);
            run.Complete(result);
        }

        private void Record(string line, OperationCaller caller, ObservationContext observations,
            OperationResult result,
            OperationDescription description, Stopwatch watch) {
            var settings = Settings;

            if (settings.maximumHistoryEntries > 0) {
                _history.Add(new OperationHistoryEntry(line, result.Status, caller.Name, FrameCount()));

                while (_history.Count > settings.maximumHistoryEntries) {
                    _history.RemoveAt(0);
                }

                HistoryChanged?.Invoke();
            }

            if (description != null && watch != null) {
                if (!_statistics.TryGetValue(description.Line, out var statistic)) {
                    statistic = new OperationStatistic(description.Line);
                    _statistics[description.Line] = statistic;
                }

                var elapsed = watch.Elapsed.TotalMilliseconds;
                statistic.Calls++;
                statistic.TotalMilliseconds += elapsed;
                statistic.MaximumMilliseconds = Math.Max(statistic.MaximumMilliseconds, elapsed);

                if (!result.Succeeded) {
                    statistic.Failures++;
                }

                GroupObservations(description.Group)?.Record(observations, description, elapsed, result.Succeeded);
            }

            if (settings.trace) {
                Log.Emit(LogLevel.Info, caller.Name + " ran '" + line + "': " + result.Text, TraceSource, nameof(Run),
                    0);
            }
        }

        private OperationGroupObservations GroupObservations(string group, OperationGroupDescription definition = null) {
            if (_groupObservations.TryGetValue(group, out var observations)) {
                return observations;
            }

            definition ??= Catalog.Group(group);
            observations = OperationGroupObservations.Declare(group, definition?.BudgetMilliseconds ?? double.NaN);
            _groupObservations[group] = observations;
            return observations;
        }

        private static int FrameCount() {
            try {
                return Time.frameCount;
            }
            catch (UnityException) {
                return -1;
            }
        }

        private sealed class SettingsFollower {
            private readonly WeakReference<OperationHost> _host;

            private SettingsFollower(OperationHost host) {
                _host = new WeakReference<OperationHost>(host);
            }

            public static void Follow(OperationHost host) {
                CoreKit.Settings.Changed += new SettingsFollower(host).OnSettingsChanged;
            }

            private void OnSettingsChanged(Type type, SettingsAsset settings) {
                if (!typeof(OperationSettings).IsAssignableFrom(type)) {
                    return;
                }

                if (_host.TryGetTarget(out var host)) {
                    host.ForgetProjectSettings();
                }
                else {
                    CoreKit.Settings.Changed -= OnSettingsChanged;
                }
            }
        }
    }
}
