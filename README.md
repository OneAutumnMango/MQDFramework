# MQDFramework

Game-agnostic modding framework for a Unity Mono game (BepInEx 5 + Harmony): a shared in-game overlay with a log panel, module and settings management, hot-reloadable mods, and helpers for finding objects, dumping scenes and inspecting types.

- [Tutorials](docfx/tutorials/index.md): learn by writing a first mod and testing a module.
- [How-to guides](docfx/how-to/index.md): steps for a specific goal.
- [Reference](docfx/reference/index.md): settings, formats, commands and the API.
- [Explanation](docfx/explanation/index.md): what the framework is and why it is built this way.

```
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release
dotnet format MQDFramework.sln --verify-no-changes --severity warn
```

Status: nothing here has been verified in a running game yet; see [Status and known issues](docfx/reference/status-and-known-issues.md). Progress: [PROGRESS.md](PROGRESS.md).
