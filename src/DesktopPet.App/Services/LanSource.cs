using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace DesktopPet.App.Services;

internal sealed class LanSource(string modulus) : IUpdateSource
{
    public const string Site = "http://10.0.111.118:8080";
    private static readonly HttpClient Http = new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 4 * 1024 * 1024 };

    public async Task<VelopackAssetFeed> GetReleaseFeed(IVelopackLogger logger, string? appId,
        string channel, Guid? stagingId, VelopackAsset? latestLocalRelease)
    {
        var signed = await Http.GetByteArrayAsync(Site + "/updates/feed.signed");
        using var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(modulus), Exponent = [1, 0, 1] });
        var size = rsa.KeySize / 8;
        if (signed.Length <= size || !rsa.VerifyData(signed.AsSpan(size), signed.AsSpan(0, size),
                HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
            throw new InvalidDataException("Invalid DesktopPet update signature.");
        return VelopackAssetFeed.FromJson(Encoding.UTF8.GetString(signed, size, signed.Length - size));
    }

    public async Task DownloadReleaseEntry(IVelopackLogger logger, VelopackAsset entry, string localFile,
        Action<int> progress, CancellationToken cancelToken)
    {
        await new SimpleWebSource(Site + "/updates/").DownloadReleaseEntry(logger, entry, localFile, progress, cancelToken);
        await using var file = File.OpenRead(localFile);
        var digest = await SHA256.HashDataAsync(file, cancelToken);
        if (!Convert.ToHexString(digest).Equals(entry.SHA256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Invalid DesktopPet package.");
    }
}
