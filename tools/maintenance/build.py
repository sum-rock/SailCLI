"""Build the Release plugins against the selected Sailwind installation."""

from pathlib import Path
import subprocess

import click

from tools import settings


def rebuild(*, game_dir: Path) -> tuple[Path, Path]:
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

    outputs = settings.RELEASE_DLL, settings.CONSOLE_DLL
    for dll in outputs:
        if not dll.is_file():
            raise click.ClickException(f"Build did not produce the Release DLL: {dll}")
    return outputs
