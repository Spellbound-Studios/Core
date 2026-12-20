// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Operations {
    [AttributeUsage(AttributeTargets.Assembly, Inherited = false, AllowMultiple = false)]
    public sealed class OperationGroupAttribute : Attribute {
        public string Name { get; }
        public string Job { get; }
        public bool Listed { get; set; } = true;
        private double? _budgetMilliseconds;

        public double BudgetMilliseconds {
            get => _budgetMilliseconds ?? double.NaN;
            set => _budgetMilliseconds = value;
        }

        internal bool HasInvalidBudget => _budgetMilliseconds.HasValue &&
            (!(BudgetMilliseconds > 0) || double.IsInfinity(BudgetMilliseconds));

        public OperationGroupAttribute(string name) : this(name, null) { }

        public OperationGroupAttribute(string name, string job) {
            Name = name;
            Job = job;
        }
    }
}
