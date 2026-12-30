namespace System.Runtime.CompilerServices;

// Each project of the router has an internal copy that is visible here; one of its own ends the ambiguity.
internal static class IsExternalInit { }

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ModuleInitializerAttribute : Attribute { }
