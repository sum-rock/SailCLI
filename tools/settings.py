"""Paths for building, installing and releasing SailCLI."""

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROJECT_FILE = ROOT / "src/SailCLI/SailCLI.csproj"
RELEASE_DLL = ROOT / "src/SailCLI/bin/Release/netstandard2.0/SailCLI.dll"
RELEASE_NOTES = ROOT / "RELEASE_NOTES.md"
RELEASE_BRANCH = "main"
RELEASE_REMOTE = "origin"

DEFAULT_GAME = Path.home() / ".local/share/Steam/steamapps/common/Sailwind"
PLUGINS_DIRECTORY = Path("BepInEx/plugins")
PLUGIN_DIRECTORY = "SailCLI"
