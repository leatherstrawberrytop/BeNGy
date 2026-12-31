using BeNGy.Helpers;

namespace BeNGy.Tests;

/// <summary>
/// LegacySettingsMigration: 1.1.1's preferences file follows the user to
/// 1.1.2's location, once, without overwriting newer settings.
/// </summary>
public sealed class LegacySettingsMigrationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "bengy-migration-" + Guid.NewGuid().ToString("N"));
    private string Legacy => Path.Combine(_root, "User Name", "app", "Settings", "preferences.dat");
    private string Current => Path.Combine(_root, "leatherstrawberrytop", "leatherstrawberrytop.BeNGy", "Settings", "preferences.dat");

    private const string LegacyJson = """{"":{"default_prefix":"bugfix","start_minimized":"False"}}""";

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    [Fact]
    public void CopiesTheLegacyFile_WhenThereIsNoCurrentOne()
    {
        Write(Legacy, LegacyJson);

        Assert.True(LegacySettingsMigration.CopyIfMissing(Legacy, Current));
        Assert.Equal(LegacyJson, File.ReadAllText(Current));
        Assert.True(File.Exists(Legacy), "The legacy file stays, for going back to 1.1.1.");
    }

    [Fact]
    public void KeepsTheCurrentFile_WhenBothExist()
    {
        Write(Legacy, LegacyJson);
        Write(Current, "{}");

        Assert.False(LegacySettingsMigration.CopyIfMissing(Legacy, Current));
        Assert.Equal("{}", File.ReadAllText(Current));
    }

    [Fact]
    public void DoesNothing_WithoutALegacyFile()
    {
        Assert.False(LegacySettingsMigration.CopyIfMissing(Legacy, Current));
        Assert.False(File.Exists(Current));
    }

    [Fact]
    public void FindsTheSettings_InAnotherPublishersFolder()
    {
        var earlier = Path.Combine(_root, "Someone", "Someone.BeNGy", "Settings", "preferences.dat");
        Write(earlier, LegacyJson);

        Assert.Equal(earlier, LegacySettingsMigration.FindEarlier(_root, Current));
    }

    [Fact]
    public void TakesTheNewestSettings_WhenSeveralVersionsLeftTheirs()
    {
        var first = LegacySettingsMigration.LegacyPreferencesPath(_root);
        var second = Path.Combine(_root, "Someone", "Someone.BeNGy", "Settings", "preferences.dat");
        Write(first, "{}");
        Write(second, LegacyJson);
        File.SetLastWriteTimeUtc(first, new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(second, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(second, LegacySettingsMigration.FindEarlier(_root, Current));
    }

    [Fact]
    public void FindsNothing_InOtherAppsFoldersOrItsOwn()
    {
        Write(Current, LegacyJson);
        Write(Path.Combine(_root, "Someone", "Someone.Else", "Settings", "preferences.dat"), LegacyJson);
        Write(Path.Combine(_root, "Someone", "Other.BeNGy", "Settings", "preferences.dat"), LegacyJson);

        Assert.Null(LegacySettingsMigration.FindEarlier(_root, Current));
    }

    [Fact]
    public void FindsNothing_WithoutTheFolder() =>
        Assert.Null(LegacySettingsMigration.FindEarlier(Path.Combine(_root, "missing"), Current));
}
