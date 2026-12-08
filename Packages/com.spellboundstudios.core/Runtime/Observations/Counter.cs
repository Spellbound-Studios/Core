// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Observations {
    public sealed class Counter {
        public ObservationDeclaration Declaration { get; }

        public ObservationKey Key => Declaration.Key;

        internal Counter(ObservationDeclaration declaration) {
            Declaration = declaration ?? throw new ArgumentNullException(nameof(declaration));
        }

        public ObservationReport Add(ObservationContext context) {
            return Add(context, ObservationReason.None, 1);
        }

        public ObservationReport Add(ObservationContext context, ObservationReason reason) {
            return Add(context, reason, 1);
        }

        public ObservationReport Add(ObservationContext context, long amount) {
            return Add(context, ObservationReason.None, amount);
        }

        public ObservationReport Add(ObservationContext context, ObservationReason reason, long amount) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            return context.AddCount(Declaration, reason, amount);
        }

        public override string ToString() => Declaration.ToString();
    }
}
