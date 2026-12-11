using Game;
using MiniMod.Host;

internal static class Program {
    private static void Main() {
        var game = new ExperienceSystem();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("""
            ███╗   ███╗██╗███╗   ██╗██╗███╗   ███╗ ██████╗ ██████╗
            ████╗ ████║██║████╗  ██║██║████╗ ████║██╔═══██╗██╔══██╗
            ██╔████╔██║██║██╔██╗ ██║██║██╔████╔██║██║   ██║██║  ██║
            ██║╚██╔╝██║██║██║╚██╗██║██║██║╚██╔╝██║██║   ██║██║  ██║
            ██║ ╚═╝ ██║██║██║ ╚████║██║██║ ╚═╝ ██║╚██████╔╝██████╔╝
            ╚═╝     ╚═╝╚═╝╚═╝  ╚═══╝╚═╝╚═╝     ╚═╝ ╚═════╝ ╚═════╝
         """);

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("""   ─────────────[ P L U G I N   S Y S T E M ]─────────────""");
        Console.WriteLine();
        Console.ResetColor();

        string pluginDirectory = Path.Combine(AppContext.BaseDirectory, "Plugins");
        Directory.CreateDirectory(pluginDirectory);

        var loader = new PluginLoader(pluginDirectory);
        loader.LoadPlugins(game);

        game.DefeatEnemy();
    }
}
