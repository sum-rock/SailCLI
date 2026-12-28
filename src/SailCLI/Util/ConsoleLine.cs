// Represents plain console output or a table row with up to four columns.
namespace SailCLI.Util
{
    internal enum HelpRow
    {
        None,
        Top,
        Welcome,
        Columns,
        SectionStart,
        Command,
        Bottom,
    }

    internal readonly struct ConsoleLine
    {
        public readonly string Text;
        public readonly string Name;
        public readonly string ThirdColumn;
        public readonly string FourthColumn;
        public readonly bool IsHeader;
        public readonly bool IsError;
        public readonly HelpRow Help;

        public ConsoleLine(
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

        public static ConsoleLine Command(
            string syntax,
            string description,
            bool startsSection = false
        ) =>
            new ConsoleLine(
                text: syntax,
                name: description,
                help: startsSection ? HelpRow.SectionStart : HelpRow.Command
            );

        public static ConsoleLine Error(string text) => new ConsoleLine(text: text, isError: true);

        public static implicit operator ConsoleLine(string text) => new ConsoleLine(text: text);
    }
}
