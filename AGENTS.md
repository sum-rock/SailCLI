# Working on SailCLI

SailCLI adds console commands to Sailwind. Before editing, check
`git status --short` and read the relevant code and documentation. Preserve user
changes. Current user instructions take precedence over historical design
choices.

## Scope and workflow

- Implementation requests authorize editing, building and checking. Get an
  explicit request before committing, pushing, altering saves or replacing
  installed game files.
- Edit `README.md` only when the user explicitly requests a README change.
- Use temporary fixtures and mock external operations when testing workflows
  that interact with game installations, saves or external services.

## Game references

- Read the maintainer's existing game code snapshot at
  `~/Documents/SailwindGame` in place. Leave decompilation to the maintainer.
- Inspect only game code and assets the user has identified. Ask for a path if
  you need another reference.
- Follow applicable usage terms. Describe game behavior in your own words and
  cite the source path and relevant symbol. Do not copy or redistribute
  proprietary game code, assemblies or assets.

## Design and C# style

- Keep code paths simple. Ask for clarification if a request appears to require
  a complex implementation.
- Avoid patching external dependencies. Preserve save compatibility with the
  last tagged release when applicable.
- Prefer named arguments for readability.
- Prefer one class per file. Describe its responsibility in a comment at the top
  of the file. Keep small supporting structs, enums and interfaces in the same
  file as their primary consumer.
- Group related patches by target within each module. Keep patches for other
  mods in a compatibility module unless they belong to a single feature.
- Group support classes in a subdirectory beside the class they support. Avoid
  nesting directories more than four levels below the source root.

## Documentation and commit messages

- Treat code as the source of truth. Write clearly and concisely, using examples
  where helpful. Keep in-game validation reminders and runtime checklists out of
  documentation.
- When asked for a commit message, describe the change in the present tense on
  the first line. Use the body to explain why the change was needed and what
  problem it solves. Omit verification results.

## Verification and handoff

- Enter the pinned development environment with `nix develop` from the
  repository root. Do not change dependencies to bypass restore or network
  failures.
- Check changed Markdown with Prettier `--check` and fix formatting with
  `--write`. For C#, use CSharpier `check` to verify and `format` to fix
  formatting when configured.
- Build Release for plugin changes and run the available checks. For
  documentation-only changes, check formatting and review the diff, links and
  paths. A build is unnecessary.
- Summarize the changes and checks actually run. Include the version and built
  DLL path when applicable.
