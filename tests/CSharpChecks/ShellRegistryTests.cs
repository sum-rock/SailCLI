// Exercises independent shells without Unity or a game installation.
using System;
using System.Linq;
using SailConsole;
using Xunit;

namespace SailCLI.Tests
{
    [Collection("Shell registry")]
    public class ShellRegistryTests
    {
        private sealed class Echo : IShell
        {
            public string Name => "Echo";

            public void Submit(string input, IConsole console)
            {
                if (input == "fail")
                    throw new InvalidOperationException("failure");
                console.WriteLine(input);
            }
        }

        [Fact]
        public void RegistrationAndDisposalSelectAnAvailableShell()
        {
            Assert.Null(ShellRegistry.Active);
            using var first = ShellRegistry.Register("first", new Echo());
            using var second = ShellRegistry.Register("second", new Echo());
            ShellRegistry.IsOpen = true;
            Assert.True(first.Console.IsOpen);
            Assert.False(second.Console.IsOpen);
            Assert.Throws<InvalidOperationException>(() =>
                ShellRegistry.Register("FIRST", new Echo())
            );
            first.Dispose();
            Assert.True(second.Console.IsOpen);
            using var replacement = ShellRegistry.Register("first", new Echo());
            first.Dispose();
            Assert.True(ShellRegistry.CanCycle);
            replacement.Dispose();
            second.Dispose();
            Assert.False(ShellRegistry.IsOpen);
            Assert.Null(ShellRegistry.Active);
        }

        [Fact]
        public void CyclingPreservesInputScrollAndRawText()
        {
            using var first = ShellRegistry.Register("first", new Echo());
            using var second = ShellRegistry.Register("second", new Echo());
            var session = ShellRegistry.Active;
            session.SetVisibleLines(2);
            session.Read("  a  B  \n2\n3\ndraft");
            session.Scroll(-1);
            ShellRegistry.Cycle();
            Assert.Empty(ShellRegistry.Active.Output);
            ShellRegistry.Active.Read("other");
            ShellRegistry.Cycle();
            Assert.Equal("draft", session.InputLine);
            Assert.Equal("  a  B  ", session.Output.First().Text);
            Assert.Equal("2", session.Output.Last().Text);
            second.Console.WriteError("delayed");
            Assert.Equal("2", session.Output.Last().Text);
            ShellRegistry.Cycle();
            Assert.Equal("other", ShellRegistry.Active.InputLine);
            Assert.True(Assert.Single(ShellRegistry.Active.Output).IsError);
        }

        [Fact]
        public void MovementResultsStayWithSailCliAfterSwitching()
        {
            var world = new FakeWorld();
            var shell = new SailCliShell(world, "SailCLI", error => throw error);
            using var cli = shell.Register("cli");
            using var other = ShellRegistry.Register("other", new Echo());
            ShellRegistry.Active.Read("player moveto port 8\n");
            Assert.StartsWith("Locating", ShellRegistry.Active.Output.Last().Text);
            ShellRegistry.Cycle();
            world.Now += 30;
            shell.UpdateMove(cli.Console);
            Assert.Empty(ShellRegistry.Active.Output);
            ShellRegistry.Cycle();
            Assert.True(ShellRegistry.Active.Output.Last().IsError);
        }

        [Fact]
        public void FailureIsLoggedAndNextCommandStillRuns()
        {
            using var registration = ShellRegistry.Register("test", new Echo());
            var original = ShellRegistry.LogError;
            Exception logged = null;
            try
            {
                ShellRegistry.LogError = error => logged = error;
                ShellRegistry.Active.Read("fail\nok\n");
                Assert.IsType<InvalidOperationException>(logged);
                Assert.True(ShellRegistry.Active.Output.First().IsError);
                Assert.Equal("ok", ShellRegistry.Active.Output.Last().Text);
            }
            finally
            {
                ShellRegistry.LogError = original;
            }
        }
    }
}
