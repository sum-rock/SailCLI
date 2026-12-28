SailCLI now runs on SailConsole, a standalone console that other mods can use to
provide their own shells. Press Ctrl+Tab while the console is open to switch
between installed shells.

- For SailCLI, extract both DLLs from the SailCLI ZIP into
  `Sailwind/BepInEx/plugins/`. The archive includes SailConsole.
- For another shell that only requires SailConsole, place `SailConsole.dll` in
  the same plugins directory. The console stays inactive until a shell
  registers.

When upgrading, close Sailwind and remove any older copies from plugin
subdirectories such as `BepInEx/plugins/SailCLI/` before extracting the ZIP.
Keep just one copy of each DLL in the active installation or profile.
