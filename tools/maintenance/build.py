"""Build the Release plugin against the selected Sailwind installation."""

from pathlib import Path
import subprocess

import click

from tools import settings


def rebuild(*, game_dir: Path) -> Path:
    arguments = [
        "dotnet",
        "build",
        str(settings.PROJECT_FILE),
        "-c",
        "Release",
        "-t:Rebuild",
        f"-p:SailwindDir={game_dir}",
    ]
    try:
        subprocess.run(args=arguments, cwd=settings.ROOT, check=True)
    except subprocess.CalledProcessError as error:
        raise click.ClickException(
            f"Build failed with status {error.returncode}"
        ) from error

    dll = settings.RELEASE_DLL
    if not dll.is_file():
        raise click.ClickException(f"Build did not produce the Release DLL: {dll}")
    return dll
