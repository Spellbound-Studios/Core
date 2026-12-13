// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Controls.Editor;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Window.Editor {
    [WindowPage(PageTitle)]
    public sealed class OperationsPage : WindowPage {
        internal const string PageTitle = "Operations";
        internal const string CallerName = "window";
        internal const string SessionKeyPrefix = "Spellbound.Core.OperationsPage.";
        internal const string FilterName = "operations-filter";
        internal const string ListName = "operations-list";
        internal const string GroupNamePrefix = "group-";
        internal const string OperationNamePrefix = "operation-";
        internal const string PickName = "operation-pick";
        internal const string EffectMarkName = "operation-effect";
        internal const string AvailabilityMarkName = "operation-availability";
        internal const string SwitchedOffMarkName = "group-switched-off";
        internal const string OperationCardName = "operation-card";
        internal const string FormName = "operation-form";
        internal const string LineName = "operation-line";
        internal const string CopyName = "operation-copy";
        internal const string ConfirmName = "operation-confirm";
        internal const string RunName = "operation-run";
        internal const string PreviewName = "operation-preview";
        internal const string ResultCardName = "operation-result";
        internal const string StatusName = "result-status";
        internal const string ResultTextName = "result-text";
        internal const string TableName = "result-table";
        internal const string TableRowName = "result-table-row";
        internal const string MoreName = "result-more";
        internal const string TotalName = "result-total";
        internal const string ProgressName = "result-progress";
        internal const string HistoryCardName = "operation-history";
        internal const string HistoryListName = "history-list";
        internal const string HistoryEntryName = "history-entry";
        internal const string HistoryLineName = "history-line";
        internal const string HistoryStatusName = "history-status";
        internal const string HistoryCallerName = "history-caller";
        internal const string Sentence =
            "Every operation by group: pick one, fill in its form and run it as the console would.";
        internal const string HistorySentence = "Newest first. The history lasts one play or edit session.";
        internal const string NothingPickedText = "Pick an operation from the list.";
        internal const string NothingRunText = "Nothing has run from this page yet.";
        internal const string RunningText = "Running. A run cannot be cancelled; its lines appear as they arrive.";
        internal const string NoHostText = "No operation host is running in this editor.";

        private readonly Func<OperationHost> _hostSource;
        private readonly string _sessionPrefix;
        private readonly List<VisualElement> _groups = new List<VisualElement>();

        private VisualElement _root;
        private TextField _filter;
        private VisualElement _list;
        private SectionCard _operationCard;
        private VisualElement _marks;
        private VisualElement _formHolder;
        private Label _line;
        private Button _copy;
        private Toggle _confirm;
        private Button _run;
        private Button _preview;
        private Label _status;
        private Label _resultText;
        private VisualElement _table;
        private VisualElement _progress;
        private VisualElement _historyList;
        private OperationForm _form;
        private OperationHost _historyHost;
        private string _pickedLine;
        private bool _authorityWarned;

        public OperationsPage() : this(() => CoreKit.Operations, SessionKeyPrefix) { }

        internal OperationsPage(Func<OperationHost> hostSource, string sessionPrefix) {
            _hostSource = hostSource ?? throw new ArgumentNullException(nameof(hostSource));
            _sessionPrefix = string.IsNullOrEmpty(sessionPrefix) ? SessionKeyPrefix : sessionPrefix;
        }

        internal OperationForm Form => _form;
        internal string PickedLine => _pickedLine;
        internal string SessionPrefix => _sessionPrefix;

        public override VisualElement CreateContent() {
            HeaderSentence = Sentence;
            _root = new VisualElement();
            _root.Add(CreateListCard());
            _root.Add(CreateOperationCard());
            _root.Add(CreateResultCard());
            _root.Add(CreateHistoryCard());
            Rebuild();
            return _root;
        }

        public override void Shown() {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            FollowHistory(_hostSource());
            ShowHistory();
        }

        public override void Hidden() {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            FollowHistory(null);
            SaveSession();
        }

        internal void OnPlayModeStateChanged(PlayModeStateChange state) {
            SaveSession();

            if (_historyHost != null) {
                FollowHistory(_hostSource());
            }

            if (_root != null) {
                Rebuild();
            }
        }

        private static string MissingText(string line) {
            return "The picked operation '" + line + "' no longer exists; pick another from the list.";
        }

        internal void Filter(string text) {
            var wanted = (text ?? string.Empty).Trim();

            foreach (var group in _groups) {
                var shown = 0;

                foreach (var row in group.Query<VisualElement>(className: OperationNamePrefix).ToList()) {
                    var matches = wanted.Length == 0
                                  || ((string)row.userData).IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0;
                    row.style.display = matches ? DisplayStyle.Flex : DisplayStyle.None;
                    shown += matches ? 1 : 0;
                }

                group.style.display = shown > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        internal bool Pick(string line) {
            return Pick(line, false);
        }

        internal OperationRun Run() {
            return Start(false);
        }

        internal OperationRun Preview() {
            return Start(true);
        }

        internal void Copy() {
            if (!string.IsNullOrEmpty(_line?.text)) {
                EditorGUIUtility.systemCopyBuffer = _line.text;
            }
        }

        internal bool Refill(OperationHistoryEntry entry) {
            var host = _hostSource();

            if (host == null || entry == null) {
                FooterText = NoHostText;
                return false;
            }

            OperationInvocation invocation;
            OperationResult failure;

            try {
                invocation = host.Parse(entry.Line, null, out failure);
            }
            catch (OperationException exception) {
                FooterText = string.IsNullOrWhiteSpace(exception.Hint)
                    ? exception.Message
                    : exception.Message + "\n" + exception.Hint;
                return false;
            }

            if (invocation == null) {
                FooterText = failure.Text;
                return false;
            }

            var description = host.Catalog.Describe(invocation.Identifier);

            if (description == null || !Pick(description.Line, false)) {
                FooterText = "no operation has the identifier " + invocation.Identifier;
                return false;
            }

            for (var index = 0; index < description.Arguments.Count; index++) {
                var argument = description.Arguments[index];
                var value = index < invocation.Values.Count ? invocation.Values[index] : null;
                var text = argument.HasDefault && Equals(value, argument.Default)
                    ? OperationForm.DefaultText(argument, host.Parsers)
                    : OperationLineFormatter.FormatValue(value, argument.Type, host.Parsers);
                _form.SetText(argument.Name, text);
            }

            Update();
            return true;
        }

        private VisualElement CreateListCard() {
            var card = new SectionCard("Operations");
            _filter = new TextField("Filter") { name = FilterName };
            _filter.RegisterValueChangedCallback(change => Filter(change.newValue));
            card.Add(_filter);
            _list = new VisualElement { name = ListName };
            card.Add(_list);
            return card;
        }

        private VisualElement CreateOperationCard() {
            _operationCard = new SectionCard(NothingPickedText) { name = OperationCardName };
            _marks = new VisualElement();
            _marks.style.flexDirection = FlexDirection.Row;
            _operationCard.Add(_marks);
            _formHolder = new VisualElement { name = FormName };
            _operationCard.Add(_formHolder);
            var lineRow = new VisualElement();
            lineRow.style.flexDirection = FlexDirection.Row;
            _line = new Label { name = LineName };
            _line.selection.isSelectable = true;
            _line.style.flexGrow = 1;
            lineRow.Add(_line);
            _copy = new Button(Copy) { name = CopyName, text = "Copy" };
            _copy.AddToClassList(ButtonVariants.SecondaryClassName);
            lineRow.Add(_copy);
            _operationCard.Add(lineRow);
            _confirm = new Toggle("Confirm") { name = ConfirmName };
            _confirm.RegisterValueChangedCallback(_ => Update());
            _operationCard.Add(_confirm);
            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            _run = new Button(() => Run()) { name = RunName, text = "Run" };
            _run.AddToClassList(ButtonVariants.PrimaryClassName);
            buttons.Add(_run);
            _preview = new Button(() => Preview()) { name = PreviewName, text = "Preview" };
            _preview.AddToClassList(ButtonVariants.SecondaryClassName);
            buttons.Add(_preview);
            _operationCard.Add(buttons);
            return _operationCard;
        }

        private VisualElement CreateResultCard() {
            var card = new SectionCard("Result") { name = ResultCardName };
            _status = new Label { name = StatusName };
            _status.AddToClassList(ChipTones.ClassName);
            card.Header.Add(_status);
            _progress = new VisualElement { name = ProgressName };
            card.Add(_progress);
            _resultText = new Label(NothingRunText) { name = ResultTextName };
            _resultText.selection.isSelectable = true;
            card.Add(_resultText);
            _table = new VisualElement { name = TableName };
            card.Add(_table);
            ShowStatus(null);
            _table.style.display = DisplayStyle.None;
            return card;
        }

        private VisualElement CreateHistoryCard() {
            var card = new SectionCard("History") { name = HistoryCardName };
            card.Header.Sentence = HistorySentence;
            _historyList = new VisualElement { name = HistoryListName };
            card.Add(_historyList);
            return card;
        }

        private void Rebuild() {
            BuildList();
            var line = _pickedLine ?? SessionState.GetString(_sessionPrefix + "Operation", string.Empty);

            if (!Pick(line, true)) {
                ShowNothingPicked(line);
            }

            ShowHistory();
        }

        private void BuildList() {
            _list.Clear();
            _groups.Clear();
            var host = _hostSource();

            if (host == null) {
                _list.Add(new Label(NoHostText));
                return;
            }

            var settings = host.Settings;

            foreach (var group in host.Catalog.Groups) {
                if (!group.Listed) {
                    continue;
                }

                var element = new VisualElement { name = GroupNamePrefix + group.Name, tooltip = group.Job };
                var heading = new VisualElement();
                heading.style.flexDirection = FlexDirection.Row;
                heading.Add(new Label(group.Name));

                if (settings.IsGroupDisabled(group.Name)) {
                    heading.Add(Mark(SwitchedOffMarkName, "switched off", HeaderStates.Stale));
                    element.SetEnabled(false);
                }

                element.Add(heading);

                foreach (var operation in group.Operations) {
                    element.Add(OperationRow(operation));
                }

                _groups.Add(element);
                _list.Add(element);
            }

            Filter(_filter.value);
        }

        private VisualElement OperationRow(OperationDescription operation) {
            var line = operation.Line;
            var row = new VisualElement { name = OperationNamePrefix + line, userData = operation.Name };
            row.AddToClassList(OperationNamePrefix);
            row.style.flexDirection = FlexDirection.Row;
            var pick = new Button(() => Pick(line)) {
                name = PickName, text = operation.Name, tooltip = operation.Summary
            };
            row.Add(pick);
            row.Add(Mark(EffectMarkName, EffectWord(operation.Effect), EffectTone(operation.Effect)));

            if (operation.Availability != OperationAvailability.Anytime) {
                row.Add(Mark(AvailabilityMarkName, AvailabilityWords(operation.Availability),
                    AvailableNow(operation) ? HeaderStates.Neutral : HeaderStates.Warning));
            }

            return row;
        }

        private bool Pick(string line, bool restoreTexts) {
            var host = _hostSource();
            var description = Resolve(host, line);

            if (description == null || _root == null) {
                return false;
            }

            _pickedLine = description.Line;
            SessionState.SetString(_sessionPrefix + "Operation", _pickedLine);
            _operationCard.Title = description.Line;
            _operationCard.Header.Sentence = description.Summary;
            _marks.Clear();
            _marks.Add(Mark(EffectMarkName, EffectWord(description.Effect), EffectTone(description.Effect)));

            if (description.Availability != OperationAvailability.Anytime) {
                _marks.Add(Mark(AvailabilityMarkName, AvailabilityWords(description.Availability),
                    HeaderStates.Information));
            }

            _marks.Add(Mark(null, "needs " + description.Audience, HeaderStates.Neutral));
            _form = new OperationForm(description, host.Parsers);

            if (restoreTexts) {
                foreach (var argument in _form.Arguments) {
                    var key = FieldKey(description.Line, argument.Name);

                    if (SessionState.GetString(key, null) is string saved) {
                        _form.SetText(argument.Name, saved);
                    }
                }
            }

            _form.Changed += FieldChanged;
            _formHolder.Clear();
            _formHolder.Add(_form.Root);
            _confirm.SetValueWithoutNotify(false);
            _confirm.style.display =
                description.Effect == OperationEffect.Destroys ? DisplayStyle.Flex : DisplayStyle.None;
            Update();
            return true;
        }

        private void FieldChanged() {
            _confirm.SetValueWithoutNotify(false);
            Update();
        }

        private void ShowNothingPicked(string missingLine) {
            _pickedLine = null;
            _form = null;
            _operationCard.Title = NothingPickedText;
            _operationCard.Header.Sentence = string.Empty;
            _marks.Clear();
            _formHolder.Clear();
            _line.text = string.Empty;
            _confirm.style.display = DisplayStyle.None;
            _copy.SetEnabled(false);
            _run.SetEnabled(false);
            _preview.SetEnabled(false);
            if (_hostSource() == null) {
                FooterText = NoHostText;
                return;
            }

            FooterText = string.IsNullOrEmpty(missingLine) ? string.Empty : MissingText(missingLine);
        }

        private void Update() {
            var host = _hostSource();
            var description = Resolve(host, _pickedLine);

            if (description == null || _form == null) {
                ShowNothingPicked(_pickedLine);
                return;
            }

            SaveSession();
            var bound = _form.TryBind(host.Parsers, out var values, out var failure);
            var confirmed = Confirmed(description);
            _line.text = bound
                ? OperationLineFormatter.Format(description, values, host.Parsers, confirmed)
                : string.Empty;
            _copy.SetEnabled(bound);
            var caller = WindowCaller(host);
            var refusal = host.Refusal(description, caller, false, confirmed) ?? (bound ? null : failure);
            var previewRefusal = refusal ?? host.Refusal(description, caller, true, confirmed);
            _run.SetEnabled(refusal == null);
            _preview.SetEnabled(previewRefusal == null);
            FooterText = previewRefusal ?? string.Empty;
        }

        private OperationRun Start(bool dryRun) {
            var host = _hostSource();
            var description = Resolve(host, _pickedLine);

            if (description == null || _form == null) {
                FooterText = host == null ? NoHostText : NothingPickedText;
                return null;
            }

            if (!_form.TryBind(host.Parsers, out var values, out var failure)) {
                FooterText = failure;
                return null;
            }

            var confirmed = Confirmed(description);
            var line = OperationLineFormatter.Format(description, values, host.Parsers, confirmed, dryRun);
            var invocation = new OperationInvocation(description.Identifier, values, line, confirmed, dryRun);
            ObservationContexts.TryResolve(null, out var observations, out _);
            var run = host.Run(invocation, WindowCaller(host), observations);
            _confirm.SetValueWithoutNotify(false);
            Update();
            ShowRun(run, host, description);
            return run;
        }

        private OperationCaller WindowCaller(OperationHost host) {
            var listed = host.Settings.windowAudiences ?? Array.Empty<string>();

            if (!OperationSettings.GrantsAuthority(listed)) {
                return new OperationCaller(CallerName, listed);
            }

            if (!_authorityWarned) {
                _authorityWarned = true;
                Log.Emit(LogLevel.Warning, "OperationSettings.windowAudiences lists 'authority'; the Spellbound window"
                                           + " never runs with authority, so it runs without it.");
            }

            var kept = new List<string>();

            foreach (var audience in listed) {
                if (!OperationSettings.GrantsAuthority(new[] { audience })) {
                    kept.Add(audience);
                }
            }

            return new OperationCaller(CallerName, kept.ToArray());
        }

        private void ShowRun(OperationRun run, OperationHost host, OperationDescription description) {
            _progress.Clear();

            foreach (var line in run.Lines) {
                _progress.Add(new Label(line));
            }

            if (run.IsDone) {
                ShowResult(run.Result, host, description);
                return;
            }

            Action<string> reported = line => _progress.Add(new Label(line));
            run.Reported += reported;
            ShowStatus(null);
            _table.style.display = DisplayStyle.None;
            _resultText.style.display = DisplayStyle.Flex;
            _resultText.text = RunningText;
            run.WhenDone(result => {
                run.Reported -= reported;
                ShowResult(result, host, description);
            });
        }

        private void ShowResult(OperationResult result, OperationHost host, OperationDescription description) {
            ShowStatus(result);
            HeaderState = ResultTone(result);
            _table.Clear();
            _resultText.text = result.Text;

            if (result.Value is OperationTable table) {
                ShowTable(table, host, description);
                _resultText.style.display = IsRendering(result, table) ? DisplayStyle.None : DisplayStyle.Flex;
                _table.style.display = DisplayStyle.Flex;
            }
            else {
                _resultText.style.display = DisplayStyle.Flex;
                _table.style.display = DisplayStyle.None;
            }

            ShowHistory();
        }

        private static bool IsRendering(OperationResult result, OperationTable table) {
            var header = table.ToText().Split('\n')[0];
            return result.Prose.StartsWith(header, StringComparison.Ordinal);
        }

        private void ShowTable(OperationTable table, OperationHost host, OperationDescription description) {
            var maximum = host.Settings.maximumResultLines;
            var kept = maximum > 0 ? Math.Min(table.Rows.Count, Math.Max(0, maximum - 1)) : table.Rows.Count;
            _table.Add(TableRow(table.Columns, null));

            for (var index = 0; index < kept; index++) {
                _table.Add(TableRow(table.Rows[index], TableRowName));
            }

            if (kept < table.Rows.Count) {
                _table.Add(new Label(host.MoreLine(table.Rows.Count - kept, description, table)) { name = MoreName });
            }

            if (table.Footer != null) {
                _table.Add(new Label(table.Footer) { name = TotalName });
            }
        }

        private static VisualElement TableRow(IReadOnlyList<string> cells, string name) {
            var row = new VisualElement { name = name };
            row.style.flexDirection = FlexDirection.Row;

            foreach (var cell in cells) {
                var label = new Label(cell);
                label.style.flexGrow = 1;
                label.style.flexBasis = 0;
                row.Add(label);
            }

            return row;
        }

        private void ShowStatus(OperationResult result) {
            foreach (var state in HeaderStates.Shipped) {
                _status.RemoveFromClassList(ChipTones.ClassNameFor(state));
            }

            if (result == null) {
                _status.text = string.Empty;
                _status.style.display = DisplayStyle.None;
                return;
            }

            _status.text = OperationResult.StatusWord(result.Status);
            _status.AddToClassList(ChipTones.ClassNameFor(ResultTone(result)));
            _status.style.display = DisplayStyle.Flex;
        }

        private void FollowHistory(OperationHost host) {
            if (_historyHost == host) {
                return;
            }

            if (_historyHost != null) {
                _historyHost.HistoryChanged -= ShowHistory;
            }

            _historyHost = host;

            if (_historyHost != null) {
                _historyHost.HistoryChanged += ShowHistory;
            }
        }

        private void ShowHistory() {
            if (_historyList == null) {
                return;
            }

            _historyList.Clear();
            var host = _hostSource();

            if (host == null) {
                return;
            }

            var history = host.History;

            for (var index = history.Count - 1; index >= 0; index--) {
                var entry = history[index];
                var row = new VisualElement { name = HistoryEntryName, userData = entry };
                row.style.flexDirection = FlexDirection.Row;
                var line = new Button(() => Refill(entry)) { name = HistoryLineName, text = entry.Line };
                line.style.flexGrow = 1;
                row.Add(line);
                row.Add(new Label(OperationResult.StatusWord(entry.Status)) { name = HistoryStatusName });
                row.Add(new Label(entry.Caller) { name = HistoryCallerName });
                _historyList.Add(row);
            }
        }

        private void SaveSession() {
            if (_form == null || _pickedLine == null) {
                return;
            }

            SessionState.SetString(_sessionPrefix + "Operation", _pickedLine);

            foreach (var argument in _form.Arguments) {
                SessionState.SetString(FieldKey(_pickedLine, argument.Name), _form.TextOf(argument.Name));
            }
        }

        private string FieldKey(string line, string argument) {
            return _sessionPrefix + "Field." + line + "." + argument;
        }

        private bool Confirmed(OperationDescription description) {
            return description.Effect == OperationEffect.Destroys && _confirm.value;
        }

        private static OperationDescription Resolve(OperationHost host, string line) {
            if (host == null || string.IsNullOrWhiteSpace(line)) {
                return null;
            }

            var space = line.IndexOf(' ');
            return space <= 0 ? null : host.Catalog.Describe(line.Substring(0, space), line.Substring(space + 1));
        }

        private static bool AvailableNow(OperationDescription description) {
            switch (description.Availability) {
                case OperationAvailability.WhilePlaying:
                    return Application.isPlaying;
                case OperationAvailability.WhileEditing:
                    return !Application.isPlaying;
                default:
                    return true;
            }
        }

        private static Label Mark(string name, string text, string tone) {
            var mark = new Label(text) { name = name };
            mark.AddToClassList(ChipTones.ClassName);
            mark.AddToClassList(ChipTones.ClassNameFor(tone));
            return mark;
        }

        private static string EffectWord(OperationEffect effect) {
            return effect.ToString().ToLowerInvariant();
        }

        private static string EffectTone(OperationEffect effect) {
            switch (effect) {
                case OperationEffect.Destroys:
                    return HeaderStates.Error;
                case OperationEffect.Writes:
                    return HeaderStates.Warning;
                default:
                    return HeaderStates.Information;
            }
        }

        private static string AvailabilityWords(OperationAvailability availability) {
            return availability == OperationAvailability.WhilePlaying
                ? "runs only while playing"
                : "runs only while editing";
        }

        private static string ResultTone(OperationResult result) {
            switch (result.Severity) {
                case OperationSeverity.Information:
                    return HeaderStates.Passed;
                case OperationSeverity.Warning:
                    return HeaderStates.Warning;
                default:
                    return HeaderStates.Error;
            }
        }
    }
}
