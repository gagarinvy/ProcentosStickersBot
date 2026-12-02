namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using System.Security.Cryptography.X509Certificates;
using ProcentosStickersBot.UseCases.Infrastructure.Http;
using Serilog;

public static class MoexHttpClientFactory
{
    // Сертификат iss.moex.com выдан корнем Минцифры, которого нет в системных хранилищах
    private const string TrustedRootResource = "russian_trusted_root_ca.pem";

    public static HttpClient Create(
        HttpClientConfiguration configuration,
        ILogger logger)
    {
        using var stream = typeof(MoexHttpClientFactory).Assembly.GetManifestResourceStream(TrustedRootResource).FailIfNull();
        using var pem = new MemoryStream();
        stream.CopyTo(pem);

        return HttpClientFactory.CreateTrustingRoot(
            configuration: configuration,
            trustedRoot: X509CertificateLoader.LoadCertificate(pem.ToArray()),
            logger: logger);
    }
}
