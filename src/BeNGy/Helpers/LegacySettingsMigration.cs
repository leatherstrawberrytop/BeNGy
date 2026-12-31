namespace BeNGy.Helpers;

/// <summary>
/// Carries the settings of an earlier BeNGy over to where this version keeps them.
/// </summary>
/// <remarks>
/// The unpackaged app (installer, MSI, zip) keeps MAUI Preferences in
/// %LocalAppData%\{publisher}\{package name}\Settings\preferences.dat, and the
/// MAUI build takes both names from Package.appxmanifest. So the file moved
/// with 1.1.2, from "User Name\20c5be2d-..." to "{publisher}\{publisher}.BeNGy",
/// and with 1.1.6. Without this copy, updating reset every setting. The old
/// file is copied, not moved, so going back keeps its settings.
/// </remarks>
public static class LegacySettingsMigration
{
    /// <summary>Where 1.1.1 and earlier kept the unpackaged app's preferences.</summary>
    public static string LegacyPreferencesPath(string localAppData) => Path.Combine(
        localAppData, "User Name", "20c5be2d-60ab-4973-a2d4-2e37a2c9d50c", "Settings", "preferences.dat");

    /// <summary>
    /// The preferences an earlier version left, the last saved ones if there are
    /// several; null when there are none. <paramref name="currentPath"/> doesn't count.
    /// </summary>
    public static string? FindEarlier(string localAppData, string currentPath)
    {
        if (!Directory.Exists(localAppData))
            return null;

        var current = Path.GetFullPath(currentPath);
        return Directory
            .EnumerateDirectories(localAppData, "*", new EnumerationOptions { IgnoreInaccessible = true })
            .Select(publisher => Path.Combine(
                publisher, Path.GetFileName(publisher) + ".BeNGy", "Settings", "preferences.dat"))
            .Append(LegacyPreferencesPath(localAppData))
            .Where(path => File.Exists(path)
                && !string.Equals(Path.GetFullPath(path), current, StringComparison.OrdinalIgnoreCase))
            .MaxBy(File.GetLastWriteTimeUtc);
    }

    /// <summary>
    /// Copies <paramref name="legacyPath"/> to <paramref name="currentPath"/>
    /// unless the current file already exists (settings saved by this version
    /// win) or there is nothing to copy.
    /// </summary>
    /// <returns>True when it copied the file.</returns>
    public static bool CopyIfMissing(string legacyPath, string currentPath)
    {
        if (File.Exists(currentPath) || !File.Exists(legacyPath))
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(currentPath)!);
        File.Copy(legacyPath, currentPath, overwrite: false);
        return true;
    }
}
