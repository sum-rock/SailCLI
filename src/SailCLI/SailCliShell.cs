// Interprets SailCLI commands and reports movement results on subsequent frames.
using System;
using System.Collections.Generic;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.Util;
using SailCLI.World;
using SailConsole;

namespace SailCLI
{
    internal sealed class SailCliShell : IShell
    {
        private readonly Movement movement;
        private readonly Action<Exception> logError;
        public string Name { get; }

        public SailCliShell(IGameWorld world, string title, Action<Exception> logError)
        {
            movement = new Movement(world);
            Name = title;
            this.logError = logError;
        }

        private bool showingHint;

        public ShellRegistration Register(string id)
        {
            var registration = ShellRegistry.Register(id, this);
            registration.Console.WriteLine("Type help and press Enter to get started.");
            showingHint = true;
            return registration;
        }

        public void CancelMove() => movement.Cancel();

        public void UpdateMove(IConsole console)
        {
            ConsoleLine? result;
            try
            {
                result = movement.Update();
                if (result == null)
                    return;
            }
            catch (Exception error)
            {
                logError(error);
                result = ConsoleLine.Error("Could not complete the move.");
            }

            console.WriteRow(result.Value);
        }

        public void Submit(string input, IConsole console)
        {
            string command = input.Trim();
            if (command.Length == 0)
                return;

            if (showingHint)
            {
                console.Clear();
                showingHint = false;
            }

            string[] args = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (command.Equals("clear", StringComparison.OrdinalIgnoreCase))
            {
                console.Clear();
                return;
            }
            var lines = new List<ConsoleLine>();
            lines.Add("> " + command);
            if (command.Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                lines.Add(new ConsoleLine("", help: HelpRow.Top));
                lines.Add(
                    new ConsoleLine(
                        $"~ ~ ~    Welcome to {Name}    /    Sailwind command console    ~ ~ ~",
                        help: HelpRow.Welcome
                    )
                );
                lines.Add(new ConsoleLine("[ COMMAND ]", "[ DESCRIPTION ]", help: HelpRow.Columns));
                lines.Add(ConsoleLine.Command("help", "Show this command guide."));
                lines.Add(ConsoleLine.Command("clear", "Clear console history."));
                PlayerCommand.AddHelp(lines);
                BoatCommand.AddHelp(lines);
                WorldCommand.AddHelp(lines);
                lines.Add(
                    new ConsoleLine(
                        "<required>     [optional]     |     Up/Down  scroll     |     ~  toggle console",
                        help: HelpRow.Bottom
                    )
                );
            }
            else if (args[0].Equals("player", StringComparison.OrdinalIgnoreCase))
            {
                lines.Add(PlayerCommand.Execute(args: args, movement: movement));
            }
            else if (args[0].Equals("boat", StringComparison.OrdinalIgnoreCase))
            {
                lines.Add(BoatCommand.Execute(args: args, movement: movement));
            }
            else if (args[0].Equals("world", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    WorldCommand.Execute(args: args, output: lines, world: movement.World);
                }
                catch (Exception error)
                {
                    logError(error);
                    lines.Add(
                        ConsoleLine.Error(
                            "World command interrupted. See the plugin log for details."
                        )
                    );
                }
            }
            else
            {
                lines.Add(
                    ConsoleLine.Error("Unknown command. Type help to see available commands.")
                );
            }

            foreach (var line in lines)
                console.WriteRow(line);
        }
    }
}
