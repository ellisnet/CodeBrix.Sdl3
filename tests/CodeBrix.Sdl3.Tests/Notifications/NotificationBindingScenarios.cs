using CodeBrix.Sdl3.Tests.Internal;
using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests.Notifications;

// The notification functions on desktop go to SDL's own backends in the shipped natives. These
// scenarios stop at SDL's argument checks, so no notification ever appears on the machine that
// runs the suite.
public class NotificationBindingScenarios
{
    [Fact]
    public unsafe void SDL_ShowNotification_without_a_title_fails_with_SDL_s_message()
    {
        //Arrange
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);

        //Act
        var id = SDL3.SDL_ShowNotification((byte*)null, (byte*)null, null, null, 0);

        //Assert
        id.Should().Be(0u);
        SDL3.SDL_GetError().Should().Be("Notifications must have a title");
    }

    [Fact]
    public void SDL_ShowNotificationWithProperties_with_no_properties_fails()
    {
        //Arrange
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);

        //Act
        var id = SDL3.SDL_ShowNotificationWithProperties(0);

        //Assert
        id.Should().Be(0u);
        SDL3.SDL_GetError().Should().Be("Parameter 'props' is invalid");
    }

    [Fact]
    public void SDL_ShowNotificationWithProperties_without_a_title_fails_with_SDL_s_message()
    {
        //Arrange
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);
        var props = SDL3.SDL_CreateProperties();
        SDL3.SDL_SetStringProperty(props, SDL3.SDL_PROP_NOTIFICATION_MESSAGE_STRING, "no title");

        try
        {
            //Act
            var id = SDL3.SDL_ShowNotificationWithProperties(props);

            //Assert
            id.Should().Be(0u);
            SDL3.SDL_GetError().Should().Be("Notifications must have a title");
        }
        finally
        {
            SDL3.SDL_DestroyProperties(props);
        }
    }

    [Fact]
    public void The_friendly_SDL_ShowNotification_overload_takes_strings()
    {
        //Arrange
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);

        //Act
        unsafe
        {
            var id = SDL3.SDL_ShowNotification((string)null, "message only", null, null, 0);

            //Assert
            id.Should().Be(0u);
        }
        SDL3.SDL_GetError().Should().Be("Notifications must have a title");
    }
}
