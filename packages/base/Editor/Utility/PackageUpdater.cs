using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using Debug = UnityEngine.Debug;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Mu3Library.Editor.Utility
{
    /// <summary>
    /// Updates the Mu3Library packages a project installed through Git URLs. A package installed at a
    /// release tag goes to its newest release, and one installed at a branch to the newest commit there.
    /// </summary>
    public static class PackageUpdater
    {
        private const int GitTimeoutMilliseconds = 30000;

        private static bool _isUpdating = false;



        [MenuItem("Mu3Library/Update Package/All")]
        private static void UpdateAllPackages() => BeginUpdate(null);

        [MenuItem("Mu3Library/Update Package/Base")]
        private static void UpdateBasePackage() => BeginUpdate("base");

        [MenuItem("Mu3Library/Update Package/Notifications")]
        private static void UpdateNotificationsPackage() => BeginUpdate("notifications");

        [MenuItem("Mu3Library/Update Package/InputSystem")]
        private static void UpdateInputSystemPackage() => BeginUpdate("inputsystem");

        [MenuItem("Mu3Library/Update Package/Localization")]
        private static void UpdateLocalizationPackage() => BeginUpdate("localization");

        [MenuItem("Mu3Library/Update Package/Addressables")]
        private static void UpdateAddressablesPackage() => BeginUpdate("addressables");

        [MenuItem("Mu3Library/Update Package/DI")]
        private static void UpdateDIPackage() => BeginUpdate("di");

        [MenuItem("Mu3Library/Update Package/Steam")]
        private static void UpdateSteamPackage() => BeginUpdate("steam");

        [MenuItem("Mu3Library/Update Package/URP")]
        private static void UpdateURPPackage() => BeginUpdate("urp");

        [MenuItem("Mu3Library/Update Package/WatermelonGame")]
        private static void UpdateWatermelonGamePackage() => BeginUpdate("game.watermelon");

        /// <param name="packageNameSuffix"> The package name after <see cref="PackageRelease.PackageNamePrefix"/>, or null for every package </param>
        private static async void BeginUpdate(string packageNameSuffix)
        {
            if (_isUpdating)
            {
                Debug.LogWarning("Package updating now...");
                return;
            }

            _isUpdating = true;

            try
            {
                List<PackageInfo> packages = PackageInfo.GetAllRegisteredPackages()
                    .Where(t => packageNameSuffix == null
                        ? t.name.StartsWith(PackageRelease.PackageNamePrefix, StringComparison.Ordinal)
                        : t.name == PackageRelease.PackageNamePrefix + packageNameSuffix)
                    .ToList();

                if (packages.Count == 0)
                {
                    Debug.LogError($"Package not found. {PackageRelease.PackageNamePrefix}{packageNameSuffix} is not installed.");
                    return;
                }

                await UpdateAsync(packages);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Package update failed. {exception.Message}");
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private static async Task UpdateAsync(List<PackageInfo> packages)
        {
            Dictionary<string, List<string>> tagsByRepository = new Dictionary<string, List<string>>();
            List<PackageInfo> targets = new List<PackageInfo>();
            List<string> installUrls = new List<string>();

            foreach (PackageInfo package in packages)
            {
                if (package.source != PackageSource.Git)
                {
                    Debug.Log($"Package not updated. {package.name} is installed from {package.source}, not from a Git URL.");
                    continue;
                }

                // The packageId is "name@url".
                string installUrl = package.packageId.Substring(package.name.Length + 1);

                if (PackageRelease.TryGetVersion(package.name, package.git.revision, out _))
                {
                    string repositoryUrl = PackageRelease.GetRepositoryUrl(installUrl);
                    if (!tagsByRepository.TryGetValue(repositoryUrl, out List<string> tags))
                    {
                        tags = await Task.Run(() => ReadTags(repositoryUrl));
                        tagsByRepository.Add(repositoryUrl, tags);
                    }

                    string newerTag = PackageRelease.FindNewerTag(package.name, package.git.revision, tags);
                    if (newerTag == null)
                    {
                        Debug.Log($"Package is up to date. {package.git.revision} is the latest release of {package.name}.");
                        continue;
                    }

                    installUrl = PackageRelease.GetInstallUrl(package.name, repositoryUrl, newerTag);
                }

                targets.Add(package);
                installUrls.Add(installUrl);
            }

            if (targets.Count == 0)
            {
                return;
            }

            Debug.Log($"Package update started. {string.Join(", ", targets.Select(t => t.name))}");

            // One request for all of them: the new code reloads the domain, which would drop any request
            // still to be made, and packages that need each other's new version change together.
            AddAndRemoveRequest request = Client.AddAndRemove(installUrls.ToArray());
            while (!request.IsCompleted)
            {
                await Task.Yield();
            }

            if (request.Status != StatusCode.Success)
            {
                Debug.LogError($"Package update failed. {request.Error.message}");
                return;
            }

            foreach (PackageInfo before in targets)
            {
                PackageInfo after = request.Result.First(t => t.name == before.name);
                if (after.git.hash == before.git.hash)
                {
                    Debug.Log($"Package not updated. {before.name} has no newer commit at '{before.git.revision}'.");
                }
                else
                {
                    Debug.Log($"Package update completed. {before.name} {before.version} ({before.git.revision}) -> {after.version} ({after.git.revision})");
                }
            }
        }

        private static List<string> ReadTags(string repositoryUrl)
        {
            // Package Manager's prefix, such as git+ssh://, is not part of the URL that Git takes.
            const string packageManagerPrefix = "git+";
            string gitUrl = repositoryUrl.StartsWith(packageManagerPrefix, StringComparison.Ordinal)
                ? repositoryUrl.Substring(packageManagerPrefix.Length)
                : repositoryUrl;

            ProcessStartInfo startInfo = new ProcessStartInfo("git")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add("ls-remote");
            startInfo.ArgumentList.Add("--tags");
            startInfo.ArgumentList.Add("--refs");
            startInfo.ArgumentList.Add(gitUrl);
            // Fail instead of waiting for a password nobody can type.
            startInfo.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";

            using (Process process = Process.Start(startInfo))
            {
                Task<string> output = process.StandardOutput.ReadToEndAsync();
                Task<string> error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(GitTimeoutMilliseconds))
                {
                    process.Kill();
                    throw new TimeoutException($"Git did not list the release tags of {gitUrl} in time.");
                }

                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"Git could not list the release tags. {error.Result.Trim()}");
                }

                return PackageRelease.ParseTags(output.Result);
            }
        }
    }
}
