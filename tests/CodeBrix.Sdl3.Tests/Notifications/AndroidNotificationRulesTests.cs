using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests.Notifications;

// The Android notification backend only runs on Android, but the rules it applies to SDL's
// notification properties are platform-neutral and pinned here.
public class AndroidNotificationRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("default")]
    public void ParseSound_maps_no_value_and_default_to_the_system_sound(string sound)
        => AndroidNotificationRules.ParseSound(sound).Kind.Should().Be(AndroidSoundKind.Default);

    [Fact]
    public void ParseSound_maps_silent_to_no_sound()
        => AndroidNotificationRules.ParseSound("silent").Kind.Should().Be(AndroidSoundKind.Silent);

    [Theory]
    [InlineData("content://media/internal/audio/media/12")]
    [InlineData("android.resource://com.example.app/raw/chime")]
    public void ParseSound_passes_uris_through(string sound)
    {
        //Act
        var parsed = AndroidNotificationRules.ParseSound(sound);

        //Assert
        parsed.Kind.Should().Be(AndroidSoundKind.Uri);
        parsed.Value.Should().Be(sound);
    }

    [Theory]
    [InlineData("chime.ogg", "chime")]
    [InlineData("sounds/chime.wav", "chime")]
    [InlineData("C:\\sounds\\chime.wav", "chime")]
    [InlineData("chime", "chime")]
    public void ParseSound_maps_file_names_and_paths_to_a_raw_resource_name(string sound, string expected)
    {
        //Act
        var parsed = AndroidNotificationRules.ParseSound(sound);

        //Assert
        parsed.Kind.Should().Be(AndroidSoundKind.RawResource);
        parsed.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("icon.png", "icon")]
    [InlineData("assets/icons/notification_icon.png", "notification_icon")]
    [InlineData("ic_stat_notify", "ic_stat_notify")]
    [InlineData(".png", ".png")]
    [InlineData("folder/", "")]
    public void ResourceNameFromPath_keeps_the_last_segment_without_its_extension(string path, string expected)
        => AndroidNotificationRules.ResourceNameFromPath(path).Should().Be(expected);

    [Theory]
    [InlineData(-1L, "codebrix_sdl3_low", "Low", false)]
    [InlineData(-5L, "codebrix_sdl3_low", "Low", false)]
    [InlineData(0L, "codebrix_sdl3_normal", "Default", false)]
    [InlineData(1L, "codebrix_sdl3_high", "High", false)]
    [InlineData(2L, "codebrix_sdl3_critical", "High", true)]
    [InlineData(9L, "codebrix_sdl3_critical", "High", true)]
    public void ChannelFor_maps_each_SDL_priority_to_a_channel(long priority, string id, string importance, bool bypass)
    {
        //Act
        var channel = AndroidNotificationRules.ChannelFor(priority, AndroidNotificationRules.ParseSound(null));

        //Assert
        channel.Id.Should().Be(id);
        channel.Importance.ToString().Should().Be(importance);
        channel.BypassDoNotDisturb.Should().Be(bypass);
    }

    [Fact]
    public void ChannelFor_gives_silent_and_custom_sounds_their_own_channels()
    {
        //Act
        var normal = AndroidNotificationRules.ChannelFor(0, AndroidNotificationRules.ParseSound(null));
        var silent = AndroidNotificationRules.ChannelFor(0, AndroidNotificationRules.ParseSound("silent"));
        var chime = AndroidNotificationRules.ChannelFor(0, AndroidNotificationRules.ParseSound("chime.ogg"));
        var bell = AndroidNotificationRules.ChannelFor(0, AndroidNotificationRules.ParseSound("bell.ogg"));
        var chimeAgain = AndroidNotificationRules.ChannelFor(0, AndroidNotificationRules.ParseSound("sounds/chime.wav"));

        //Assert
        silent.Id.Should().Be("codebrix_sdl3_normal_silent");
        chime.Id.Should().StartWith("codebrix_sdl3_normal_sound_");
        new[] { normal.Id, silent.Id, chime.Id, bell.Id }.Should().OnlyHaveUniqueItems();
        chimeAgain.Id.Should().Be(chime.Id);
    }

    [Fact]
    public void StableHash_is_32_bit_FNV_1a()
    {
        //Act
        var empty = AndroidNotificationRules.StableHash("");
        var a = AndroidNotificationRules.StableHash("a");

        //Assert
        empty.Should().Be("811c9dc5");
        a.Should().Be("e40c292c");
    }

    [Fact]
    public void EscapeForSdlError_doubles_every_percent_sign()
        => AndroidNotificationRules.EscapeForSdlError("100% of %s").Should().Be("100%% of %%s");

    [Fact]
    public void The_not_enabled_message_names_the_opt_in_property_and_the_permission()
    {
        //Act
        var message = AndroidNotificationRules.NotEnabledMessage;

        //Assert
        message.Should().Contain("<CodeBrixSdl3AndroidNotifications>true</CodeBrixSdl3AndroidNotifications>");
        message.Should().Contain("android.permission.POST_NOTIFICATIONS");
    }

    [Fact]
    public void Android_shows_at_most_three_buttons()
        => AndroidNotificationRules.MaxActions.Should().Be(3);
}
