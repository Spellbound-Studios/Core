// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Threading;

namespace Spellbound.Core.Logging {
    internal sealed class LogLineQueue {
        private readonly Cell[] _cells;
        private long _enqueuePosition;
        private long _dequeuePosition;

        public LogLineQueue(int limit) {
            _cells = new Cell[Math.Max(1, limit)];

            for (var i = 0; i < _cells.Length; i++) {
                _cells[i].Sequence = i;
            }
        }

        public int Limit => _cells.Length;

        public int Count {
            get {
                var count = Volatile.Read(ref _enqueuePosition) - Volatile.Read(ref _dequeuePosition);
                return (int)Math.Max(0, Math.Min(count, _cells.Length));
            }
        }

        public bool TryEnqueue(in LogLine line) {
            var position = Volatile.Read(ref _enqueuePosition);

            while (true) {
                var index = (int)(position % _cells.Length);
                var difference = Volatile.Read(ref _cells[index].Sequence) - position;

                if (difference == 0) {
                    if (Interlocked.CompareExchange(ref _enqueuePosition, position + 1, position) == position) {
                        _cells[index].Line = line;
                        Volatile.Write(ref _cells[index].Sequence, position + 1);
                        return true;
                    }
                }
                else if (difference < 0) {
                    return false;
                }

                position = Volatile.Read(ref _enqueuePosition);
            }
        }

        public bool TryDequeue(out LogLine line) {
            var position = Volatile.Read(ref _dequeuePosition);

            while (true) {
                var index = (int)(position % _cells.Length);
                var difference = Volatile.Read(ref _cells[index].Sequence) - (position + 1);

                if (difference == 0) {
                    if (Interlocked.CompareExchange(ref _dequeuePosition, position + 1, position) == position) {
                        line = _cells[index].Line;
                        _cells[index].Line = default;
                        Volatile.Write(ref _cells[index].Sequence, position + _cells.Length);
                        return true;
                    }
                }
                else if (difference < 0) {
                    line = default;
                    return false;
                }

                position = Volatile.Read(ref _dequeuePosition);
            }
        }

        private struct Cell {
            public long Sequence;
            public LogLine Line;
        }
    }
}
