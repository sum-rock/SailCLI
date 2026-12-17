"""Exercise the installer with temporary game directories and a fake build."""

from pathlib import Path
import subprocess
from unittest.mock import Mock

from click.testing import CliRunner
import pytest

from tools import settings
from tools.cli import main

PLUGIN = Path("BepInEx/plugins/SailCLI/SailCLI.dll")


@pytest.fixture
def game(tmp_path):
    game = tmp_path / "custom game"
    (game / "BepInEx/plugins").mkdir(parents=True)
    return game


@pytest.fixture
def profile(tmp_path, game):
    profile = tmp_path / "active profile"
    (profile / "BepInEx/plugins").mkdir(parents=True)
    preloader = profile / "BepInEx/core/BepInEx.Preloader.dll"
    (game / "doorstop_config.ini").write_text(
        f'[General]\nenabled = true\ntarget_assembly = "{preloader}"\n'
    )
    return profile


@pytest.fixture(autouse=True)
def build(tmp_path, monkeypatch):
    dll = tmp_path / "SailCLI.dll"
    monkeypatch.setattr(settings, "RELEASE_DLL", dll)
    run = Mock(side_effect=lambda **kwargs: dll.write_bytes(b"new"))
    monkeypatch.setattr(subprocess, "run", run)
    return run


def install(game):
    return CliRunner().invoke(main, ["install", "--game-dir", str(game)])


def test_install_rebuilds_once_for_game_and_profile(game, profile, build, tmp_path):
    library = tmp_path / "library.dll"
    library.write_bytes(b"old")
    (profile / PLUGIN).parent.mkdir()
    (profile / PLUGIN).hardlink_to(library)
    result = install(game)
    assert result.exit_code == 0, result.output
    build.assert_called_once_with(
        args=[
            "dotnet",
            "build",
            str(settings.PROJECT_FILE),
            "-c",
            "Release",
            "-t:Rebuild",
            f"-p:SailwindDir={game}",
        ],
        cwd=settings.ROOT,
        check=True,
    )
    for destination in (game / PLUGIN, profile / PLUGIN):
        assert destination.read_bytes() == b"new"
        assert destination.stat().st_mode & 0o777 == 0o644
        assert f"Installed {destination}" in result.output
    assert library.read_bytes() == b"old"


@pytest.mark.parametrize(
    "config",
    [
        "",
        "[General]\nenabled=false\ntarget_assembly=missing/core/BepInEx.Preloader.dll",
        r"[General]" + "\n" + r"target_assembly=BepInEx\core\BepInEx.Preloader.dll",
    ],
)
def test_local_install(game, config):
    if config:
        (game / "doorstop_config.ini").write_text(config)
    result = install(game)
    assert result.exit_code == 0, result.output
    assert result.output.strip() == f"Installed {game / PLUGIN}"
    assert (game / PLUGIN).read_bytes() == b"new"


@pytest.mark.parametrize("existing", [True, False])
def test_rollback_if_profile_locked(game, profile, monkeypatch, existing):
    local = game / PLUGIN
    if existing:
        local.parent.mkdir()
        local.write_bytes(b"old")
    replace = Path.replace

    def fail_profile(source, target):
        if target == profile / PLUGIN:
            raise PermissionError("profile locked")
        return replace(source, target)

    monkeypatch.setattr(Path, "replace", fail_profile)
    result = install(game)
    assert result.exit_code == 1 and "profile locked" in result.output
    assert local.read_bytes() == b"old" if existing else not local.exists()


@pytest.mark.parametrize(
    "failure, message",
    [
        (subprocess.CalledProcessError(1, "dotnet"), "Build failed"),
        (None, "did not produce"),
    ],
)
def test_build_failure_preserves_install(game, build, failure, message):
    build.side_effect = failure
    destination = game / PLUGIN
    destination.parent.mkdir()
    destination.write_bytes(b"installed")
    result = install(game)
    assert result.exit_code == 1 and message in result.output
    assert destination.read_bytes() == b"installed"


def test_validate_directories_before_build(game, profile, build):
    (profile / "BepInEx/plugins").rmdir()
    result = install(game)
    assert result.exit_code == 1 and "plugins directory not found" in result.output
    build.assert_not_called()
