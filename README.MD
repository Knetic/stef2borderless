Star Trek Elite Force II -- Borderless Launcher
===============================================

Star Trek Elite Force II (stef2) predates the concept of "borderless fullscreen" display. This launches the game as a borderless fullscreen window, so you don't need to put up with exclusive fullscreen shenanigans.

## Usage

The releases page has prebuilt binaries. Put `EF2Borderless.exe` in the game’s installation directory, sibling to `EF2.exe`. Run `EF2Borderless` instead of `EF2` to get the borderless effect. 

There's no other changes made to your config or system by this, so "uninstallation" is just deleting that borderless executable.

## Building

Only windows builds are supported. Requires .NET SDK and .NET Framework 4.8 targeting pack installed.

Buildable with;
```
dotnet build --configuration Release
```

The executable will be in `bin\Release\net48`.

## AS-IS

This project is provided "as-is". The author won't be taking PR's or responding to issues on github (or elsewhere).
It is open source so that other people can benefit from using it, forking it, or just seeing how it works. But it is not a living project.
