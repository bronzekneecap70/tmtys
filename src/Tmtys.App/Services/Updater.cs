using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using Tmtys.Core;

namespace Tmtys.App.Services;

/// <summary>A message for the user when the program cannot update itself. Nothing was changed.</summary>
public sealed class UpdateException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Check for updates: only after a click, and only while Online. It asks the public GitHub release page for the
/// newest version (nothing about the user is sent). Update now: download, SHA-256 check, swap the .exe,
/// start the new version, and this version closes (family rule: the old version closes by itself).
/// </summary>
public static class Updater
{
    private const string OldSuffix = ".old";
    private const string TempSuffix = ".update";

    /// <summary>"owner/repo" of the public release repo (set in the project file).</summary>
    public static string Repo => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == "ReleaseRepo")?.Value ?? "";

    public static string ReleasesPage => $"https://github.com/{Repo}/releases/latest";

    /// <summary>The newest release, or null when there is none yet.</summary>
    public static async Task<Release?> CheckAsync()
    {
        if (!Network.Online) throw new UpdateException("You are Offline. Go Online to check for updates.");
        using var http = Client(TimeSpan.FromSeconds(20));
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        try
        {
            using var answer = await http.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
            if (answer.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            if (!answer.IsSuccessStatusCode) throw new UpdateException($"GitHub did not answer ({(int)answer.StatusCode}). Try again later.");
            return Release.FromGitHubJson(await answer.Content.ReadAsStringAsync());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new UpdateException("I could not reach GitHub. Check your internet connection.", ex);
        }
        catch (InvalidDataException ex)
        {
            throw new UpdateException("The release page has no usable download. Try again later, or use the download page.", ex);
        }
    }

    public static bool IsNewer(Release release) => Release.IsNewer(release.Version, MainWindow.VersionString);

    public static void OpenReleasesPage() => Process.Start(new ProcessStartInfo(ReleasesPage) { UseShellExecute = true });

    /// <summary>Downloads, checks and swaps the exe, then starts the new version. The caller closes this version.</summary>
    public static async Task InstallAsync(Release release, IProgress<double>? progress)
    {
        var exe = Environment.ProcessPath ?? throw new UpdateException("I cannot find my own file, so I cannot replace it.");
        var dir = Path.GetDirectoryName(exe)!;
        if (release.Sha256 == null)
            throw new UpdateException("This release has no checksum, so I cannot check the download. I never install a file I cannot check.");
        if (!CanWrite(dir))
            throw new UpdateException($"Windows protects this folder. Move the program to your Desktop or Documents and try again, or use the download page.");

        var temp = exe + TempSuffix;
        try
        {
            using var http = Client(TimeSpan.FromMinutes(15));
            using var answer = await http.GetAsync(release.ExeUrl, HttpCompletionOption.ResponseHeadersRead);
            if (!answer.IsSuccessStatusCode) throw new UpdateException("The download is not there. Try again later, or use the download page.");
            var total = answer.Content.Headers.ContentLength ?? release.Size;
            await using (var input = await answer.Content.ReadAsStreamAsync())
            await using (var output = File.Create(temp))
            using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                var buffer = new byte[81920];
                long done = 0;
                int read;
                while ((read = await input.ReadAsync(buffer)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read));
                    sha.AppendData(buffer, 0, read);
                    done += read;
                    if (total is > 0) progress?.Report(Math.Min(1.0, done / (double)total.Value));
                }
                if (Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant() != release.Sha256)
                {
                    output.Close();
                    TryDelete(temp);
                    throw new UpdateException("The download did not pass the check (wrong checksum). I deleted it and changed nothing.");
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new UpdateException("I could not download the new version. Check your internet connection and try again.", ex);
        }

        // Windows does not let a running program overwrite itself, but it can rename it.
        var old = exe + OldSuffix;
        try
        {
            TryDelete(old);
            File.Move(exe, old);
            try { File.Move(temp, exe); }
            catch { File.Move(old, exe); throw; }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new UpdateException("I could not replace my file. Try again, or use the download page.", ex);
        }
        Log.Info("Update installed: " + release.Version);
        // The new version waits until this one is gone (single-instance check), then opens.
        Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = dir, Arguments = "--after-update " + Environment.ProcessId });
    }

    /// <summary>After an update: wait for the old version to close, then remove its file.</summary>
    public static void WaitForOldVersion(string[] args)
    {
        var i = Array.IndexOf(args, "--after-update");
        if (i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out var pid)) return;
        try { using var old = Process.GetProcessById(pid); old.WaitForExit(15000); }
        catch (ArgumentException) { } // already gone
        catch (InvalidOperationException) { }
        if (Environment.ProcessPath is { } exe) TryDelete(exe + OldSuffix);
        Log.Info("Started after an update");
    }

    private static HttpClient Client(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("TakeMeToYourSpeaker/" + MainWindow.VersionString);
        return http;
    }

    private static bool CanWrite(string dir)
    {
        try
        {
            using (File.Create(Path.Combine(dir, ".tmtys-write-test"), 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
