using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MySystemGui.Services;

public sealed class ReleaseIntegrityVerifier
{
    private const string ReleasesEndpoint =
        "https://api.github.com/repos/Thekasrmc/Microsoft-Activation-Scripts-GUI/releases";
    private const int PageSize = 100;
    private const int MaximumReleasePages = 10;
    private static readonly HttpClient SharedHttpClient = CreateHttpClient();
    private readonly HttpClient _httpClient;

    public ReleaseIntegrityVerifier(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? SharedHttpClient;
    }

    public async Task<ReleaseIntegrityResult> VerifyAsync(
        string executablePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        var fullExecutablePath = Path.GetFullPath(executablePath);
        var executableHash = await ComputeSha256Async(fullExecutablePath, cancellationToken);
        var releases = await GetReleasesAsync(cancellationToken);
        var releaseAssets = new List<(GitHubRelease Release, string Hash)>();
        foreach (var release in releases.Where(release => !release.Draft))
        {
            foreach (var asset in release.Assets ?? [])
            {
                if (asset is null)
                {
                    throw new JsonException("GitHub returned an empty release asset.");
                }

                var assetName = asset.Name
                    ?? throw new JsonException("GitHub returned a release asset without a filename.");
                if (!assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var hash = TryParseSha256(asset.Digest);
                if (hash is not null)
                {
                    releaseAssets.Add((release, hash));
                }
            }
        }

        if (releaseAssets.Count == 0)
        {
            throw new InvalidDataException("GitHub did not provide SHA-256 digests for any released executable.");
        }

        var matchingRelease = releaseAssets.FirstOrDefault(item =>
            string.Equals(item.Hash, executableHash, StringComparison.OrdinalIgnoreCase));
        if (matchingRelease.Release is null)
        {
            return new ReleaseIntegrityResult(
                false,
                $"The SHA-256 of '{Path.GetFileName(fullExecutablePath)}' does not match any Windows executable " +
                "published in the official GitHub Releases.");
        }

        return new ReleaseIntegrityResult(
            true,
            $"Verified against GitHub Release {matchingRelease.Release.TagName}.");
    }

    private async Task<List<GitHubRelease>> GetReleasesAsync(CancellationToken cancellationToken)
    {
        var releases = new List<GitHubRelease>();

        for (var page = 1; page <= MaximumReleasePages; page++)
        {
            var requestUri = $"{ReleasesEndpoint}?per_page={PageSize}&page={page}";
            using var response = await _httpClient.GetAsync(
                requestUri,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var pageReleases = await JsonSerializer.DeserializeAsync<List<GitHubRelease?>>(
                stream,
                cancellationToken: cancellationToken);
            if (pageReleases is null)
            {
                throw new JsonException("GitHub returned an empty release list.");
            }

            foreach (var release in pageReleases)
            {
                if (release is null ||
                    string.IsNullOrWhiteSpace(release.TagName) ||
                    release.Assets?.Any(asset => asset is null) == true)
                {
                    throw new JsonException("GitHub returned invalid release metadata.");
                }

                if (release.Assets?.Any(asset => string.IsNullOrWhiteSpace(asset!.Name)) == true)
                {
                    throw new JsonException("GitHub returned a release asset without a filename.");
                }

                releases.Add(release);
            }
            if (pageReleases.Count < PageSize)
            {
                return releases;
            }
        }

        throw new InvalidDataException("Too many GitHub releases were returned to verify safely.");
    }

    private static async Task<string> ComputeSha256Async(
        string filePath,
        CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            useAsync: true);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
    }

    private static string? TryParseSha256(string? digest)
    {
        const string prefix = "sha256:";
        if (digest is null || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var hash = digest[prefix.Length..];
        return hash.Length == 64 && hash.All(Uri.IsHexDigit)
            ? hash
            : null;
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MAS-GUI", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue { NoCache = true };
        return client;
    }

    private sealed class GitHubRelease
    {
        [JsonPropertyName("tag_name")]
        public string TagName { get; set; } = string.Empty;

        [JsonPropertyName("draft")]
        public bool Draft { get; set; }

        [JsonPropertyName("assets")]
        public List<GitHubReleaseAsset?>? Assets { get; set; }
    }

    private sealed class GitHubReleaseAsset
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("digest")]
        public string? Digest { get; set; }
    }
}

public sealed record ReleaseIntegrityResult(bool IsVerified, string Message);
