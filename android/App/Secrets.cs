using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
using System.Security.Cryptography;
using System.Text;

namespace Synapse.Droid;

static class Secrets
{
    const string Alias = "synapse.ai.v1";
    static string KeyFile(string folder, string url) => Path.Combine(folder,
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ChatClient.Base(url).AbsoluteUri))) + ".key");

    static IKey Key()
    {
        using var store = KeyStore.GetInstance("AndroidKeyStore")!;
        store.Load(null);
        if (store.GetKey(Alias,null) is IKey existing) return existing;
        using var generator = KeyGenerator.GetInstance("AES","AndroidKeyStore")!;
        using var spec = new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
            .SetBlockModes("GCM")!.SetEncryptionPaddings("NoPadding")!.SetKeySize(256)!.Build();
        generator.Init(spec);
        return generator.GenerateKey()!;
    }

    public static string? Read(string folder, string url)
    {
        string path = KeyFile(folder,url);
        if (!File.Exists(path)) return null;
        byte[] data = File.ReadAllBytes(path);
        using var aes = Cipher.GetInstance("AES/GCM/NoPadding")!;
        using var parameters = new GCMParameterSpec(128, data[..12]);
        using var key = Key();
        aes.Init(Javax.Crypto.CipherMode.DecryptMode,key,parameters);
        aes.UpdateAAD(Encoding.UTF8.GetBytes(ChatClient.Base(url).AbsoluteUri));
        return Encoding.UTF8.GetString(aes.DoFinal(data[12..])!);
    }

    public static void Write(string folder, string url, string value)
    {
        string path = KeyFile(folder,url);
        if (value == "") { File.Delete(path); return; }
        using var aes = Cipher.GetInstance("AES/GCM/NoPadding")!;
        using var key = Key();
        aes.Init(Javax.Crypto.CipherMode.EncryptMode,key);
        aes.UpdateAAD(Encoding.UTF8.GetBytes(ChatClient.Base(url).AbsoluteUri));
        byte[] iv = aes.GetIV()!;
        if (iv.Length != 12) throw new InvalidOperationException("Unsupported key storage on this device.");
        File.WriteAllBytes(path+".tmp", [..iv, ..aes.DoFinal(Encoding.UTF8.GetBytes(value))!]);
        File.Move(path+".tmp",path,true);
    }
}
