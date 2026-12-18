// Edits the current command and manages scrollable terminal output.
using System;
using System.Collections.Generic;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.Util;
using SailCLI.World;

namespace SailCLI
{
    internal sealed class ConsoleSession
    {
        public const int OutputLines = 18;

        private const int HistoryLimit = 512;
        private readonly List<ConsoleLine> lines = new List<ConsoleLine>();
        private readonly Movement movement = new Movement(world: new SailwindWorld());
        private int firstLine;
        private int visibleLines = OutputLines;
        public string ScrollPosition { get; private set; } = "";
        public string InputLine { get; private set; } = "";
        public IReadOnlyList<ConsoleLine> Output { get; private set; } =
            new ConsoleLine[] { "Type help and press Enter to get started." };

        public void SetVisibleLines(int count)
        {
            if (count == visibleLines)
                return;

            visibleLines = count;
            RefreshOutput();
        }

        public void Scroll(int delta)
        {
            int target = Math.Max(0, Math.Min(firstLine + delta, lines.Count - visibleLines));
            if (target == firstLine)
                return;

            firstLine = target;
            RefreshOutput();
        }

        private void RefreshOutput()
        {
            if (lines.Count == 0)
                return;

            firstLine = Math.Min(firstLine, Math.Max(0, lines.Count - visibleLines));
            int count = Math.Min(visibleLines, lines.Count);
            Output = lines.GetRange(firstLine, count);
            ScrollPosition =
                lines.Count > visibleLines
                    ? $"    {firstLine + 1}-{firstLine + count} of {lines.Count}"
                    : "";
        }

        public void Read(string text)
        {
            foreach (char character in text)
            {
                switch (character)
                {
                    case '\r':
                    case '\n':
                        Submit();
                        break;
                    case '\b':
                        if (InputLine.Length > 0)
                            InputLine = InputLine.Substring(
                                startIndex: 0,
                                length: InputLine.Length - 1
                            );
                        break;
                    default:
                        if (!char.IsControl(character) && InputLine.Length < 64)
                            InputLine += character;
                        break;
                }
            }
        }

        public void CancelMove() => movement.Cancel();

        public void UpdateMove()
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
                UnityEngine.Debug.LogException(error);
                result = ConsoleLine.Error("Could not complete the move.");
            }

            lines.Add(result.Value);
            firstLine = Math.Max(0, lines.Count - visibleLines);
            RefreshOutput();
        }

        private void Submit()
        {
            string command = InputLine.Trim();
            InputLine = "";
            if (command.Length == 0)
                return;

            string[] args = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int commandStart = lines.Count;
            lines.Add("> " + command);
            if (command.Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                lines.Add(new ConsoleLine("", help: HelpRow.Top));
                lines.Add(
                    new ConsoleLine(
                        $"~ ~ ~    Welcome to {PluginInfo.Name}    /    Sailwind command console    ~ ~ ~",
                        help: HelpRow.Welcome
                    )
                );
                lines.Add(new ConsoleLine("[ COMMAND ]", "[ DESCRIPTION ]", help: HelpRow.Columns));
                lines.Add(ConsoleLine.Command(">", "help", "Show this command guide."));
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
                WorldCommand.Execute(args: args, output: lines);
            }
            else
            {
                lines.Add(
                    ConsoleLine.Error("Unknown command. Type help to see available commands.")
                );
            }

            // Keep the full latest result even if a single list exceeds the history limit.
            int discard = Math.Min(commandStart, Math.Max(0, lines.Count - HistoryLimit));
            lines.RemoveRange(0, discard);
            firstLine = commandStart - discard;
            RefreshOutput();
        }
    }
}
