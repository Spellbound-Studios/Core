// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Reflection;

namespace Spellbound.Core.Console {
    public class MethodCommandInfo {
        public MethodInfo Method { get; set; }
        public Type DeclaringClass { get; set; }
        public string Description { get; set; }
    }
}