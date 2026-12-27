using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DotAndGame.Server;

internal static class ServerCertificate
{
    public static X509Certificate2 Create()
    {
        using var key = RSA.Create(2048);
        var req = new CertificateRequest("CN=DotAndGame", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var temp = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(7));
        // Для Schannel в Windows загружаем ключ в контексте текущего пользователя.
        var pfx = temp.Export(X509ContentType.Pfx);
        try
        {
            return X509CertificateLoader.LoadPkcs12(pfx, null, X509KeyStorageFlags.UserKeySet);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(pfx);
        }
    }
}
