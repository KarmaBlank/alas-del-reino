#nullable disable
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using Path = System.IO.Path;
namespace Worldloom.Features.Update.Data;

/// <summary>Qué salió de buscar una versión nueva.</summary>
public abstract class UpdateCheck;
public sealed class UpToDate(SemVer current, SemVer latest = null) : UpdateCheck { public readonly SemVer Current = current, Latest = latest; }
public sealed class UpdateAvailable(SemVer current, ReleaseInfo release) : UpdateCheck
{
    public readonly SemVer Current = current;
    public readonly ReleaseInfo Release = release;
}
public sealed class UpdateCheckFailed(string message) : UpdateCheck { public readonly string Message = message; }
public sealed class UpdateFailure(string message) : System.Exception(message);

public interface UpdateService
{
    SemVer CurrentVersion { get; }
    bool CanInstall { get; }
    Task<UpdateCheck> Check();
    Task<DartFile> Download(ReleaseInfo release, System.Action<long, long> onProgress = null);
    Task InstallAndExit(DartFile installer);
}

/// <summary>Busca, baja (comprobando su SHA-256) y corre el instalador publicado en GitHub.</summary>
public sealed class GitHubUpdateService(
    string currentVersion, DartUri endpoint = null, HttpClient httpClient = null, DartDuration checkTimeout = null,
    DartDuration idleTimeout = null, DartDirectory downloadDir = null, bool requireChecksum = true,
    System.Action<long> exitApp = null, System.Func<Task> beforeExit = null) : UpdateService
{
    static readonly string[] InstallerArgs = ["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/CLOSEAPPLICATIONS", "/RELAUNCH"];
    const string UserAgent = "AlasDelReino-Updater";

    readonly string _endpoint = endpoint?.ToString() ?? "https://api.github.com/repos/KarmaBlank/alas-del-reino/releases/latest";
    readonly System.TimeSpan _checkTimeout = (checkTimeout ?? new(seconds: 8)).Span, _idleTimeout = (idleTimeout ?? new(seconds: 30)).Span;
    readonly HttpClient _http = httpClient ?? new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };

    public SemVer CurrentVersion { get; } = SemVer.TryParse(currentVersion) ?? new SemVer(0, 0, 0);
    public bool CanInstall => DartPlatform.IsWindows;

    async Task<HttpResponseMessage> Get(string url, System.TimeSpan limit, bool api = false)
    {
        using var q = new HttpRequestMessage(HttpMethod.Get, url);
        q.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        if (api)
        {
            q.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
            q.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
        }
        using var c = new System.Threading.CancellationTokenSource(limit);
        return await _http.SendAsync(q, HttpCompletionOption.ResponseHeadersRead, c.Token);
    }

    public async Task<UpdateCheck> Check()
    {
        static UpdateCheckFailed No(string why) => new($"No se pudo buscar actualizaciones: {why}.");
        try
        {
            using var r = await Get(_endpoint, _checkTimeout, api: true);
            if (r.StatusCode == HttpStatusCode.NotFound) return new UpToDate(CurrentVersion);
            if (r.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests) return new UpdateCheckFailed(RateLimit(r));
            if (r.StatusCode != HttpStatusCode.OK)
                return new UpdateCheckFailed($"No se pudo buscar actualizaciones (GitHub respondió {(int)r.StatusCode}).");
            var body = await r.Content.ReadAsStringAsync().WaitAsync(_checkTimeout);
            var release = ReleaseInfo.TryFromJson(DartJson.Decode(body));
            if (release == null) return new UpdateCheckFailed("El último release publicado no trae un instalador válido.");
            return release.Version > CurrentVersion
                ? new UpdateAvailable(CurrentVersion, release)
                : new UpToDate(CurrentVersion, release.Version);
        }
        catch (System.Exception e) when (e is System.OperationCanceledException or System.TimeoutException) { return No("GitHub tardó demasiado"); }
        catch (HttpRequestException e) when (e.HttpRequestError == HttpRequestError.SecureConnectionError) { return No("conexión segura rechazada"); }
        catch (HttpRequestException) { return No("sin conexión a internet"); }
        catch (DartFormatException) { return No("respuesta inválida de GitHub"); }
    }

    static string RateLimit(HttpResponseMessage r)
    {
        if (!r.Headers.TryGetValues("x-ratelimit-reset", out var v) || !long.TryParse(string.Concat(v), out var reset))
            return "GitHub limitó las consultas; prueba de nuevo en un rato.";
        return $"GitHub limitó las consultas; prueba de nuevo después de las {System.DateTimeOffset.FromUnixTimeSeconds(reset).ToLocalTime():HH:mm}.";
    }

    public async Task<DartFile> Download(ReleaseInfo release, System.Action<long, long> onProgress = null)
    {
        var asset = release.Installer;
        if (asset.Name.AsSpan().ContainsAny("\\/:") || asset.Name.StartsWith('.')) throw new UpdateFailure("Nombre de instalador inválido.");
        var dir = downloadDir?.Path ?? Path.Combine(Path.GetTempPath(), "AlasDelReino-update");
        Directory.CreateDirectory(dir);
        var target = Path.Combine(dir, asset.Name);
        var part = target + ".part";
        try
        {
            var expected = await ExpectedHash(release);
            var actual = await Fetch(asset, part, onProgress);
            if (expected != null && actual != expected)
                throw new UpdateFailure("El instalador descargado no coincide con su SHA-256; se descartó.");
            File.Move(part, target, overwrite: true);
            return new DartFile(target);
        }
        catch (System.Exception e)
        {
            try { File.Delete(part); } catch (IOException) { }
            throw e switch
            {
                UpdateFailure => e,
                System.OperationCanceledException or System.TimeoutException => new UpdateFailure("La descarga se cortó (sin datos por un rato)."),
                HttpRequestException or HttpIOException => new UpdateFailure("Se perdió la conexión durante la descarga."),
                IOException => new UpdateFailure($"No se pudo guardar el instalador: {e.Message}."),
                _ => e,
            };
        }
    }

    async Task<string> ExpectedHash(ReleaseInfo release)
    {
        if (release.Checksum == null)
            return requireChecksum
                ? throw new UpdateFailure("El release no trae el .sha256 del instalador; no se puede verificar la descarga.")
                : null;
        using var r = await GetOk(release.Checksum.Url);
        return Sha256Lib.ParseSha256File(await r.Content.ReadAsStringAsync().WaitAsync(_idleTimeout))
            ?? throw new UpdateFailure("El archivo .sha256 del release no sirve.");
    }

    async Task<HttpResponseMessage> GetOk(DartUri url)
    {
        var r = await Get(url.ToString(), _checkTimeout);
        if (r.StatusCode == HttpStatusCode.OK) return r;
        var status = (int)r.StatusCode;
        r.Dispose();
        throw new UpdateFailure($"GitHub respondió {status} al descargar.");
    }

    /// <summary>Baja a [part] y devuelve su SHA-256.</summary>
    async Task<string> Fetch(ReleaseAsset asset, string part, System.Action<long, long> onProgress)
    {
        using var r = await GetOk(asset.Url);
        await using var from = await r.Content.ReadAsStreamAsync();
        await using var to = File.Create(part);
        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        var chunk = new byte[1 << 16];
        var received = 0L;
        while (true)
        {
            using var idle = new System.Threading.CancellationTokenSource(_idleTimeout);
            var n = await from.ReadAsync(chunk, idle.Token);
            if (n == 0) break;
            received += n;
            if (received > asset.Size) throw new UpdateFailure("La descarga es más grande de lo esperado.");
            hash.AppendData(chunk, 0, n);
            await to.WriteAsync(chunk.AsMemory(0, n));
            onProgress?.Invoke(received, asset.Size);
        }
        if (received != asset.Size) throw new UpdateFailure($"Descarga incompleta ({received} de {asset.Size} bytes).");
        return System.Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    public async Task InstallAndExit(DartFile installer)
    {
        if (!CanInstall) throw new UpdateFailure("La actualización automática es solo para Windows.");
        if (beforeExit != null) await beforeExit();
        try
        {
            var log = Path.Combine(Path.GetDirectoryName(installer.Path)!, "install.log");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(installer.Path, [.. InstallerArgs, $"/LOG={log}"]) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            throw new UpdateFailure($"No se pudo abrir el instalador: {e.Message}.");
        }
        (exitApp ?? (code => D.Exit(code)))(0);
    }
}
