// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Text;

namespace Spellbound.Core.Operations {
    internal readonly struct OperationPage {
        public const string OffsetDescription = "How many entries to skip from the start of the list.";
        public const string LimitDescription = "How many entries to list at most; zero lists every one.";

        public int Offset { get; }
        public int Limit { get; }
        public bool IsWhole => Offset == 0 && Limit == 0;

        private OperationPage(int offset, int limit) {
            Offset = offset;
            Limit = limit;
        }

        public static OperationPage Read(int offset, int limit) {
            RefuseBelowZero("offset", offset);
            RefuseBelowZero("limit", limit);
            return new OperationPage(offset, limit);
        }

        public bool Holds(int index) {
            return index >= Offset && (Limit == 0 || index - Offset < Limit);
        }

        public OperationTable Slice(OperationTable table) {
            if (IsWhole) {
                return table;
            }

            var columns = new string[table.Columns.Count];

            for (var column = 0; column < columns.Length; column++) {
                columns[column] = table.Columns[column];
            }

            var page = new OperationTable(columns);

            for (var index = 0; index < table.Rows.Count; index++) {
                if (!Holds(index)) {
                    continue;
                }

                var cells = new object[columns.Length];

                for (var column = 0; column < cells.Length; column++) {
                    cells[column] = table.Rows[index][column];
                }

                page.AddRow(cells);
            }

            page.FirstRow = Offset;
            page.Footer = TotalLine(table.Rows.Count);
            return page;
        }

        public void AppendTotal(StringBuilder builder, int total) {
            if (!IsWhole) {
                builder.Append('\n').Append(TotalLine(total));
            }
        }

        private string TotalLine(int total) {
            var first = Math.Min(Offset, total);
            var listed = Limit == 0 ? total - first : Math.Min(total - first, Limit);
            return "listed " + listed + " of " + total + " from offset " + Offset;
        }

        private static void RefuseBelowZero(string argument, int value) {
            if (value < 0) {
                throw new OperationException("--" + argument + " is " + value + "; the legal range is 0 to "
                                             + int.MaxValue, null, true);
            }
        }
    }
}
