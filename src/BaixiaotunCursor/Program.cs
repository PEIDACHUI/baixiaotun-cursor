namespace Baixiaotun;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // 支持命令行静默调用：--install [tjb|blue] / --restore / --uninstall / --skins
        if (args.Length > 0)
        {
            switch (args[0].ToLowerInvariant())
            {
                case "--install":
                    {
                        string skin = args.Length > 1 ? args[1].ToLowerInvariant() : CursorPack.Default.Key;
                        if (!CursorPack.Skins.Any(x => x.Key == skin)) skin = CursorPack.Default.Key;
                        Installer.Install(skin);
                        return;
                    }
                case "--restore":
                    Installer.Restore();
                    return;
                case "--uninstall":
                    Installer.Uninstall();
                    return;
                case "--skins":
                    try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }
                    foreach (var s in CursorPack.Skins)
                        Console.WriteLine($"{s.Key}\t{s.Name}");
                    return;
            }
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}