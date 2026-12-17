"""Register SailCLI repository commands."""

import click

from tools.maintenance.install import install


@click.group()
def main() -> None:
    """SailCLI development tools."""


main.add_command(install)
