// Edits the current command and manages scrollable terminal output.
using System;
using System.Collections.Generic;

namespace SailConsole
{
    internal sealed class ConsoleSession : IConsole
    {
        public const int OutputLines = 18;
        private const int HistoryLimit = 512;
        private readonly List<ConsoleRow> lines = new List<ConsoleRow>();
        private readonly IShell shell;
        private bool submitting;
        private int commandStart;

        public string Name { get; }
        public bool IsOpen => ShellRegistry.IsOpen && ShellRegistry.Active == this;

        public ConsoleSession(IShell shell)
        {
            this.shell = shell;
            Name = shell.Name;
        }

        private int firstLine;
        private int visibleLines = OutputLines;
        public string ScrollPosition { get; private set; } = "";
        public string InputLine { get; private set; } = "";
        public IReadOnlyList<ConsoleRow> Output { get; private set; } = Array.Empty<ConsoleRow>();

        public void SetVisibleLines(int count)
        {
            if (count == visibleLines)
                return;

            visibleLines = count;
            if (lines.Count > 0)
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

        public void Clear()
        {
            lines.Clear();
            commandStart = firstLine = 0;
            RefreshOutput();
        }

        public void WriteLine(string text) => WriteRow(text);

        public void WriteError(string text) => WriteRow(ConsoleRow.Error(text));

        public void WriteRow(ConsoleRow row)
        {
            lines.Add(row);
            if (submitting)
                return;
            if (lines.Count > HistoryLimit)
                lines.RemoveRange(0, lines.Count - HistoryLimit);
            firstLine = Math.Max(0, lines.Count - visibleLines);
            RefreshOutput();
        }

        private void Submit()
        {
            string input = InputLine;
            InputLine = "";
            commandStart = lines.Count;
            submitting = true;
            try
            {
                shell.Submit(input, this);
            }
            catch (Exception error)
            {
                ShellRegistry.LogError(error);
                WriteError($"{Name} interrupted. See the plugin log for details.");
            }
            finally
            {
                submitting = false;
            }
            if (lines.Count == commandStart)
                return;
            // Keep the full latest result even if a single list exceeds the history limit.
            int discard = Math.Min(commandStart, Math.Max(0, lines.Count - HistoryLimit));
            lines.RemoveRange(0, discard);
            firstLine = commandStart - discard;
            RefreshOutput();
        }
    }
}
