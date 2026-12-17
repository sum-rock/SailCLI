// Represents plain console output or a table row with up to three columns.
namespace SailCLI
{
    internal readonly struct ConsoleLine
    {
        public readonly string Text;
        public readonly string Name;
        public readonly string ThirdColumn;
        public readonly bool IsHeader;

        public ConsoleLine(
            string text,
            string name = null,
            string thirdColumn = null,
            bool isHeader = false
        )
        {
            Text = text;
            Name = name;
            ThirdColumn = thirdColumn;
            IsHeader = isHeader;
        }

        public static implicit operator ConsoleLine(string text) => new ConsoleLine(text: text);
    }
}
