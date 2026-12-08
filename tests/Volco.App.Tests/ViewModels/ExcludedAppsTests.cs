using Volco.App.ViewModels;
using Volco.Core.Audio;
using Volco.Core.Config;
using Volco.Core.Tests.Audio;
using Xunit;

namespace Volco.App.Tests.ViewModels;

/// <summary>Spec docs/design/everything-else-exclusions.md: an Everything else slider's excluded
/// apps, as the slider list writes, swaps and describes them.</summary>
public sealed class ExcludedAppsTests : IDisposable
{
    private readonly TestRig _rig;
    private readonly UndoToastViewModel _toast = new();

    public ExcludedAppsTests()
    {
        var speakers = new AudioDevice("dev-1", "Speakers", AudioFlow.Render, true);
        _rig = new TestRig(new FakeAudioEngine { Devices = { speakers }, DefaultRender = speakers });
        Config.Sliders = new List<SliderConfig>
        {
            new() { Type = SliderMappingType.Device },
            new() { Type = SliderMappingType.Processes, Processes = { "spotify.exe" } },
            new()
            {
                Type = SliderMappingType.Unmapped, ExcludedApps = { "Discord.exe", "chrome.exe" },
                AppPaths = { ["discord.exe"] = @"C:\D\Discord.exe", ["chrome.exe"] = @"C:\C\chrome.exe" },
            },
        };
    }

    public void Dispose() => _rig.Dispose();

    private AppConfig Config => _rig.Config.Config;

    private SlidersViewModel Sliders() => new(_rig.Config, _rig.Engine, _toast);

    [Fact]
    public void SetTarget_Unmapped_WritesExclusionsAndTheirPaths()
    {
        var sliders = Sliders();

        sliders.SetTarget(sliders.Items[0], new SliderConfig
        {
            Type = SliderMappingType.Unmapped, ExcludedApps = { "quest.exe" },
            AppPaths = { ["quest.exe"] = @"C:\G\quest.exe" },
        });

        Assert.Equal(SliderMappingType.Unmapped, Config.Sliders[0].Type);
        Assert.Equal(new[] { "quest.exe" }, Config.Sliders[0].ExcludedApps);
        Assert.Equal(@"C:\G\quest.exe", Config.Sliders[0].AppPathFor("quest.exe"));
    }

    [Fact]
    public void SetTarget_AppsTakesAnExcludedApp_RemovesItFromTheExclusions()
    {
        var sliders = Sliders();

        sliders.SetTarget(sliders.Items[0], new SliderConfig { Type = SliderMappingType.Processes, Processes = { "discord.exe" } });

        Assert.Equal(new[] { "chrome.exe" }, Config.Sliders[2].ExcludedApps);
        Assert.Null(Config.Sliders[2].AppPathFor("discord.exe"));
        Assert.Equal(@"C:\C\chrome.exe", Config.Sliders[2].AppPathFor("chrome.exe"));
        Assert.DoesNotContain("Discord", sliders.Items[2].OtherAppsHint);
    }

    [Fact]
    public void SetTarget_SecondEverythingElse_OldOneLosesItsExclusions()
    {
        var sliders = Sliders();

        sliders.SetTarget(sliders.Items[0], new SliderConfig { Type = SliderMappingType.Unmapped });

        Assert.Equal(SliderMappingType.Processes, Config.Sliders[2].Type);
        Assert.Empty(Config.Sliders[2].ExcludedApps);
        Assert.Empty(Config.Sliders[2].AppPaths);
        Assert.Empty(Config.Sliders[0].ExcludedApps);
    }

    [Fact]
    public void SetTarget_Device_DropsTheExclusions()
    {
        var sliders = Sliders();

        sliders.SetTarget(sliders.Items[2], new SliderConfig { Type = SliderMappingType.Device, ExcludedApps = { "x.exe" } });

        Assert.Empty(Config.Sliders[2].ExcludedApps);
        Assert.Empty(Config.Sliders[2].AppPaths);
    }

    [Fact]
    public void Swap_ExclusionsTravelWithTheTarget()
    {
        var sliders = Sliders();

        sliders.Swap(1, 2);

        Assert.Equal(SliderMappingType.Unmapped, Config.Sliders[1].Type);
        Assert.Equal(new[] { "Discord.exe", "chrome.exe" }, Config.Sliders[1].ExcludedApps);
        Assert.Empty(Config.Sliders[2].ExcludedApps);
        Assert.Equal(new[] { "spotify.exe" }, Config.Sliders[2].Processes);
    }

    [Fact]
    public void OtherAppsHint_NamesExclusions()
    {
        var sliders = Sliders();
        Assert.Equal("Controls every app that no other slider lists (everything except spotify.exe), and leaves out Discord, chrome.",
                     sliders.Items[2].OtherAppsHint);

        sliders.SetTarget(sliders.Items[1], new SliderConfig { Type = SliderMappingType.Device });
        Assert.Equal("Controls every app that no other slider lists, and leaves out Discord, chrome.", sliders.Items[2].OtherAppsHint);

        Config.Sliders[2].ExcludedApps.Clear();
        sliders.AppsChanged();
        Assert.Equal("Controls every app that no other slider lists.", sliders.Items[2].OtherAppsHint);
    }
}
