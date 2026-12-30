namespace PixelCaption.Tests;

public class SettingsTests
{
    [Fact]
    public void Theme_is_kept_and_older_files_get_dusk()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            new Settings { Theme = ThemeName.LoFi }.Save(folder);
            Assert.Equal(ThemeName.LoFi, Settings.Load(folder).Theme);
            File.WriteAllText(Path.Combine(folder, "settings.json"), """{ "Words": "Unity" }""");
            Assert.Equal((ThemeName.Dusk, "Unity"), (Settings.Load(folder).Theme, Settings.Load(folder).Words));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Only_changes_to_the_look_keep_captions_running()
    {
        var before = new Settings();
        Assert.True((before with { Placement = Placement.Top, CaptionColour = CaptionColour.Yellow, Transparency = 40 }).ListensLike(before));
        Assert.False((before with { Sound = Sound.Both }).ListensLike(before));
    }
}
