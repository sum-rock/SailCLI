"""Exercise release preparation and publication without using live services."""

import subprocess
from zipfile import ZipFile

from click.testing import CliRunner
import pytest

from tools import settings
from tools.cli import main


@pytest.fixture
def checkout(tmp_path, monkeypatch):
    project = tmp_path / "Directory.Build.props"
    project.write_text(
        "<Project><PropertyGroup><Version>1.2.3</Version></PropertyGroup></Project>"
    )
    notes = tmp_path / "RELEASE_NOTES.md"
    notes.write_text("SailCLI release")
    dll = tmp_path / "SailCLI.dll"
    monkeypatch.setattr(settings, "ROOT", tmp_path)
    monkeypatch.setattr(settings, "VERSION_FILE", project)
    monkeypatch.setattr(settings, "RELEASE_NOTES", notes)
    monkeypatch.setattr(settings, "RELEASE_DLL", dll)
    monkeypatch.setattr(settings, "CONSOLE_DLL", tmp_path / "SailConsole.dll")
    calls = []
    responses = {
        ("git", "rev-parse", "FETCH_HEAD"): "abc",
        ("git", "rev-parse", "HEAD"): "abc",
        ("gh", "release"): "https://example.com/release",
    }

    def fake_run(*, args, cwd, check, **kwargs):
        assert cwd == tmp_path and check
        args = tuple(args)
        calls.append(args)
        reply = responses.get(args, responses.get(args[:2], ""))
        if isinstance(reply, list):
            reply = reply.pop(0)
        if reply is None:
            raise subprocess.CalledProcessError(1, args, stderr="operation failed")
        if args[0] == "dotnet":
            dll.write_bytes(b"built")
            settings.CONSOLE_DLL.write_bytes(b"console")
        return subprocess.CompletedProcess(args, 0, stdout=reply)

    monkeypatch.setattr(subprocess, "run", fake_run)
    return calls, responses


def invoke(answer="y\n"):
    return CliRunner().invoke(
        main, ["release", "--game-dir", str(settings.ROOT / "game")], input=answer
    )


def test_release_builds_and_publishes_project_version(checkout):
    calls, _ = checkout
    result = invoke()
    assert result.exit_code == 0, result.output
    assert "Publish this release?" in result.output
    assert "https://example.com/release" in result.output
    assert calls[1:4] == [
        ("git", "switch", "main"),
        ("git", "fetch", "origin", "main"),
        ("git", "merge", "--ff-only", "FETCH_HEAD"),
    ]
    assert ("gh", "auth", "status") in calls
    build = next(c for c in calls if c[0] == "dotnet")
    assert f"-p:SailwindDir={settings.ROOT / 'game'}" in build
    archive = settings.ROOT / "SailCLI-1.2.3.zip"
    with ZipFile(archive) as bundle:
        assert bundle.namelist() == ["SailCLI.dll", "SailConsole.dll"]
        assert bundle.read("SailCLI.dll") == b"built"
        assert bundle.read("SailConsole.dll") == b"console"
    assert calls[-3:] == [
        ("git", "tag", "-a", "v1.2.3", "abc", "-m", "Release v1.2.3"),
        ("git", "push", "origin", "refs/tags/v1.2.3:refs/tags/v1.2.3"),
        (
            "gh",
            "release",
            "create",
            "v1.2.3",
            str(archive),
            str(settings.CONSOLE_DLL),
            "--verify-tag",
            "--notes-file",
            str(settings.RELEASE_NOTES),
        ),
    ]


def assert_unpublished(calls):
    assert not any(
        c[:3] == ("git", "tag", "-a") or c[:2] in (("git", "push"), ("gh", "release"))
        for c in calls
    )


@pytest.mark.parametrize("answer", ["n\n", "\n", ""])
def test_release_requires_confirmation(checkout, answer):
    calls, _ = checkout
    assert invoke(answer).exit_code != 0
    assert settings.RELEASE_DLL.is_file()
    assert_unpublished(calls)


@pytest.mark.parametrize(
    ("command", "reply"),
    [
        (("git", "status"), " M file"),
        (("git", "fetch"), None),
        (("git", "merge"), None),
        (("git", "rev-parse", "HEAD"), "ahead"),
        (("git", "tag"), "v1.2.3"),
        (("git", "ls-remote"), "existing tag"),
        (("gh", "auth"), None),
    ],
)
def test_preflight_stops_before_build(checkout, command, reply):
    calls, responses = checkout
    responses[command] = reply
    assert invoke().exit_code != 0
    assert not any(c[0] == "dotnet" for c in calls)
    assert_unpublished(calls)


@pytest.mark.parametrize(
    "problem", ["missing notes", "empty notes", "missing version", "invalid XML"]
)
def test_release_requires_notes_and_version(checkout, problem):
    calls, _ = checkout
    if problem == "missing notes":
        settings.RELEASE_NOTES.unlink()
    elif problem == "empty notes":
        settings.RELEASE_NOTES.write_text(" ")
    else:
        settings.VERSION_FILE.write_text(
            "<Project/>" if problem == "missing version" else "<"
        )
    result = invoke()
    assert result.exit_code == 1 and "Error:" in result.output
    assert not settings.RELEASE_DLL.exists()
    assert_unpublished(calls)


@pytest.mark.parametrize(
    ("command", "reply"),
    [
        (("git", "status"), ["", " M file"]),
        (("git", "rev-parse", "HEAD"), ["abc", "def"]),
        (("dotnet", "build"), None),
    ],
)
def test_checkout_changes_and_build_failure_prevent_tagging(checkout, command, reply):
    calls, responses = checkout
    responses[command] = reply
    assert invoke().exit_code == 1
    assert_unpublished(calls)


@pytest.mark.parametrize(
    ("command", "message"),
    [
        (("git", "push"), "Local tag v1.2.3 remains"),
        (("gh", "release"), "Tag v1.2.3 remains on origin"),
    ],
)
def test_publication_failure_reports_tag_state(checkout, command, message):
    calls, responses = checkout
    responses[command] = None
    result = invoke()
    assert result.exit_code == 1
    assert message in result.output
    assert calls[-1][:2] == command
