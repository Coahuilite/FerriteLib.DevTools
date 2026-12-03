using FerriteLib.DevTools;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace FerriteLib.DevTools.Headless;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args.Contains("--help"))
            {
                Console.WriteLine("FerriteLib DevTools — local headless JSON-RPC product host");
                Console.WriteLine("dotnet FerriteLib.DevTools.Headless.dll --fl <neutral/FerriteLib.UiKit.dll> [--writable] [--author-directory <root> --watch] [--language zh-Hans|en] [--registration <author.dll>::<qualified-type> --page <id>] [--attach --state <isolated-directory>]");
                Console.WriteLine("No game, GPU or native font renderer is started. Native geometry and wrapper/IME rendering are Unsupported.");
                return 0;
            }
            int index = Array.IndexOf(args, "--fl");
            if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("--fl requires an explicit FerriteLib 0.9.x Neutral assembly.");
            string input = Path.GetFullPath(args[index + 1]);
            AssemblyName identity = AssemblyName.GetAssemblyName(input);
            AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == identity.Name
                ? AssemblyLoadContext.Default.LoadFromAssemblyPath(input) : null;
            Assembly carrier = AssemblyLoadContext.Default.LoadFromAssemblyPath(input);
            ToolsCompatibility.RequireAssembly(carrier);
            if (carrier.GetReferencedAssemblies().Any(a => a.Name == "Assembly-CSharp" || a.Name == "UnityStubs"))
                throw new NotSupportedException("Headless requires the neutral carrier, not the native game carrier.");
            TextWriter output = Console.Out;
            Console.SetOut(Console.Error); // Author logging is data, never protocol framing.
            return RunOwner(args, input, output);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex); // Preserve the original and subsequent cleanup causes.
            return 1;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunOwner(string[] args, string input, TextWriter output) => ToolsApplication.Run(args, input, output);
}

