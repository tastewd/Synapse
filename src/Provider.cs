using System.IO;
using System.Text;
using System.Security.Cryptography;
namespace Synapse;

public static class Provider
{
    public static Uri Base(string url) => ChatClient.Base(url);
    static string KeyFile(string url) => Path.Combine(App.Folder, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Base(url).AbsoluteUri))) + ".key");
    public static void Key(string url, string key)
    {
        var file = KeyFile(url);
        if (key == "") File.Delete(file);
        else File.WriteAllBytes(file, ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser));
    }
    static string? ReadKey(string url)
    {
        var key = KeyFile(url);
        return File.Exists(key) ? Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(key), null, DataProtectionScope.CurrentUser)) : null;
    }
    public static Task<string> Request(Profile p, string? prompt, CancellationToken token, Message[]? recent = null) =>
        ChatClient.Request(p, prompt, token, recent, uri => Task.FromResult(Shell.Dialog("Remote AI",
            $"Send this request, any recent conversation context and selected text to {uri.Host}? Provider fees and data retention may apply.",
            "Send", System.Windows.Application.Current.MainWindow)), ReadKey);
}
