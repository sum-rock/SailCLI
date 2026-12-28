// A shell interprets submitted input and owns its command language.
namespace SailConsole
{
    public interface IShell
    {
        string Name { get; }
        void Submit(string input, IConsole console);
    }

    // Use on the Unity main thread, including for results delivered on later frames.
    public interface IConsole
    {
        bool IsOpen { get; }
        void WriteLine(string text);
        void WriteError(string text);
        void WriteRow(ConsoleRow row);
        void Clear();
    }
}
