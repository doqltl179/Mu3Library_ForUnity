using System;
using System.Collections.Generic;

namespace Mu3Library.Editor.Utility
{
    /// <summary>
    /// The names a release of a Mu3Library package goes by. The part of the package name after
    /// <see cref="PackageNamePrefix"/> gives both the folder in the repository and the tag:
    /// <c>game.watermelon</c> is in <c>packages/game/watermelon</c>, and its releases are tagged
    /// <c>game/watermelon/vX.Y.Z</c>.
    /// </summary>
    internal static class PackageRelease
    {
        internal const string PackageNamePrefix = "com.github.doqltl179.mu3library.";



        /// <summary>
        /// Reads the version out of a release tag of the package. A branch, a commit, or a tag of
        /// another package is not one.
        /// </summary>
        internal static bool TryGetVersion(string packageName, string revision, out Version version)
        {
            version = null;

            string tagPrefix = $"{GetPath(packageName)}/v";
            return revision != null
                && revision.StartsWith(tagPrefix, StringComparison.Ordinal)
                && Version.TryParse(revision.Substring(tagPrefix.Length), out version);
        }

        /// <summary>
        /// The tag of the package's newest release after <paramref name="installedTag"/>, or null when there is none.
        /// </summary>
        internal static string FindNewerTag(string packageName, string installedTag, IEnumerable<string> tags)
        {
            if (!TryGetVersion(packageName, installedTag, out Version newest))
            {
                return null;
            }

            string newestTag = null;
            foreach (string tag in tags)
            {
                if (TryGetVersion(packageName, tag, out Version version) && version > newest)
                {
                    newest = version;
                    newestTag = tag;
                }
            }

            return newestTag;
        }

        /// <summary>
        /// The repository a Git URL installs from: the URL without its <c>?path=</c> and <c>#revision</c>.
        /// </summary>
        internal static string GetRepositoryUrl(string installUrl)
        {
            int end = installUrl.IndexOfAny(new[] { '?', '#' });
            return end < 0 ? installUrl : installUrl.Substring(0, end);
        }

        /// <summary>
        /// The Git URL that installs a release. It names the folder anew instead of keeping the
        /// installed one, since releases before Base 0.29.0 had their packages in other folders.
        /// </summary>
        internal static string GetInstallUrl(string packageName, string repositoryUrl, string tag)
        {
            return $"{repositoryUrl}?path=packages/{GetPath(packageName)}#{tag}";
        }

        /// <summary>
        /// The tag names in the output of <c>git ls-remote --tags --refs</c>, which has a line
        /// <c>hash, tab, refs/tags/name</c> for each tag.
        /// </summary>
        internal static List<string> ParseTags(string lsRemoteOutput)
        {
            const string refPrefix = "refs/tags/";

            List<string> tags = new List<string>();
            foreach (string line in lsRemoteOutput.Split('\n'))
            {
                int start = line.IndexOf(refPrefix, StringComparison.Ordinal);
                if (start >= 0)
                {
                    tags.Add(line.Substring(start + refPrefix.Length).Trim());
                }
            }

            return tags;
        }

        private static string GetPath(string packageName)
        {
            return packageName.Substring(PackageNamePrefix.Length).Replace('.', '/');
        }
    }
}
