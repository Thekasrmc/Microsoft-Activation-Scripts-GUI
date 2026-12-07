using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MySystemGui;
using MySystemGui.Services;

namespace ReleaseIntegrity.Tests;

[TestClass]
public sealed class ReleaseIntegrityVerifierTests
{
    private const string ExecutableName = "MAS_GUI.exe";
    private static readonly byte[] OfficialExecutable = [0x4D, 0x5A, 0x01, 0x02];
    private string _packageDirectory = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _packageDirectory = Directory.CreateTempSubdirectory("mas-gui-integrity-").FullName;
    }

    [TestCleanup]
    public void Cleanup()
    {
        Directory.Delete(_packageDirectory, recursive: true);
    }

    [TestMethod]
    public async Task VerifiesExecutableAlongsideOtherDownloads()
    {
        var executablePath = await WriteExecutableAsync(ExecutableName, OfficialExecutable);
        await File.WriteAllTextAsync(Path.Combine(_packageDirectory, "desktop.ini"), "folder settings");
        await File.WriteAllTextAsync(Path.Combine(_packageDirectory, "doc.pdf"), "user document");
        Directory.CreateDirectory(Path.Combine(_packageDirectory, "Other files"));
        using var client = CreateClient(CreateReleaseJson(ExecutableName, OfficialExecutable));

        var result = await new ReleaseIntegrityVerifier(client).VerifyAsync(executablePath);

        Assert.IsTrue(result.IsVerified, result.Message);
        StringAssert.Contains(result.Message, "v1.1.0");
    }

    [TestMethod]
    public async Task VerifiesOfficialExecutableWhenItsLocalFilenameDiffers()
    {
        var executablePath = await WriteExecutableAsync("downloaded-copy.exe", OfficialExecutable);
        using var client = CreateClient(CreateReleaseJson(ExecutableName, OfficialExecutable));

        var result = await new ReleaseIntegrityVerifier(client).VerifyAsync(executablePath);

        Assert.IsTrue(result.IsVerified, result.Message);
    }

    [TestMethod]
    public async Task RejectsExecutableThatDoesNotMatchAnyReleaseDigest()
    {
        var modifiedExecutable = new byte[] { 0x4D, 0x5A, 0x03, 0x04 };
        var executablePath = await WriteExecutableAsync(ExecutableName, modifiedExecutable);
        using var client = CreateClient(CreateReleaseJson(ExecutableName, OfficialExecutable));

        var result = await new ReleaseIntegrityVerifier(client).VerifyAsync(executablePath);

        Assert.IsFalse(result.IsVerified);
        StringAssert.Contains(result.Message, "does not match");
    }

    [TestMethod]
    public async Task PropagatesGitHubUnavailableSoStartupCanFailClosed()
    {
        var executablePath = await WriteExecutableAsync(ExecutableName, OfficialExecutable);
        using var client = new HttpClient(new UnavailableHandler());

        await Assert.ThrowsExactlyAsync<HttpRequestException>(
            () => new ReleaseIntegrityVerifier(client).VerifyAsync(executablePath));
    }

    [STATestMethod]
    public void MainWindowLoadsResourcesFromPublishedAssemblyName()
    {
        var app = new App();
        var window = new MainWindow();

        Assert.AreEqual("MAS_GUI", typeof(App).Assembly.GetName().Name);
        window.Close();
        app.Shutdown();
    }

    private async Task<string> WriteExecutableAsync(string name, byte[] bytes)
    {
        var executablePath = Path.Combine(_packageDirectory, name);
        await File.WriteAllBytesAsync(executablePath, bytes);
        return executablePath;
    }

    private static HttpClient CreateClient(string releaseJson) =>
        new(new ReleaseResponseHandler(releaseJson));

    private static string CreateReleaseJson(string assetName, byte[] executableBytes)
    {
        var hash = Convert.ToHexString(SHA256.HashData(executableBytes)).ToLowerInvariant();
        return JsonSerializer.Serialize(new[]
        {
            new
            {
                tag_name = "v1.1.0",
                draft = false,
                assets = new[]
                {
                    new
                    {
                        name = assetName,
                        digest = $"sha256:{hash}"
                    }
                }
            }
        });
    }

    private sealed class ReleaseResponseHandler(string releaseJson) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.IsNotNull(request.RequestUri);
            Assert.AreEqual("https", request.RequestUri.Scheme);
            Assert.AreEqual("api.github.com", request.RequestUri.Host);
            Assert.AreEqual(
                "/repos/Thekasrmc/Microsoft-Activation-Scripts-GUI/releases",
                request.RequestUri.AbsolutePath);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(releaseJson, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class UnavailableHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            throw new HttpRequestException("GitHub is unavailable.");
    }
}
