using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace FerriteLib.UiKit.Tools.Native17;

// Exact local reference/resource identity, not a claim that all 1.7 builds are interchangeable.
internal static class LocalNativeBuild
{
    internal const string Version = "1.7.5000 rev1275";
    internal static readonly IReadOnlyDictionary<string, string> Modules = new Dictionary<string, string>
    {
        ["Assembly-CSharp"] = "6c268a95-d1a8-4d6f-ad81-e5dcf6949c0e",
        ["RimWorld"] = "180b02da-6e7a-4df1-81a2-8b9d34c0783c",
        ["UnityStubs"] = "277d83a6-fee8-4080-bc76-419bd01ad076",
        ["Waylith"] = "4f3848b9-5382-47d0-9e27-c25302708aab"
    };
    internal static void Require(string root)
    {
        if (File.ReadAllText(Path.Combine(root, "Version.txt")).Trim() != Version)
            throw new NotSupportedException("This local bridge requires exactly " + Version + ".");
        foreach (var expected in Modules)
        {
            using var stream = File.OpenRead(Path.Combine(root, expected.Key + ".dll"));
            using var pe = new PEReader(stream);
            MetadataReader metadata = pe.GetMetadataReader();
            Guid actual = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
            if (actual.ToString() != expected.Value)
                throw new NotSupportedException("Changed local reference: " + expected.Key + " MVID " + actual + "; rebuild/revalidate the fixed bridge.");
        }
    }
}
