using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using Java.Interop;
using Synapse.Mobile;
using System.Text;
using System.Text.Json;
using Uri = Android.Net.Uri;
using WebView = Android.Webkit.WebView;

namespace Synapse.Droid;

[Activity(Label = "Synapse", MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize |
        ConfigChanges.UiMode | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public sealed class MainActivity : Activity, IDevice
{
    WebView web = null!;
    MobileSession? session;
    CancellationTokenSource? operation;
    TaskCompletionSource<Uri>? picker;
    readonly SemaphoreSlim queue = new(1);
    string folder = "";
    volatile bool closed;
    bool? dark;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        folder = FilesDir!.AbsolutePath;
        web = new WebView(this);
        var settings = web.Settings;
        settings.JavaScriptEnabled = true;
        settings.AllowFileAccess = false;
        settings.AllowContentAccess = false;
        settings.BlockNetworkLoads = true;
        settings.DomStorageEnabled = false;
        settings.MixedContentMode = MixedContentHandling.NeverAllow;
        settings.SetSupportMultipleWindows(false);
        web.SetWebViewClient(new LocalClient());
        web.AddJavascriptInterface(new Bridge(this), "SynapseHost");
        var root = new FrameLayout(this);
        root.AddView(web, new FrameLayout.LayoutParams(-1,-1));
        if (OperatingSystem.IsAndroidVersionAtLeast(35)) root.SetOnApplyWindowInsetsListener(new InsetsListener());
        SetContentView(root);
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new BackHandler(this));
        web.LoadDataWithBaseURL("https://synapse.invalid/", MobileSession.Document(), "text/html", "UTF-8", null);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
    sealed class BackHandler(MainActivity app) : Java.Lang.Object, global::Android.Window.IOnBackInvokedCallback
    {
        public void OnBackInvoked() => app.Eval("back()");
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android35.0")]
    sealed class InsetsListener : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View? v, WindowInsets? insets)
        {
            var edges = insets!.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout() | WindowInsets.Type.Ime());
            v!.SetPadding(edges.Left,edges.Top,edges.Right,edges.Bottom);
            return insets;
        }
    }

    sealed class LocalClient : WebViewClient
    {
        public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request) => true;
        public override WebResourceResponse? ShouldInterceptRequest(WebView? view, IWebResourceRequest? request) =>
            new WebResourceResponse("text/plain","utf-8", Stream.Null);
    }

    sealed class Bridge(MainActivity app) : Java.Lang.Object
    {
        [JavascriptInterface, Export("dispatch")]
        public void Dispatch(string id, string payload)
        {
            if (id == "cancel") { app.operation?.Cancel(); return; }
            _ = app.DispatchAsync(id, payload);
        }
    }

    async Task DispatchAsync(string id, string payload)
    {
        await queue.WaitAsync();
        try
        {
            if (closed) return;
            using var cts = new CancellationTokenSource();
            operation = cts;
            string json = await Task.Run(async () =>
            {
                session ??= new MobileSession(this, folder);
                return await session.Handle(id, payload, cts.Token);
            });
            using var result = JsonDocument.Parse(json);
            bool exit = result.RootElement.GetProperty("exit").GetBoolean();
            bool night = result.RootElement.GetProperty("dark").GetBoolean();
            RunOnUiThread(() =>
            {
                if (closed) return;
                if (exit) { MoveTaskToBack(true); }
                if (dark != night)
                {
                    dark = night;
                    var color = global::Android.Graphics.Color.ParseColor(night ? "#141421" : "#FAF8F6");
                    Window!.SetBackgroundDrawable(new global::Android.Graphics.Drawables.ColorDrawable(color));
                    if (!OperatingSystem.IsAndroidVersionAtLeast(35))
                    {
                        Window.SetStatusBarColor(color);
                        Window.SetNavigationBarColor(color);
                    }
                    if (OperatingSystem.IsAndroidVersionAtLeast(30))
                    {
                        var mask = WindowInsetsControllerAppearance.LightStatusBars | WindowInsetsControllerAppearance.LightNavigationBars;
                        Window!.InsetsController?.SetSystemBarsAppearance(night ? 0 : (int)mask, (int)mask);
                    }
                    else
                    {
                        Window.DecorView.SystemUiFlags = night ? 0 :
                            SystemUiFlags.LightStatusBar | SystemUiFlags.LightNavigationBar;
                    }
                }
                web.EvaluateJavascript($"receive({json})",null);
            });
        }
        catch (Exception ex)
        {
            string error = JsonSerializer.Serialize(new { status = "Synapse could not finish. " + ex.Message });
            Eval($"receive({error})");
        }
        finally { operation = null; queue.Release(); }
    }

    void Eval(string script) => RunOnUiThread(() => { if (!closed) web.EvaluateJavascript(script,null); });
    public void Progress(string text) => Eval($"progress({JsonSerializer.Serialize(text)})");
    public bool ReducedMotion => !global::Android.Animation.ValueAnimator.AreAnimatorsEnabled();
    public string? ReadKey(string url) => Secrets.Read(folder, url);
    public void SetKey(string url, string key) => Secrets.Write(folder, url, key);
    public void Copy(string text) => RunOnUiThread(() =>
        ((ClipboardManager)GetSystemService(ClipboardService)!).PrimaryClip = ClipData.NewPlainText("Synapse", text));

    public Task<bool> Confirm(string title, string message, string accept)
    {
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        RunOnUiThread(() =>
        {
            if (closed) { tcs.TrySetResult(false); return; }
            var dialog = new AlertDialog.Builder(this)!.SetTitle(title)!.SetMessage(message)!
                .SetNegativeButton("Cancel", (_,_) => tcs.TrySetResult(false))!
                .SetPositiveButton(accept, (_,_) => tcs.TrySetResult(true))!.Create()!;
            dialog.CancelEvent += (_,_) => tcs.TrySetResult(false);
            dialog.DismissEvent += (_,_) => tcs.TrySetResult(false);
            dialog.Show();
        });
        return tcs.Task;
    }

    Task<Uri> Choose(bool export)
    {
        var tcs = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
        RunOnUiThread(() =>
        {
            if (closed) { tcs.TrySetCanceled(); return; }
            try
            {
                var intent = new Intent(export ? Intent.ActionCreateDocument : Intent.ActionOpenDocument);
                intent.AddCategory(Intent.CategoryOpenable);
                intent.SetType(export ? "application/json" : "*/*");
                if (export) intent.PutExtra(Intent.ExtraTitle,"Synapse-backup.json");
                picker = tcs;
                StartActivityForResult(intent,101);
            }
            catch (Exception ex) { tcs.TrySetException(ex); }
        });
        return tcs.Task;
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != 101) return;
        if (resultCode == Result.Ok && data?.Data is Uri uri && uri.Scheme == "content") picker?.TrySetResult(uri);
        else picker?.TrySetCanceled();
        picker = null;
    }

    public async Task Export(string json, CancellationToken token)
    {
        var uri = await Choose(true);
        using var output = ContentResolver!.OpenOutputStream(uri, "wt") ?? throw new IOException("Cannot open backup destination.");
        await output.WriteAsync(Encoding.UTF8.GetBytes(json),token);
    }

    public async Task<(string Name, string Text)> Import(bool backup, CancellationToken token)
    {
        var uri = await Choose(false);
        using var cursor = ContentResolver!.Query(uri, ["_display_name"], null,null,null);
        string name = cursor?.MoveToFirst() == true ? cursor.GetString(0) ?? "" : uri.LastPathSegment ?? "";
        string ext = backup ? ".json" : Path.GetExtension(name).ToLowerInvariant();
        if (!backup && ext is not (".txt" or ".md" or ".pdf" or ".docx")) throw new IOException("Choose TXT, MD, PDF or DOCX.");
        string path = Path.Combine(CacheDir!.AbsolutePath, Library.Id() + ext);
        try
        {
            using (var src = ContentResolver.OpenInputStream(uri) ?? throw new IOException("Cannot open file."))
            using (var dest = File.Create(path))
            {
                byte[] buffer = new byte[65536];
                int read;
                while ((read = await src.ReadAsync(buffer,token)) > 0)
                {
                    if (dest.Length + read > (backup ? 128L : 25L) * 1024 * 1024)
                        throw new IOException(backup ? "Backup exceeds 128 MiB." : "Split files larger than 25 MiB before importing.");
                    await dest.WriteAsync(buffer.AsMemory(0,read),token);
                }
            }
            return (name, backup ? await File.ReadAllTextAsync(path, token) : Documents.Extract(path,token));
        }
        finally { File.Delete(path); }
    }

    public override void OnBackPressed() => Eval("back()");
    protected override void OnPause()
    {
        Eval("flushDraft()");
        base.OnPause();
    }
    protected override void OnResume()
    {
        base.OnResume();
        Eval("window.tick && tick()");
    }
    protected override void OnDestroy()
    {
        closed = true;
        operation?.Cancel();
        picker?.TrySetCanceled();
        web.RemoveJavascriptInterface("SynapseHost");
        ((ViewGroup?)web.Parent)?.RemoveView(web);
        web.Destroy();
        base.OnDestroy();
    }
}
