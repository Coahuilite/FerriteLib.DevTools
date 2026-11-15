using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace FerriteLib.UiKit.Tools.Native17;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args.Contains("--help"))
            {
                Console.WriteLine("Local " + LocalNativeBuild.Version + " same-backend preview: --game <local-game-root> --fl <fixed-native-FL.dll> --state <isolated-tools-directory> [--page <registered-id>] [--background] [--attach] [--agent --writable] [--author-directory <root> --watch] [--language zh-Hans|en] [--stage --target-width <pixels> --target-height <pixels> --ui-scale <preference>] [--export-frame <new.png> --exit-after-export]");
                return 0;
            }
            string game = Path.GetFullPath(Argument(args, "--game"));
            LocalNativeBuild.Require(game);
            string input = Path.GetFullPath(Argument(args, "--fl"));
            string state = Path.GetFullPath(Argument(args, "--state"));
            Directory.CreateDirectory(state);
            Directory.SetCurrentDirectory(state);
            AssemblyLoadContext.Default.Resolving += (_, name) =>
            {
                string path = name.Name == "FerriteLib.UiKit" ? input : Path.Combine(game, name.Name + ".dll");
                return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
            };
            AssemblyLoadContext.Default.ResolvingUnmanagedDll += (_, name) =>
            {
                string path = Path.Combine(game, name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? name : name + ".dll");
                return File.Exists(path) ? NativeLibrary.Load(path) : IntPtr.Zero;
            };
            AssemblyLoadContext.Default.LoadFromAssemblyPath(input);
            TextWriter output = Console.Out;
            if (args.Contains("--agent")) Console.SetOut(Console.Error);
            return Run(args, game, input, state, output);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("Unsupported at startup: " + error);
            return 1;
        }
    }
    internal static string Argument(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException(name + " is required.");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(string[] args, string game, string input, string state, TextWriter output) => LocalUiBridge.Run(args, game, input, state, output);
}
