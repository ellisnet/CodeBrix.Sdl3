using System;
using NgrokRunner.Core;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Ngrok;
using NgrokRunner.Core.Sites;
using NgrokRunner.Core.Ssh;
using NgrokRunner.Ui;
using NgrokRunner.Views;

namespace NgrokRunner;

/// <summary>Starts the application.</summary>
public static class Program
{
    /// <summary>Opens the window and runs until it is closed.</summary>
    /// <returns>0 when everything went well.</returns>
    public static int Main()
    {
        if (!OperatingSystem.IsLinux())
        {
            Console.Error.WriteLine("NgrokRunner runs on Debian-based Linux only.");
            return 1;
        }

        try
        {
            var store = new SiteStore();
            using var onlyOne = store.Lock();
            var connector = new SshConnector();
            using var computers = new ComputerPool(connector);
            using var checker = new PublicAddressChecker();
            using var manager = new SiteManager(store, computers, checker);
            using var window = new AppWindow("NgrokRunner", 1640, 860);
            manager.StartWatching();
            window.Run(new MainView(window, manager, computers, connector));
            return 0;
        }
        catch (NgrokRunnerException e)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }
}
