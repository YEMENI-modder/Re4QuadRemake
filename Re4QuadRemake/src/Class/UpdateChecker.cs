using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Checks GitHub Releases for a newer version (the tag, like V2.0.0.0, against the AssemblyVersion) and offers to install it:
    /// downloads "Re4QuadRemake.zip" of the release, extracts it and lets UpdateFiles put it in place.
    /// The names here, and "DLLS New" in the zip, are what version 1.0.1 expects too: do not change them.
    /// </summary>
    public static class UpdateChecker
    {
        private const string RepoOwner = "YEMENI-modder";
        private const string RepoName = "Re4QuadRemake";
        private static string ApiUrl = "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/releases/latest";
        private const string AssetFileName = "Re4QuadRemake.zip";
        private const string ZipInnerFolderName = "Re4QuadRemake";

        private static bool busy, installed; // an update is being offered or installed; the new files wait for a restart

        public static Version Current { get { return Assembly.GetExecutingAssembly().GetName().Version; } }

        /// <summary>At startup: says something only when there is a new version. No internet or no answer from GitHub is not an error here.</summary>
        public static async void CheckForUpdatesAsync(Form ownerForm)
        {
            if (busy || installed) return;
            try
            {
                ReleaseInfo release = await GetLatestReleaseInfoAsync();
                if (release != null && release.Version > Current && !busy && ownerForm.IsHandleCreated)
                    ownerForm.BeginInvoke((MethodInvoker)(() => OfferUpdate(ownerForm, release)));
            }
            catch (Exception ex) { CrashLog.Write("Update check: " + ex.Message); }
        }

        /// <summary>The button of Options: always says what it found.</summary>
        /// <param name="say">Shows the answer in the window.</param>
        /// <param name="accepted">The user wants the update: closes Options, the download goes on over the main window.</param>
        public static async Task CheckNow(Form window, Form mainForm, Action<string> say, Action accepted)
        {
            if (installed) { say(Lang.T("The update is installed. Close the program and start it again to use it.")); return; }
            if (busy) { say(Lang.T("An update is being installed now.")); return; }
            say(Lang.T("Checking for updates..."));
            ReleaseInfo release = null;
            try { release = await GetLatestReleaseInfoAsync(); }
            catch (Exception ex) { CrashLog.Write("Update check: " + ex.Message); }
            if (window.IsDisposed) return;

            if (release == null) say(Lang.T("The updates could not be checked. See if there is internet and try again."));
            else if (release.Version <= Current) say(Lang.T("You have the latest version."));
            else
            {
                say(Lang.T("There is a new version: {0}", release.Version));
                if (busy || !WantsUpdate(window, release)) return;
                accepted();
                mainForm.BeginInvoke((MethodInvoker)(async () => await PerformUpdateAsync(mainForm, release)));
            }
        }

        private class ReleaseInfo
        {
            public Version Version;
            public string TagName;
            public string DownloadUrl;
            public long SizeBytes;
        }

        private static async Task<ReleaseInfo> GetLatestReleaseInfoAsync()
        {
            using (HttpClient client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Re4QuadRemake-UpdateChecker");

                string json = await client.GetStringAsync(ApiUrl);
                JObject obj = JObject.Parse(json);
                string tag = obj["tag_name"]?.ToString();
                if (string.IsNullOrEmpty(tag)) return null;

                // strip common "v"/"V" prefix (e.g. "v1.2.0.0" -> "1.2.0.0")
                string versionText = tag.TrimStart('v', 'V');
                if (!Version.TryParse(versionText, out Version parsedVersion))
                {
                    return null;
                }

                JArray assets = obj["assets"] as JArray;
                if (assets == null) return null;

                foreach (var assetToken in assets)
                {
                    string name = assetToken["name"]?.ToString();
                    if (string.Equals(name, AssetFileName, StringComparison.OrdinalIgnoreCase))
                    {
                        string downloadUrl = assetToken["browser_download_url"]?.ToString();
                        long size = assetToken["size"]?.ToObject<long>() ?? 0;

                        if (string.IsNullOrEmpty(downloadUrl)) return null;

                        return new ReleaseInfo
                        {
                            Version = parsedVersion,
                            TagName = tag,
                            DownloadUrl = downloadUrl,
                            SizeBytes = size
                        };
                    }
                }

                // release exists but doesn't have the expected asset yet
                return null;
            }
        }

        private static bool WantsUpdate(Form window, ReleaseInfo release)
        {
            busy = true; // one question at a time
            try
            {
                using (UpdateAvailableForm dialog = new UpdateAvailableForm(Current.ToString(), release.Version.ToString(), release.SizeBytes))
                    return dialog.ShowDialog(window) == DialogResult.OK && dialog.UserChoseUpdate;
            }
            finally { busy = false; }
        }

        private static async void OfferUpdate(Form ownerForm, ReleaseInfo release)
        {
            if (!busy && WantsUpdate(ownerForm, release)) await PerformUpdateAsync(ownerForm, release);
        }

        private static async Task PerformUpdateAsync(Form ownerForm, ReleaseInfo release)
        {
            if (busy || installed) return;
            busy = true;
            UpdateProgressForm progressForm = new UpdateProgressForm();
            if (ownerForm != null && ownerForm.IsHandleCreated)
            {
                ownerForm.BeginInvoke((MethodInvoker)(() => progressForm.Show(ownerForm)));
            }
            else
            {
                progressForm.Show();
            }

            string tempZipPath = null;
            string tempExtractDir = null;

            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                string exeDir = Path.GetDirectoryName(exePath);
                string exeFileName = Path.GetFileName(exePath);

                tempZipPath = Path.Combine(Path.GetTempPath(), "Re4QuadRemake_Update_" + Guid.NewGuid().ToString("N") + ".zip");
                tempExtractDir = Path.Combine(Path.GetTempPath(), "Re4QuadRemake_Update_" + Guid.NewGuid().ToString("N"));

                // 1) download the zip
                progressForm.SetStatus(Lang.T("Downloading update..."));
                await DownloadFileAsync(release.DownloadUrl, tempZipPath, progressForm);

                // 2) extract it
                progressForm.SetStatus(Lang.T("Extracting update..."));
                progressForm.SetProgress(0);
                Directory.CreateDirectory(tempExtractDir);
                ZipFile.ExtractToDirectory(tempZipPath, tempExtractDir);

                // the zip is expected to contain a single top-level folder, e.g. "Re4QuadRemake\..."
                string sourceRoot = Path.Combine(tempExtractDir, ZipInnerFolderName);
                if (!Directory.Exists(sourceRoot))
                {
                    // fall back to the extraction root itself, in case the zip has no wrapper folder
                    sourceRoot = tempExtractDir;
                }

                // 3) put it in place: the DLLs wait in "DLLS New" for the next start, see UpdateFiles
                progressForm.SetStatus(Lang.T("Installing update..."));
                await Task.Run(() => UpdateFiles.Install(sourceRoot, exeDir, exeFileName));
                installed = true;

                progressForm.Close();

                if (MessageBox.Show(Lang.T("The update is installed. The program has to start again to use it. Restart now?"), Lang.T("Update Ready"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes && ownerForm != null)
                {
                    Program.RestartAfterExit = true;
                    ownerForm.Close(); // asks about unsaved work first
                    if (!ownerForm.IsDisposed) Program.RestartAfterExit = false;
                }
            }
            catch (Exception ex)
            {
                progressForm.Close();
                MessageBox.Show(
                    Lang.T("The update could not be completed:") + "\n\n" + ex.Message,
                    Lang.T("Update Failed"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                busy = false;
                TryDelete(tempZipPath);
                TryDeleteDirectory(tempExtractDir);
            }
        }

        private static async Task DownloadFileAsync(string url, string destinationPath, UpdateProgressForm progressForm)
        {
            using (HttpClient client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromMinutes(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Re4QuadRemake-UpdateChecker");

                using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();

                    long? totalBytes = response.Content.Headers.ContentLength;

                    using (Stream httpStream = await response.Content.ReadAsStreamAsync())
                    using (FileStream fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buffer = new byte[81920];
                        long totalRead = 0;
                        int bytesRead;

                        while ((bytesRead = await httpStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await fileStream.WriteAsync(buffer, 0, bytesRead);
                            totalRead += bytesRead;

                            if (totalBytes.HasValue && totalBytes.Value > 0)
                            {
                                int percent = (int)((totalRead * 100) / totalBytes.Value);
                                progressForm.SetProgress(percent);
                            }
                        }
                    }
                }
            }
        }

        private static void TryDelete(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); } catch (Exception) { }
        }

        private static void TryDeleteDirectory(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) Directory.Delete(path, true); } catch (Exception) { }
        }
    }
}
