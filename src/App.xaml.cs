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
        try
        {
            if (!Single.WaitOne(0)) { Shell.Dialog("Synapse is already open", "Switch to the existing Synapse window to continue.", "OK", cancel: false); Shutdown(); return; }
        }
        catch (AbandonedMutexException) { }
        try
        {
            if (e.Args.Contains("--smoke-test"))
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
            MainWindow = new Shell(storage, data); MainWindow.Show();
        }
        catch (Exception ex) { if (e.Args.Contains("--smoke-test")) { Console.Error.WriteLine(ex); Shutdown(1); return; } Shell.Dialog("Unable to open Synapse", ex.Message + "\nYour library has not been reset.", "Close", cancel: false); Shutdown(1); }
    }
}
