// Tracks registered shells and the session currently displayed by the console.
using System;
using System.Collections.Generic;

namespace SailConsole
{
    public static class ShellRegistry
    {
        private static readonly List<ShellRegistration> registrations =
            new List<ShellRegistration>();
        internal static ConsoleSession Active { get; private set; }
        internal static bool CanCycle => registrations.Count > 1;
        internal static Action<Exception> LogError = error =>
            System.Diagnostics.Trace.TraceError(error.ToString());
        public static bool IsOpen { get; internal set; }

        public static ShellRegistration Register(string id, IShell shell)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Supply a shell ID.", nameof(id));
            if (shell == null)
                throw new ArgumentNullException(nameof(shell));
            if (
                registrations.Exists(item =>
                    string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase)
                )
            )
                throw new InvalidOperationException($"Shell '{id}' is already registered.");

            var registration = new ShellRegistration(id, shell);
            registrations.Add(registration);
            if (Active == null)
                Active = registration.Session;
            return registration;
        }

        internal static void Cycle()
        {
            if (!CanCycle)
                return;
            int index = registrations.FindIndex(item => item.Session == Active);
            Active = registrations[(index + 1) % registrations.Count].Session;
        }

        internal static void Remove(ShellRegistration registration)
        {
            if (!registrations.Remove(registration) || registration.Session != Active)
                return;
            Active = registrations.Count == 0 ? null : registrations[0].Session;
            if (Active == null)
                IsOpen = false;
        }
    }
}
