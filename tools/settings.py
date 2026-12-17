"""Paths for building and installing SailCLI."""

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROJECT_FILE = ROOT / "src/SailCLI.csproj"
RELEASE_DLL = ROOT / "src/bin/Release/netstandard2.0/SailCLI.dll"

DEFAULT_GAME = Path.home() / ".local/share/Steam/steamapps/common/Sailwind"
PLUGINS_DIRECTORY = Path("BepInEx/plugins")
PLUGIN_DIRECTORY = "SailCLI"
