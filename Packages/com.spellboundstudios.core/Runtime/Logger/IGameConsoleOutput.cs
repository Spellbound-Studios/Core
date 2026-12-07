// Copyright (c) Spellbound Studios. All rights reserved.

namespace Spellbound.Core.Logging {
    public interface IGameConsoleOutput {
        void PrintLine(string message);
        void PrintError(string message);
    }
}
