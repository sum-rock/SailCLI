"""Build the published branch and confirm before tagging and releasing SailCLI."""

from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET
from zipfile import ZIP_DEFLATED, ZipFile

import click

from tools import settings
from tools.maintenance.build import rebuild


def run(*args: str) -> str:
    try:
        result = subprocess.run(
            args=args, cwd=settings.ROOT, capture_output=True, text=True, check=True
        )
    except subprocess.CalledProcessError as error:
        detail = (error.stderr or error.stdout or str(error)).strip()
        raise click.ClickException(f"{' '.join(args[:2])} failed: {detail}") from error
    return result.stdout.strip()


def prepare_checkout() -> str:
    if run("git", "status", "--porcelain"):
        raise click.ClickException("Commit or stash local changes before releasing.")
    branch = settings.RELEASE_BRANCH
    remote = settings.RELEASE_REMOTE
    run("git", "switch", branch)
    run("git", "fetch", remote, branch)
    run("git", "merge", "--ff-only", "FETCH_HEAD")
    commit = run("git", "rev-parse", "FETCH_HEAD")
    if run("git", "rev-parse", "HEAD") != commit:
        raise click.ClickException(f"Local {branch} differs from {remote}/{branch}.")
    return commit


def release_tag() -> str:
    # MSBuild generates PluginInfo.Version from this same project property.
    versions = ET.parse(settings.VERSION_FILE).findall("./PropertyGroup/Version")
    if len(versions) != 1 or not (versions[0].text or "").strip():
        raise click.ClickException(f"Expected one Version in {settings.VERSION_FILE}.")
    tag = f"v{versions[0].text.strip()}"
    ref = f"refs/tags/{tag}"
    run("git", "check-ref-format", ref)
    if run("git", "tag", "--list", tag):
        raise click.ClickException(f"Tag already exists locally: {tag}")
    if run("git", "ls-remote", "--tags", "--refs", settings.RELEASE_REMOTE, ref):
        raise click.ClickException(
            f"Tag already exists on {settings.RELEASE_REMOTE}: {tag}"
        )
    return tag


def package(tag: str, cli: Path, console: Path) -> Path:
    archive = cli.with_name(f"SailCLI-{tag.removeprefix('v')}.zip")
    with ZipFile(archive, "w", compression=ZIP_DEFLATED) as bundle:
        for dll in (cli, console):
            bundle.write(dll, arcname=dll.name)
    return archive


def publish(
    *, commit: str, tag: str, archive: Path, console: Path, notes: Path
) -> None:
    remote = settings.RELEASE_REMOTE
    ref = f"refs/tags/{tag}"
    run("git", "tag", "-a", tag, commit, "-m", f"Release {tag}")
    try:
        run("git", "push", remote, f"{ref}:{ref}")
    except (click.ClickException, OSError) as error:
        raise click.ClickException(
            f"{error}. Local tag {tag} remains. Check {remote} before retrying."
        ) from error
    click.echo(f"Pushed {tag} to {remote}.")
    try:
        url = run(
            "gh",
            "release",
            "create",
            tag,
            str(archive),
            str(console),
            "--verify-tag",
            "--notes-file",
            str(notes),
        )
    except (click.ClickException, OSError) as error:
        raise click.ClickException(
            f"{error}. Tag {tag} remains on {remote}. Check GitHub before retrying publication."
        ) from error
    click.echo(url)


@click.command()
@click.option(
    "--game-dir",
    type=click.Path(path_type=Path, file_okay=False),
    default=settings.DEFAULT_GAME,
    show_default=True,
)
def release(game_dir: Path) -> None:
    """Switch to main, fast-forward from origin and build the Release DLLs.

    Ask before pushing the version tag and publishing both assets with
    RELEASE_NOTES.md on GitHub. Requires a clean checkout and gh authentication.
    """
    try:
        commit = prepare_checkout()
        tag = release_tag()
        notes = settings.RELEASE_NOTES
        if not notes.is_file() or not notes.read_text(encoding="utf-8").strip():
            raise click.ClickException(f"Release notes missing or empty: {notes}")
        run("gh", "auth", "status")
        cli, console = rebuild(game_dir=game_dir.expanduser().resolve())
        archive = package(tag, cli, console)
        click.echo(
            f"Push {tag} at {commit} to {settings.RELEASE_REMOTE} and publish {archive} and {console} with {notes} on GitHub."
        )
        click.confirm("Publish this release?", default=False, abort=True)
        if (
            run("git", "status", "--porcelain")
            or run("git", "rev-parse", "HEAD") != commit
        ):
            raise click.ClickException(
                "Checkout changed during preparation. Nothing published."
            )
        publish(commit=commit, tag=tag, archive=archive, console=console, notes=notes)
    except (OSError, ET.ParseError, UnicodeError) as error:
        raise click.ClickException(str(error)) from error
