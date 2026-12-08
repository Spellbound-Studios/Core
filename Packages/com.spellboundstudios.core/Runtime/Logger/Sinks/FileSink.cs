// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Spellbound.Core.Logging {
    public class FileSink : ILogSink, IDisposable {
        private const string DisplayNameValue = "Write To File";
        private const string FileNamePrefix = "spellbound.";
        private const string FileNameExtension = ".log";
        private const string EditorProcessName = "editor";
        private const string ThreadName = "Spellbound.FileSink";
        private const string FieldSeparator = "] [";
        private const int FlushIntervalMilliseconds = 1000;
        private const int BufferSize = 8192;
        private const int ShutdownJoinTimeoutMilliseconds = 2000;
        private const int HoldTimeoutMilliseconds = 5000;
        private const int FixedLineLength = 64;
        private const int InitialLineCapacity = 256;
        private const int WriterRunning = 0;
        private const int WriterExited = 1;
        private const int WriterAbandoned = 2;
        private const int RotatedFileCount = 2;
        private const int ProcessFileLifetimeDays = 7;

        private static readonly List<FileSink> OpenSinks = new List<FileSink>();

        private readonly string _directory;
        private LogLineQueue _queue;
        private int _wakeLineCount;
        private int _maximumFileBytes;
        private long _fileBytes;
        private string[] _rotatedFilePaths;
        private Encoding _encoding;
        private ManualResetEventSlim _signal;
        private ManualResetEventSlim _parked;
        private Thread _writerThread;
        private StreamWriter _writer;
        private char[] _text = new char[InitialLineCapacity];
        private volatile bool _stopping;
        private volatile bool _held;
        private volatile bool _initialized;
        private int _writerState;
        private int _linesBeingQueued;

        public FileSink() { }

        internal FileSink(string directory) => _directory = directory;

        public string DisplayName => DisplayNameValue;

        internal string FilePath { get; private set; }

        internal int QueuedLineCount => _queue?.Count ?? 0;

        internal Action QueueingLine;

        internal static string NewestOpenFilePath {
            get {
                lock (OpenSinks) {
                    return OpenSinks.Count == 0 ? null : OpenSinks[OpenSinks.Count - 1].FilePath;
                }
            }
        }

        public void Initialize(LogConfig config) {
            if (_initialized)
                return;

            var processName = string.IsNullOrWhiteSpace(LogBootstrap.ProcessName)
                    ? config != null ? config.processName : null
                    : LogBootstrap.ProcessName;
            var limit = config != null ? config.fileQueueLimit : LogConfig.DefaultFileQueueLimit;
            var maximumFileBytes = config != null ? config.maximumFileBytes : LogConfig.DefaultMaximumFileBytes;

            try {
                var directory = _directory ?? Application.persistentDataPath;
                FilePath = Path.Combine(directory, FileNameFor(processName, Application.isEditor, CurrentProcessId()));
                _rotatedFilePaths = RotatedFilePathsFor(FilePath);
                _maximumFileBytes = Math.Max(LogConfig.SmallestMaximumFileBytes, maximumFileBytes);
                DeleteOldProcessFiles(directory);
                OpenFile();

                _queue = new LogLineQueue(limit);
                _wakeLineCount = _queue.Limit / 2;
                _signal = new ManualResetEventSlim(false);
                _parked = new ManualResetEventSlim(false);
                _stopping = false;
                _held = false;
                _writerState = WriterRunning;

                _writerThread = new Thread(WriterLoop) {
                    Name = ThreadName,
                    IsBackground = true,
                    Priority = System.Threading.ThreadPriority.BelowNormal
                };
                _writerThread.Start();

                Application.quitting += OnApplicationQuitting;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.quitting += OnApplicationQuitting;
#endif

                _initialized = true;

                lock (OpenSinks) {
                    OpenSinks.Add(this);
                }
            }
            catch (Exception exception) {
                Debug.LogError($"[FileSink] Failed to initialize: {exception.Message}");
            }
        }

        public void Emit(LogLevel level, string world, string source, string message, string member, int line,
            UnityEngine.Object context) {
            Interlocked.Increment(ref _linesBeingQueued);

            if (!_initialized) {
                Interlocked.Decrement(ref _linesBeingQueued);
                Log.CountDroppedLine();
                return;
            }

            var entry = new LogLine {
                Level = level,
                World = world,
                Source = source,
                Message = message,
                Member = member,
                Line = line,
                Timestamp = DateTime.UtcNow
            };

            QueueingLine?.Invoke();
            var queued = _queue.TryEnqueue(entry);
            var wakeWriter = queued && (level >= LogLevel.Warning || _queue.Count > _wakeLineCount);
            Interlocked.Decrement(ref _linesBeingQueued);

            if (!queued) {
                Log.CountDroppedLine();
                return;
            }

            if (wakeWriter)
                _signal.Set();
        }

        internal static string FileNameFor(string processName, bool inEditor, int processId) {
            var name = string.IsNullOrWhiteSpace(processName)
                    ? inEditor ? EditorProcessName : processId.ToString(CultureInfo.InvariantCulture)
                    : processName.Trim();

            return FileNamePrefix + name + FileNameExtension;
        }

        private static bool IsProcessFileName(string fileName) {
            if (fileName == null || fileName.Length <= FileNamePrefix.Length + FileNameExtension.Length
                || !fileName.StartsWith(FileNamePrefix, StringComparison.Ordinal)
                || !fileName.EndsWith(FileNameExtension, StringComparison.Ordinal))
                return false;

            var name = fileName.Substring(FileNamePrefix.Length,
                fileName.Length - FileNamePrefix.Length - FileNameExtension.Length);
            var separator = name.IndexOf('.');

            return separator < 0
                    ? IsDigits(name)
                    : IsDigits(name.Substring(0, separator)) && IsDigits(name.Substring(separator + 1));
        }

        private static bool IsDigits(string text) {
            if (text.Length == 0)
                return false;

            foreach (var character in text) {
                if (character < '0' || character > '9')
                    return false;
            }

            return true;
        }

        private static void DeleteOldProcessFiles(string directory) {
            if (!Directory.Exists(directory))
                return;

            var oldest = DateTime.UtcNow.AddDays(-ProcessFileLifetimeDays);

            foreach (var path in Directory.GetFiles(directory, FileNamePrefix + "*" + FileNameExtension)) {
                if (!IsProcessFileName(Path.GetFileName(path)) || File.GetLastWriteTimeUtc(path) >= oldest)
                    continue;

                try {
                    File.Delete(path);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static string[] RotatedFilePathsFor(string filePath) {
            var directory = Path.GetDirectoryName(filePath) ?? string.Empty;
            var name = Path.GetFileNameWithoutExtension(filePath);
            var extension = Path.GetExtension(filePath);
            var paths = new string[RotatedFileCount];

            for (var index = 0; index < RotatedFileCount; index++) {
                paths[index] = Path.Combine(directory,
                    name + "." + (index + 1).ToString(CultureInfo.InvariantCulture) + extension);
            }

            return paths;
        }

        private void OpenFile() {
            var stream = new FileStream(
                FilePath,
                FileMode.Append,
                FileAccess.Write,
                FileShare.Read,
                BufferSize,
                FileOptions.SequentialScan
            );

            _fileBytes = stream.Length;
            _writer = new StreamWriter(stream) { AutoFlush = false };
            _encoding = _writer.Encoding;
        }

        private void RotateFile() {
            _writer.Dispose();
            _writer = null;

            try {
                MoveFilesDown();
                OpenFile();
            }
            catch (IOException exception) {
                OpenFile();
                _fileBytes = 0;
                Debug.LogError($"[FileSink] Failed to rotate the log file: {exception.Message}");
            }
            catch (UnauthorizedAccessException exception) {
                OpenFile();
                _fileBytes = 0;
                Debug.LogError($"[FileSink] Failed to rotate the log file: {exception.Message}");
            }
        }

        private void MoveFilesDown() {
            var oldest = _rotatedFilePaths[RotatedFileCount - 1];

            if (File.Exists(oldest))
                File.Delete(oldest);

            for (var index = RotatedFileCount - 1; index >= 1; index--) {
                if (File.Exists(_rotatedFilePaths[index - 1]))
                    File.Move(_rotatedFilePaths[index - 1], _rotatedFilePaths[index]);
            }

            File.Move(FilePath, _rotatedFilePaths[0]);
        }

        internal void HoldWriter() {
            _parked.Reset();
            _held = true;
            _signal.Set();
            _parked.Wait(HoldTimeoutMilliseconds);
        }

        internal void ReleaseWriter() {
            _held = false;
            _signal.Set();
        }

        private void WriteQueuedLines() {
            var wroteAnything = false;

            while (_queue.TryDequeue(out var line)) {
                var length = Format(line);
                var bytes = _encoding.GetByteCount(_text, 0, length);

                if (_fileBytes > 0 && _fileBytes + bytes > _maximumFileBytes)
                    RotateFile();

                _writer.Write(_text, 0, length);
                _fileBytes += bytes;
                wroteAnything = true;
            }

            if (wroteAnything)
                _writer.Flush();
        }

        private void WriterLoop() {
            try {
                while (!_stopping) {
                    _signal.Wait(FlushIntervalMilliseconds);
                    _signal.Reset();

                    if (_held) {
                        _parked.Set();
                        continue;
                    }

                    WriteQueuedLines();
                }
            }
            catch (Exception exception) {
                Debug.LogError($"[FileSink] Writer thread crashed: {exception.Message}");
            }

            if (Interlocked.Exchange(ref _writerState, WriterExited) == WriterAbandoned)
                CloseFile();
        }

        private void CloseFile() {
            try {
                WriteQueuedLines();
            }
            catch (Exception exception) {
                Debug.LogError($"[FileSink] Failed to write the last lines: {exception.Message}");
            }
            finally {
                _writer?.Dispose();
                _writer = null;
            }
        }

        private int Format(in LogLine line) {
            var newLine = Environment.NewLine;
            EnsureCapacity(FixedLineLength + LengthOf(line.World) + LengthOf(line.Source) + LengthOf(line.Member)
                           + LengthOf(line.Message) + newLine.Length);

            var position = Append('[', 0);
            position = AppendTimestamp(line.Timestamp, position);
            position = Append(FieldSeparator, position);
            position = Append(line.World, position);
            position = Append(FieldSeparator, position);
            position = Append(LevelName(line.Level), position);
            position = Append(FieldSeparator, position);
            position = Append(line.Source, position);
            position = Append('.', position);
            position = Append(line.Member, position);
            position = Append(':', position);
            position = AppendNumber(line.Line, position);
            position = Append(']', position);
            position = Append(' ', position);
            position = Append(line.Message, position);
            return Append(newLine, position);
        }

        private void EnsureCapacity(int length) {
            if (_text.Length >= length)
                return;

            var capacity = _text.Length;

            while (capacity < length)
                capacity *= 2;

            _text = new char[capacity];
        }

        private int AppendTimestamp(DateTime timestamp, int position) {
            position = AppendDigits(timestamp.Year, 4, position);
            position = Append('-', position);
            position = AppendDigits(timestamp.Month, 2, position);
            position = Append('-', position);
            position = AppendDigits(timestamp.Day, 2, position);
            position = Append(' ', position);
            position = AppendDigits(timestamp.Hour, 2, position);
            position = Append(':', position);
            position = AppendDigits(timestamp.Minute, 2, position);
            position = Append(':', position);
            position = AppendDigits(timestamp.Second, 2, position);
            position = Append('.', position);
            return AppendDigits(timestamp.Millisecond, 3, position);
        }

        private int AppendNumber(int value, int position) {
            if (value < 0) {
                position = Append('-', position);
                value = -value;
            }

            var digits = 1;

            for (var remaining = value / 10; remaining > 0; remaining /= 10)
                digits++;

            return AppendDigits(value, digits, position);
        }

        private int AppendDigits(int value, int digits, int position) {
            for (var index = position + digits - 1; index >= position; index--) {
                _text[index] = (char)('0' + value % 10);
                value /= 10;
            }

            return position + digits;
        }

        private int Append(char character, int position) {
            _text[position] = character;
            return position + 1;
        }

        private int Append(string text, int position) {
            if (text == null)
                return position;

            text.CopyTo(0, _text, position, text.Length);
            return position + text.Length;
        }

        private static int LengthOf(string text) => text?.Length ?? 0;

        private static string LevelName(LogLevel level) =>
                level switch {
                    LogLevel.Verbose => nameof(LogLevel.Verbose),
                    LogLevel.Debug => nameof(LogLevel.Debug),
                    LogLevel.Info => nameof(LogLevel.Info),
                    LogLevel.Warning => nameof(LogLevel.Warning),
                    LogLevel.Error => nameof(LogLevel.Error),
                    _ => nameof(LogLevel.None)
                };

        private static int CurrentProcessId() {
            using (var process = Process.GetCurrentProcess())
                return process.Id;
        }

        private void WaitForLinesBeingQueued() {
            var started = Environment.TickCount;
            var spinner = new SpinWait();

            while (Volatile.Read(ref _linesBeingQueued) > 0
                   && unchecked(Environment.TickCount - started) < ShutdownJoinTimeoutMilliseconds)
                spinner.SpinOnce();
        }

        private void OnApplicationQuitting() => Dispose();

        public void Dispose() {
            if (!_initialized)
                return;

            _initialized = false;
            Thread.MemoryBarrier();

            lock (OpenSinks) {
                OpenSinks.Remove(this);
            }

            Application.quitting -= OnApplicationQuitting;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.quitting -= OnApplicationQuitting;
#endif

            WaitForLinesBeingQueued();
            _held = false;
            _stopping = true;
            _signal.Set();
            _writerThread.Join(ShutdownJoinTimeoutMilliseconds);

            if (Interlocked.Exchange(ref _writerState, WriterAbandoned) == WriterExited)
                CloseFile();
        }
    }
}
