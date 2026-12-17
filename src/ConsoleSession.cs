// Edits the current command and keeps the last few lines of terminal output.
using System;
using System.Collections.Generic;

namespace SailCLI
{
    internal sealed class ConsoleSession
    {
        public const int OutputLines = 18;

        private readonly Queue<string> lines = new Queue<string>();
        public string InputLine { get; private set; } = "";
        public string Output { get; private set; } = "Type help and press Enter to get started.";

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

        private void Submit()
        {
            string command = InputLine.Trim();
            InputLine = "";
            if (command.Length == 0)
                return;

            lines.Enqueue("> " + command);
            if (command.Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                lines.Enqueue(
                    "Welcome to " + PluginInfo.Name + ", the command console for Sailwind."
                );
                lines.Enqueue("help    Show this introduction and the available commands.");
                lines.Enqueue("Press ~ to close or reopen the console.");
            }
            else
            {
                lines.Enqueue("Unknown command. Type help to see available commands.");
            }

            while (lines.Count > OutputLines)
                lines.Dequeue();
            Output = string.Join("\n", lines);
        }
    }
}
