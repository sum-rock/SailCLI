// Represents plain console output or a table row with up to four columns.
namespace SailCLI.Util
{
    internal readonly struct ConsoleLine
    {
        public readonly string Text;
        public readonly string Name;
        public readonly string ThirdColumn;
        public readonly string FourthColumn;
        public readonly bool IsHeader;
        public readonly bool IsError;

        public ConsoleLine(
            string text,
            string name = null,
            string thirdColumn = null,
            string fourthColumn = null,
            bool isHeader = false,
            bool isError = false
        )
        {
            Text = text;
            Name = name;
            ThirdColumn = thirdColumn;
            FourthColumn = fourthColumn;
            IsHeader = isHeader;
            IsError = isError;
        }

        public static ConsoleLine Error(string text) => new ConsoleLine(text: text, isError: true);

        public static implicit operator ConsoleLine(string text) => new ConsoleLine(text: text);
    }
}
