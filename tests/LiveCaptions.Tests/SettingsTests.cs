namespace LiveCaptions.Tests;

public class SettingsTests
{
    [Fact]
    public void Theme_is_kept_and_older_files_get_the_space_one()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            new Settings { Theme = ThemeName.Light }.Save(folder);
            Assert.Equal(ThemeName.Light, Settings.Load(folder).Theme);
            File.WriteAllText(Path.Combine(folder, "settings.json"), """{ "Words": "Unity" }""");
            Assert.Equal((ThemeName.Space, "Unity"), (Settings.Load(folder).Theme, Settings.Load(folder).Words));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
