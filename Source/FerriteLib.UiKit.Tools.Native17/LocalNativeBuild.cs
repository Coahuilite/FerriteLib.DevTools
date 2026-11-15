using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace FerriteLib.UiKit.Tools.Native17;

// Record the actual local inputs. Identity prevents mixed sessions, not game patch upgrades.
internal static class LocalNativeBuild
{
    internal static string Version { get; private set; } = "RimWorld 1.7 (current local interfaces)";
    internal static IReadOnlyDictionary<string, string> Modules { get; private set; } = new Dictionary<string, string>();
    internal static void Require(string root)
    {
        Version = File.ReadAllText(Path.Combine(root, "Version.txt")).Trim();
        string versionToken = Version.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        if (!System.Version.TryParse(versionToken, out var version) || version.Major != 1 || version.Minor != 7)
            throw new NotSupportedException("This bridge targets RimWorld 1.7 interfaces; selected input is " + Version + ".");
        var modules = new Dictionary<string, string>();
        foreach (string name in new[] { "Assembly-CSharp", "RimWorld", "UnityStubs", "Waylith" })
        {
            using var stream = File.OpenRead(Path.Combine(root, name + ".dll"));
            using var pe = new PEReader(stream);
            MetadataReader metadata = pe.GetMetadataReader();
            modules.Add(name, metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString());
        }
        Modules = modules;
    }

    internal static void RequireLoadedIdentity()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            if (Modules.TryGetValue(assembly.GetName().Name ?? "", out string? expected)
                && assembly.ManifestModule.ModuleVersionId.ToString() != expected)
                throw new NotSupportedException("Loaded module differs from selected local input: " + assembly.GetName().Name);
    }
}
