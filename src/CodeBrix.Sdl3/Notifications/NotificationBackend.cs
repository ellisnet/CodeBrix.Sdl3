using System;
using System.Diagnostics.CodeAnalysis;

namespace CodeBrix.Sdl3;

/// <summary>Chooses the notification backend of the platform the process runs on.</summary>
/// <remarks>
/// The Android backend lives in its own package, so that nothing in this one targets Android. This
/// assembly therefore cannot reference it and finds it by name. The name is a constant passed
/// straight to Type.GetType because that is the form the .NET trimmer understands: it keeps the
/// type in a trimmed application.
/// </remarks>
internal static class NotificationBackend
{
    /// <summary>The NuGet package that holds the Android backend, natives and Java bridge.</summary>
    internal const string AndroidPackageId = "CodeBrix.Sdl3.Android.ZlibLicenseForever";

    /// <summary>The assembly-qualified name of the Android backend.</summary>
    internal const string AndroidBackendTypeName = "CodeBrix.Sdl3.AndroidNotificationBackend, CodeBrix.Sdl3.Android";

    private static INotificationBackend? current;

    /// <summary>The backend of this platform, created on first use.</summary>
    internal static INotificationBackend Current => current ??= Create();

    private static INotificationBackend Create()
        => OperatingSystem.IsAndroid()
            ? CreateAndroid(Type.GetType(AndroidBackendTypeName, throwOnError: false))
            : new DesktopNotificationBackend();

    /// <summary>Creates the Android backend, or reports the package that is missing.</summary>
    /// <param name="backendType">The backend's type; null when its assembly is not in the application.</param>
    /// <returns>The backend.</returns>
    internal static INotificationBackend CreateAndroid(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type? backendType)
    {
        // Thrown rather than reported through SDL_GetError: without the package there is no SDL
        // library in the application to hold the message.
        if (backendType == null)
            throw new PlatformNotSupportedException("SDL3 on Android needs the " + AndroidPackageId + " package. Add it to the Android application, at the same version as CodeBrix.Sdl3.ZlibLicenseForever.");
        return (INotificationBackend)Activator.CreateInstance(backendType)!;
    }
}
