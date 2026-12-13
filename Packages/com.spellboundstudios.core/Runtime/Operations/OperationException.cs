// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Operations {
    public sealed class OperationException : Exception {
        public string Hint { get; }
        internal bool IsInvalidArgument { get; }

        public OperationException(string message) : this(message, null) { }

        public OperationException(string message, string hint) : this(message, hint, false) { }

        internal OperationException(string message, string hint, bool isInvalidArgument) : base(message) {
            Hint = hint;
            IsInvalidArgument = isInvalidArgument;
        }
    }
}
