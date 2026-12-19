"""Register SailCLI repository commands."""

import click

from tools.maintenance.install import install
from tools.maintenance.release import release


@click.group()
def main() -> None:
    """SailCLI development tools."""


main.add_command(install)
main.add_command(release)
