using System.Windows;
using System.IO;
namespace Synapse;

public partial class App : Application
{
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Synapse");
    static readonly Mutex Single = new(false, @"Local\SynapseStudyApp");
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Shell.Palette(false);
        bool testing = e.Args.Contains("--smoke-test");
        try
        {
            if (!testing && !Single.WaitOne(0)) { Shell.Dialog("Synapse is already open", "Switch to the existing Synapse window to continue.", "OK", cancel: false); Shutdown(); return; }
        }
        catch (AbandonedMutexException) { }
        try
        {
            if (testing)
            {
                var temp = Directory.CreateTempSubdirectory();
                try
                {
                    Store test = new(temp.FullName);
                    var window = new Shell(test, await Task.Run(test.Load));
                    MainWindow = window;
                    window.Show();
                    await window.Smoke();
                    Shutdown(0);
                }
                finally { temp.Delete(true); }
                return;
            }
            Store storage = new(Folder);
            var data = await Task.Run(storage.Load);
            var shell = new Shell(storage, data);
            MainWindow = shell;
            shell.Loaded += (_, _) => shell.PlayIntro();
            shell.Show();
        }
        catch (Exception ex) { if (testing) { Console.Error.WriteLine(ex); Shutdown(1); return; } Shell.Dialog("Unable to open Synapse", ex.Message + "\nYour library has not been reset.", "Close", cancel: false); Shutdown(1); }
    }
}
