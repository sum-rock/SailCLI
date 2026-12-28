// Gives a plugin its own output channel until it unregisters its shell.
using System;

namespace SailConsole
{
    public sealed class ShellRegistration : IDisposable
    {
        internal string Id { get; }
        internal ConsoleSession Session { get; }
        public IConsole Console => Session;

        internal ShellRegistration(string id, IShell shell)
        {
            Id = id;
            Session = new ConsoleSession(shell);
        }

        public void Dispose() => ShellRegistry.Remove(this);
    }
}
