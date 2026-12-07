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
        var packageDirectory = Path.GetDirectoryName(fullExecutablePath)
            ?? throw new InvalidOperationException("The application directory could not be determined.");
        var executableHash = await ComputeSha256Async(fullExecutablePath, cancellationToken);
        var releases = await GetReleasesAsync(cancellationToken);
        var releaseAssets = new List<(GitHubRelease Release, GitHubReleaseAsset Asset, string AssetName, string Hash)>();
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
                    releaseAssets.Add((release, asset, assetName, hash));
                }
            }
        }

        if (releaseAssets.Count == 0)
        {
            throw new InvalidDataException("GitHub did not provide SHA-256 digests for any released executable.");
        }

        var matchingAsset = releaseAssets.FirstOrDefault(item =>
            string.Equals(item.Hash, executableHash, StringComparison.OrdinalIgnoreCase));
        if (matchingAsset.Asset is null)
        {
            return new ReleaseIntegrityResult(
                false,
                $"The SHA-256 of '{Path.GetFileName(fullExecutablePath)}' does not match any Windows executable " +
                "published in the official GitHub Releases.");
        }

        if (matchingAsset.AssetName.IndexOfAny(['\\', '/']) >= 0 ||
            Path.GetFileName(matchingAsset.AssetName) != matchingAsset.AssetName)
        {
            throw new InvalidDataException("GitHub returned an invalid release asset filename.");
        }

        var expectedFilePath = Path.Combine(packageDirectory, matchingAsset.AssetName);
        var actualEntries = Directory.EnumerateFileSystemEntries(packageDirectory)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => name.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var expectedEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            matchingAsset.AssetName
        };
        var missingEntries = expectedEntries
            .Where(name => !File.Exists(Path.Combine(packageDirectory, name)))
            .ToArray();
        var unexpectedEntries = actualEntries.Except(expectedEntries).OrderBy(name => name).ToArray();
        var modifiedEntries = new List<string>();

        if (File.Exists(expectedFilePath))
        {
            var packageFileHash = string.Equals(
                fullExecutablePath,
                expectedFilePath,
                StringComparison.OrdinalIgnoreCase)
                ? executableHash
                : await ComputeSha256Async(expectedFilePath, cancellationToken);

            if (!string.Equals(packageFileHash, matchingAsset.Hash, StringComparison.OrdinalIgnoreCase))
            {
                modifiedEntries.Add(matchingAsset.AssetName);
            }
        }

        if (missingEntries.Length > 0 || unexpectedEntries.Length > 0 || modifiedEntries.Count > 0)
        {
            var details = new List<string>();
            AddEntries(details, "Missing", missingEntries);
            AddEntries(details, "Modified", modifiedEntries);
            AddEntries(details, "Unexpected", unexpectedEntries);

            return new ReleaseIntegrityResult(
                false,
                $"The application folder does not match GitHub Release {matchingAsset.Release.TagName}:\n" +
                string.Join("\n", details));
        }

        if (!string.Equals(
                fullExecutablePath,
                expectedFilePath,
                StringComparison.OrdinalIgnoreCase))
        {
            return new ReleaseIntegrityResult(
                false,
                $"The official executable must keep its release filename '{matchingAsset.AssetName}'.");
        }

        return new ReleaseIntegrityResult(
            true,
            $"Verified against GitHub Release {matchingAsset.Release.TagName}.");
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

    private static void AddEntries(List<string> details, string label, IEnumerable<string> entries)
    {
        var values = entries.ToArray();
        if (values.Length > 0)
        {
            details.Add($"{label}: {string.Join(", ", values.Take(20))}" +
                        (values.Length > 20 ? $", and {values.Length - 20} more" : string.Empty));
        }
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
