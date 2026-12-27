using System;
using System.Globalization;
using Xunit;

namespace NetVsMcp.Vsix.Tests
{
    // Set NETVSMCP_TEST_CULTURE (for example tr-TR) to run every test under that culture, as the
    // extension runs inside a Visual Studio whose Windows regional format is not English.
    internal static class TestCulture
    {
        internal static readonly string? Requested = Environment.GetEnvironmentVariable("NETVSMCP_TEST_CULTURE");

        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Apply()
        {
            if (string.IsNullOrWhiteSpace(Requested)) return;
            var culture = CultureInfo.GetCultureInfo(Requested!.Trim());
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
    }

    public sealed class TestCultureTests
    {
        [Fact]
        public void RequestedCultureIsInEffect()
        {
            if (string.IsNullOrWhiteSpace(TestCulture.Requested)) return;
            Assert.Equal(TestCulture.Requested!.Trim(), CultureInfo.CurrentCulture.Name);
        }
    }
}

namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    internal sealed class ModuleInitializerAttribute : Attribute
    {
    }
}
