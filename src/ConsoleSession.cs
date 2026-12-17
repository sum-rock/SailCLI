// Edits the current command and manages scrollable terminal output.
using System;
using System.Collections.Generic;

namespace SailCLI
{
    internal readonly struct ConsoleLine
    {
        public readonly string Text;
        public readonly string Name;
        public readonly string Scene;
        public readonly bool IsHeader;

        public ConsoleLine(
            string text,
            string name = null,
            string scene = null,
            bool isHeader = false
        )
        {
            Text = text;
            Name = name;
            Scene = scene;
            IsHeader = isHeader;
        }

        public static implicit operator ConsoleLine(string text) => new ConsoleLine(text: text);
    }

    internal sealed class ConsoleSession
    {
        public const int OutputLines = 18;

        private const int HistoryLimit = 512;
        private readonly List<ConsoleLine> lines = new List<ConsoleLine>();
        private readonly PlayerCommands player = new PlayerCommands(world: new SailwindWorld());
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

        public void CancelMove() => player.Cancel();

        public void UpdateMove()
        {
            string result;
            try
            {
                result = player.Update();
                if (result == null)
                    return;
            }
            catch (Exception error)
            {
                UnityEngine.Debug.LogException(error);
                result = "Could not move the player to the trade office.";
            }

            lines.Add(result);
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
                lines.Add("Welcome to " + PluginInfo.Name + ", the command console for Sailwind.");
                lines.Add("help    Show this introduction and the available commands.");
                lines.Add("player moveto island \"<name|id>\"    Move to the trade office.");
                lines.Add("world list boats    List boat scene indexes and names.");
                lines.Add("world list islands    List island indexes and names.");
                lines.Add("world list shipyards    List loaded shipyards and session IDs.");
                lines.Add("Press ~ to close or reopen the console.");
            }
            else if (args[0].Equals("player", StringComparison.OrdinalIgnoreCase))
            {
                lines.Add(player.Execute(command: command));
            }
            else if (args[0].Equals("world", StringComparison.OrdinalIgnoreCase))
            {
                WorldCommands.Execute(args: args, output: lines);
            }
            else
            {
                lines.Add("Unknown command. Type help to see available commands.");
            }

            // Keep the full latest result even if a single list exceeds the history limit.
            int discard = Math.Min(commandStart, Math.Max(0, lines.Count - HistoryLimit));
            lines.RemoveRange(0, discard);
            firstLine = commandStart - discard;
            RefreshOutput();
        }
    }
}
