# InjectorHelpers.Setup regression (#1258)

On Linux x64 with the .NET 10 SDK, the .NET 6 runtime and a C compiler, build
MelonLoader for `linux-x64`, then:

```sh
bash tests/InjectorHelpersSetup/run.sh Output/Release/linux-x64/MelonLoader/net6
```

Runs the real Il2CppInterop `InjectorHelpers.Setup` against a tiny fake
`GameAssembly`. It checks that a missing `GenericMethod::GetMethod` stops Setup
without the fix, is skipped with it, and that the hook still installs when found.
It does not run a game or prove that the later hooks work.
