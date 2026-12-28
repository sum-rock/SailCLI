// Represents plain console output or a table row with up to four columns.
namespace SailConsole
{
    public enum HelpRow
    {
        None,
        Top,
        Welcome,
        Columns,
        SectionStart,
        Command,
        Bottom,
    }

    public readonly struct ConsoleRow
    {
        public readonly string Text;
        public readonly string Name;
        public readonly string ThirdColumn;
        public readonly string FourthColumn;
        public readonly bool IsHeader;
        public readonly bool IsError;
        public readonly HelpRow Help;

        public ConsoleRow(
            string text,
            string name = null,
            string thirdColumn = null,
            string fourthColumn = null,
            bool isHeader = false,
            bool isError = false,
            HelpRow help = HelpRow.None
        )
        {
            Text = text;
            Name = name;
            ThirdColumn = thirdColumn;
            FourthColumn = fourthColumn;
            IsHeader = isHeader;
            IsError = isError;
            Help = help;
        }

        public static ConsoleRow Command(
            string syntax,
            string description,
            bool startsSection = false
        ) =>
            new ConsoleRow(
                text: syntax,
                name: description,
                help: startsSection ? HelpRow.SectionStart : HelpRow.Command
            );

        public static ConsoleRow Error(string text) => new ConsoleRow(text: text, isError: true);

        public static implicit operator ConsoleRow(string text) => new ConsoleRow(text: text);
    }
}
