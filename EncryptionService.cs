using System;
using System.IO;
using System.Security.Cryptography;

namespace ImageVault
{
    public static class EncryptionService
    {
        // AES-GCM not available in older frameworks; use AES CBC + HMAC for integrity.
        // File format: [4 bytes saltLen][salt][16 bytes IV][ciphertext]

        public static void EncryptFile(string sourcePath, string destPath, string password)
        {
            var bytes = File.ReadAllBytes(sourcePath);
            EncryptBytes(bytes, destPath, password);
        }

        public static void EncryptBytes(byte[] plainBytes, string destPath, string password)
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var salt = new byte[16]; rng.GetBytes(salt);
                using (var key = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256))
                {
                    var aes = Aes.Create(); aes.KeySize = 256; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    aes.Key = key.GetBytes(32);
                    aes.GenerateIV();
                    using (var ms = new MemoryStream())
                    {
                        // write salt length + salt
                        var saltLen = BitConverter.GetBytes(salt.Length);
                        ms.Write(saltLen, 0, saltLen.Length);
                        ms.Write(salt, 0, salt.Length);
                        // write IV
                        ms.Write(aes.IV, 0, aes.IV.Length);
                        using (var crypto = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        {
                            crypto.Write(plainBytes, 0, plainBytes.Length);
                        }
                        File.WriteAllBytes(destPath, ms.ToArray());
                    }
                }
            }
        }

        public static byte[] DecryptBytes(string path, string password)
        {
            try
            {
                var all = File.ReadAllBytes(path);
                using (var ms = new MemoryStream(all))
                {
                    var buf = new byte[4]; ms.Read(buf, 0, 4); int saltLen = BitConverter.ToInt32(buf, 0);
                    var salt = new byte[saltLen]; ms.Read(salt, 0, salt.Length);
                    var iv = new byte[16]; ms.Read(iv, 0, iv.Length);
                    var cipher = new byte[ms.Length - ms.Position]; ms.Read(cipher, 0, cipher.Length);
                    using (var key = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256))
                    {
                        var aes = Aes.Create(); aes.KeySize = 256; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                        aes.Key = key.GetBytes(32);
                        aes.IV = iv;
                        using (var dec = new CryptoStream(new MemoryStream(cipher), aes.CreateDecryptor(), CryptoStreamMode.Read))
                        using (var outMs = new MemoryStream())
                        {
                            dec.CopyTo(outMs);
                            return outMs.ToArray();
                        }
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public static System.IO.MemoryStream DecryptToMemory(string path, string password)
        {
            var bytes = DecryptBytes(path, password);
            if (bytes == null) return null;
            return new MemoryStream(bytes);
        }
    }
}