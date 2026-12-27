using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Storage;
using Microsoft.Extensions.Options;

namespace KargonomiDesktop.Updates;

public sealed class UpdateOptions
{
    public const string SectionName = "Update";

    public string PublicKey { get; set; } = string.Empty;
}

public sealed class UpdateService(IHttpClientFactory clients, AppPaths paths, IRuntimeInfo runtime, IOptions<UpdateOptions> options) : IUpdateService, IDisposable
{
    public const string ClientName = "updates";
    public const string Repository = "hamzadenizyilmaz/Kargonomi-Deskop";
    public const string InstallerName = "Kargonomi-Setup.exe";
    public const string ManifestName = "update-manifest.json";
    public const string SignatureName = "update-manifest.json.sig";
    private const long MaximumInstallerBytes = 500L * 1024 * 1024;
    private const int MaximumMetadataBytes = 2 * 1024 * 1024;
    private const int MaximumRedirects = 3;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Uri LatestRelease = new($"https://api.github.com/repos/{Repository}/releases/latest");
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "github.com", "api.github.com", "objects.githubusercontent.com", "release-assets.githubusercontent.com",
    };

    private readonly SemaphoreSlim _lock = new(1, 1);
    private Manifest? _ready;

    private string InstallerPath => Path.Combine(paths.Updates, InstallerName);

    public async Task<UpdateView> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var release = await LatestAsync(cancellationToken).ConfigureAwait(false);
            if (release is null || release.Version <= Current)
                return new UpdateView { Phase = UpdatePhase.UpToDate, CanInstall = false };
            return View(release, _ready?.Version == release.Version.ToString(3) ? UpdatePhase.Ready : UpdatePhase.Available);
        }
        catch (Exception error) when (IsTransport(error))
        {
            throw new AppException(ErrorCodes.UpdateCheckFailed, error);
        }
    }

    public async Task<UpdateView> DownloadAsync(IProgress<int> progress, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var release = await LatestAsync(cancellationToken).ConfigureAwait(false);
            if (release is null || release.Version <= Current || !CanInstall(release))
                throw new AppException(ErrorCodes.UpdateVerifyFailed);

            var bytes = await ReadSmallAsync(release.Assets[ManifestName], cancellationToken).ConfigureAwait(false);
            var signature = await ReadSmallAsync(release.Assets[SignatureName], cancellationToken).ConfigureAwait(false);
            var manifest = VerifyManifest(bytes, signature, options.Value.PublicKey);
            // Eski sürüme dönülmez.
            if (manifest.Version != release.Version.ToString(3) || manifest.File != InstallerName || manifest.Size is <= 0 or > MaximumInstallerBytes)
                throw new AppException(ErrorCodes.UpdateVerifyFailed);

            await DownloadInstallerAsync(release.Assets[InstallerName], manifest, progress, cancellationToken).ConfigureAwait(false);
            _ready = manifest;
            return View(release, UpdatePhase.Ready);
        }
        catch (Exception error) when (IsTransport(error) || AtomicFile.IsIoFailure(error))
        {
            throw new AppException(ErrorCodes.UpdateDownloadFailed, error);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<string> GetVerifiedInstallerAsync(CancellationToken cancellationToken)
    {
        if (_ready is not { } manifest || !await HashMatchesAsync(InstallerPath, manifest, cancellationToken).ConfigureAwait(false))
            throw new AppException(ErrorCodes.UpdateVerifyFailed);
        return InstallerPath;
    }

    public void Dispose() => _lock.Dispose();

    internal static Manifest VerifyManifest(byte[] manifest, byte[] signature, string publicKey)
    {
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            var decoded = Convert.FromBase64String(System.Text.Encoding.ASCII.GetString(signature).Trim());
            if (key.KeySize != 256 || !key.VerifyData(manifest, decoded, HashAlgorithmName.SHA256))
                throw new AppException(ErrorCodes.UpdateVerifyFailed);
            return JsonSerializer.Deserialize<Manifest>(manifest, Json) ?? throw new AppException(ErrorCodes.UpdateVerifyFailed);
        }
        catch (Exception error) when (error is CryptographicException or FormatException or JsonException)
        {
            throw new AppException(ErrorCodes.UpdateVerifyFailed, error);
        }
    }

    private Version Current => Version.Parse(runtime.AppVersion);

    private bool CanInstall(Release release) =>
        options.Value.PublicKey.Length > 0 && release.Assets.ContainsKey(InstallerName) && release.Assets.ContainsKey(ManifestName) && release.Assets.ContainsKey(SignatureName);

    private UpdateView View(Release release, UpdatePhase phase) => new()
    {
        Phase = phase,
        NextVersion = release.Version.ToString(3),
        Notes = release.Notes,
        ReleaseUrl = $"https://github.com/{Repository}/releases/tag/{Uri.EscapeDataString(release.Tag)}",
        CanInstall = CanInstall(release),
    };

    private async Task<Release?> LatestAsync(CancellationToken cancellationToken)
    {
        using var response = await SendAsync(LatestRelease, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        var body = await ReadLimitedAsync(response, cancellationToken).ConfigureAwait(false);
        var release = JsonSerializer.Deserialize<GitHubRelease>(body, Json) ?? throw new JsonException();
        if (release.Draft || release.Prerelease || release.TagName is null || !Version.TryParse(release.TagName.TrimStart('v', 'V'), out var version) || version.Build < 0)
            return null;
        var assets = (release.Assets ?? []).Where(asset => asset is { Name: not null, BrowserDownloadUrl: not null })
            .GroupBy(asset => asset.Name!, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().BrowserDownloadUrl!, StringComparer.Ordinal);
        var notes = release.Body is { Length: > 4000 } text ? text[..4000] : release.Body;
        return new Release(new Version(version.Major, version.Minor, version.Build), release.TagName, notes, assets);
    }

    private async Task DownloadInstallerAsync(Uri url, Manifest manifest, IProgress<int> progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(paths.Updates);
        var partial = InstallerPath + ".part";
        try
        {
            using (var response = await SendAsync(url, cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                await using var target = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None);
                var buffer = new byte[128 * 1024];
                long total = 0;
                var reported = -1;
                int read;
                while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    total += read;
                    if (total > manifest.Size)
                        throw new AppException(ErrorCodes.UpdateVerifyFailed);
                    await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    var percent = (int)(total * 100 / manifest.Size);
                    if (percent != reported)
                        progress.Report(reported = percent);
                }
            }

            if (!await HashMatchesAsync(partial, manifest, cancellationToken).ConfigureAwait(false))
                throw new AppException(ErrorCodes.UpdateVerifyFailed);
            File.Move(partial, InstallerPath, overwrite: true);
        }
        finally
        {
            File.Delete(partial);
        }
    }

    private static async Task<bool> HashMatchesAsync(string path, Manifest manifest, CancellationToken cancellationToken)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != manifest.Size)
            return false;
        await using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false));
        return hash.Equals(manifest.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<byte[]> ReadSmallAsync(Uri url, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(url, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await ReadLimitedAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<byte[]> ReadLimitedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await response.Content.LoadIntoBufferAsync(MaximumMetadataBytes, cancellationToken).ConfigureAwait(false);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> SendAsync(Uri url, CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(ClientName);
        for (var step = 0; ; step++)
        {
            if (url.Scheme != Uri.UriSchemeHttps || !url.IsDefaultPort || url.UserInfo.Length > 0 || !AllowedHosts.Contains(url.IdnHost))
                throw new AppException(ErrorCodes.UpdateVerifyFailed);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd($"Kargonomi-Desktop/{runtime.AppVersion}");
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if ((int)response.StatusCode is < 300 or >= 400 || response.Headers.Location is not { } location)
                return response;
            response.Dispose();
            if (step >= MaximumRedirects)
                throw new AppException(ErrorCodes.UpdateVerifyFailed);
            url = new Uri(url, location);
        }
    }

    private static bool IsTransport(Exception error) => error is HttpRequestException or JsonException;

    internal sealed record Manifest(string Version, string File, long Size, string Sha256);

    private sealed record Release(Version Version, string Tag, string? Notes, IReadOnlyDictionary<string, Uri> Assets);

    private sealed record GitHubRelease(
        [property: System.Text.Json.Serialization.JsonPropertyName("tag_name")] string? TagName,
        bool Draft,
        bool Prerelease,
        string? Body,
        GitHubAsset[]? Assets);

    private sealed record GitHubAsset(
        string? Name,
        [property: System.Text.Json.Serialization.JsonPropertyName("browser_download_url")] Uri? BrowserDownloadUrl);
}
