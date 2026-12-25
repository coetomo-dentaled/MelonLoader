using System;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.Startup;

// args: <install fix: true|false> <expected: hooked|skipped|throws>
NativeLibrary.Load("GameAssembly.so"); // Il2CppInterop looks it up among the loaded modules
var unityVersion = new AssetRipper.Primitives.UnityVersion(6000, 3, 30);
var detours = new RecordingDetours();
Il2CppInteropRuntime.Create(new() { UnityVersion = unityVersion, DetourProvider = detours }).Start();

var loader = typeof(MelonLoader.MelonLogger).Assembly;
var version = AccessTools.Property(loader.GetType("MelonLoader.InternalUtils.UnityInformationHandler"), "EngineVersion");
version.SetValue(null, unityVersion);
AccessTools.Field(loader.GetType("MelonLoader.Core"), "HarmonyInstance").SetValue(null, new HarmonyLib.Harmony("test"));

// The logger normally writes through the native bootstrap.
var bootstrap = loader.GetType("MelonLoader.InternalUtils.BootstrapLibrary");
var library = Activator.CreateInstance(bootstrap);
var logError = AccessTools.Property(bootstrap, "LogError");
logError.SetValue(library, Delegate.CreateDelegate(logError.PropertyType, typeof(TestLog).GetMethod("Error")));
AccessTools.Property(loader.GetType("MelonLoader.InternalUtils.BootstrapInterop"), "Library").SetValue(null, library);

if (bool.Parse(args[0]))
    AccessTools.Method(loader.GetType("MelonLoader.Fixes.Il2CppInterop.Il2CppInteropInjectorHelpersSetupFix"), "Install").Invoke(null, null);

// The fixture has no targets for the later hooks, so Setup always throws; what matters is where.
Exception error = null;
try { AccessTools.Method(typeof(ClassInjector).Assembly.GetType("Il2CppInterop.Runtime.Injection.InjectorHelpers"), "Setup").Invoke(null, null); }
catch (TargetInvocationException e) { error = e.InnerException; }

// "skipped" must mean Setup got past this hook, not that it failed before reaching it.
var hook = AccessTools.Field(typeof(ClassInjector).Assembly.GetType("Il2CppInterop.Runtime.Injection.InjectorHelpers"), "GenericMethodGetMethodHook_Unity6").GetValue(null);
var applied = (bool)AccessTools.Field(hook.GetType(), "_isApplied").GetValue(hook);
var actual = error.Message.Contains("GenericMethod::GetMethod not found") ? "throws"
    : !applied ? "failed early" : detours.Count > 0 ? "hooked" : "skipped";
Console.WriteLine($"{actual}, then: {error}");
return actual == args[1] ? 0 : 1;

static class TestLog
{
    public static void Error(string msg, int length, string section, int sectionLength, bool warning)
        => Console.WriteLine($"[{(warning ? "WARNING" : "ERROR")}] {msg}");
}

class RecordingDetours : IDetourProvider
{
    public int Count;
    public IDetour Create<T>(IntPtr original, T target) where T : Delegate { Count++; return new NoDetour(original, target); }

    record NoDetour(IntPtr Target, Delegate Managed) : IDetour
    {
        public IntPtr Detour => Target;
        public IntPtr OriginalTrampoline => Target;
        public void Apply() { }
        public T GenerateTrampoline<T>() where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(Target);
        public void Dispose() { }
    }
}
