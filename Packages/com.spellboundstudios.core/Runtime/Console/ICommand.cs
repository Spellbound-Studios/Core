// Copyright (c) Spellbound Studios. All rights reserved.

namespace Spellbound.Core.Console {
    public interface ICommand {
        string Name { get; }

        string Description { get; }

        string Usage { get; }

        CommandResult Execute(string[] args);
    }
}