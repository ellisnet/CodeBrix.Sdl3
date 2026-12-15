// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CodeBrix.Sdl3; //was previously: SDL;

[Flags]
[Typedef]
public enum SDL_TrayEntryFlags : UInt32
{
    SDL_TRAYENTRY_BUTTON = SDL3.SDL_TRAYENTRY_BUTTON,
    SDL_TRAYENTRY_CHECKBOX = SDL3.SDL_TRAYENTRY_CHECKBOX,
    SDL_TRAYENTRY_SUBMENU = SDL3.SDL_TRAYENTRY_SUBMENU,
    SDL_TRAYENTRY_DISABLED = SDL3.SDL_TRAYENTRY_DISABLED,
    SDL_TRAYENTRY_CHECKED = SDL3.SDL_TRAYENTRY_CHECKED,
}

public static partial class SDL3
{
    public static unsafe SDLConstOpaquePointerArray<SDL_TrayEntry>? SDL_GetTrayEntries(SDL_TrayMenu* menu)
    {
        int count;
        var array = SDL_GetTrayEntries(menu, &count);
        return SDLArray.CreateConstOpaque(array, count);
    }

    // ------------------------------------------------------------------------------------------
    // CodeBrix: tray click callbacks of earlier CodeBrix.Sdl3 versions, kept working.
    //
    // CodeBrix.Sdl3 is additive-only. Its earlier bindings (SDL a8591d9) offered three tray
    // properties taking an SDL_TrayClickCallback - bool (void *userdata, SDL_Tray *tray), whose
    // return value said whether SDL should show the tray menu. SDL 5b2815e (3.5.0.20261214)
    // replaced them with SDL_TrayActivateCallback - void (void *userdata, SDL_Tray *tray,
    // const SDL_FPoint *position) - under three new property names, and no longer shows the menu
    // itself when such a callback is set (SDL 1d62511f5 / f6c10d8fc, 2026-12-05).
    //
    // SDL_CreateTrayWithProperties and SDL_DestroyTray are therefore hand-written here (excluded
    // from generation by tools/sdl3_binding_generation/rsp/SDL_tray.rsp). When the properties
    // carry an old-style callback, the tray is created from a COPY of them in which every
    // callback slot that is in use points at a shim; the shim calls the old callback and, when
    // it returns true for a left or right click, shows the menu with SDL_ShowTrayMenu - exactly
    // what SDL used to do. New-style callbacks set beside old ones still run, with the caller's
    // own userdata. Properties without old-style callbacks go straight to SDL, untouched.
    // ------------------------------------------------------------------------------------------

    /// <summary>
    /// The property name of an earlier CodeBrix.Sdl3 version for a left-click callback with the
    /// signature <c>bool (void *userdata, SDL_Tray *tray)</c>; returning true shows the tray menu.
    /// Still honoured: CodeBrix.Sdl3 translates it to <see cref="SDL_PROP_TRAY_CREATE_ACTIVATE_CALLBACK_POINTER"/>.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_PROP_TRAY_CREATE_LEFTCLICK_CALLBACK_POINTER => "SDL.tray.create.leftclick_callback"u8;

    /// <summary>
    /// The property name of an earlier CodeBrix.Sdl3 version for a right-click callback with the
    /// signature <c>bool (void *userdata, SDL_Tray *tray)</c>; returning true shows the tray menu.
    /// Still honoured: CodeBrix.Sdl3 translates it to <see cref="SDL_PROP_TRAY_CREATE_CONTEXT_MENU_CALLBACK_POINTER"/>.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_PROP_TRAY_CREATE_RIGHTCLICK_CALLBACK_POINTER => "SDL.tray.create.rightclick_callback"u8;

    /// <summary>
    /// The property name of an earlier CodeBrix.Sdl3 version for a middle-click callback with the
    /// signature <c>bool (void *userdata, SDL_Tray *tray)</c>; its return value is ignored. Still
    /// honoured: CodeBrix.Sdl3 translates it to <see cref="SDL_PROP_TRAY_CREATE_SECONDARY_ACTIVATE_CALLBACK_POINTER"/>.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_PROP_TRAY_CREATE_MIDDLECLICK_CALLBACK_POINTER => "SDL.tray.create.middleclick_callback"u8;

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_CreateTrayWithProperties")]
    private static extern unsafe SDL_Tray* NativeCreateTrayWithProperties(SDL_PropertiesID props);

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_DestroyTray")]
    private static extern unsafe void NativeDestroyTray(SDL_Tray* tray);

    /// <summary>
    /// SDL_CreateTrayWithProperties: creates a system tray icon from properties. Also accepts the
    /// left/right/middle-click callback properties of earlier CodeBrix.Sdl3 versions
    /// (<see cref="SDL_PROP_TRAY_CREATE_LEFTCLICK_CALLBACK_POINTER"/> and its siblings) and keeps
    /// their behaviour.
    /// </summary>
    /// <param name="props">The properties to use; never modified.</param>
    /// <returns>The new tray icon, or null on failure (call SDL_GetError).</returns>
    public static unsafe SDL_Tray* SDL_CreateTrayWithProperties(SDL_PropertiesID props)
    {
        var legacy = LegacyTrayCallbacks.Read(props);
        if (legacy is null)
            return NativeCreateTrayWithProperties(props);

        var copy = SDL_CreateProperties();
        if (copy == 0)
            return null;
        var handle = GCHandle.Alloc(legacy);
        try
        {
            if (!SDL_CopyProperties(props, copy))
            {
                handle.Free();
                return null;
            }
            legacy.InstallShims(copy, GCHandle.ToIntPtr(handle));

            var tray = NativeCreateTrayWithProperties(copy);
            if (tray is null)
            {
                handle.Free();
                return null;
            }
            LegacyTrayCallbacks.Register(tray, handle);
            return tray;
        }
        finally
        {
            SDL_DestroyProperties(copy);
        }
    }

    /// <summary>SDL_DestroyTray: destroys a tray icon, and releases what CodeBrix.Sdl3 kept for its callbacks.</summary>
    /// <param name="tray">The tray icon to destroy.</param>
    public static unsafe void SDL_DestroyTray(SDL_Tray* tray)
    {
        NativeDestroyTray(tray);
        LegacyTrayCallbacks.Unregister(tray);
    }

    /// <summary>The old-style callbacks (and any new-style ones beside them) of one tray.</summary>
    private sealed unsafe class LegacyTrayCallbacks
    {
        private static readonly Dictionary<IntPtr, GCHandle> Registered = new();

        private IntPtr _userdata;
        private IntPtr _oldLeft, _oldRight, _oldMiddle;
        private IntPtr _newActivate, _newContextMenu, _newSecondary;

        /// <summary>Reads the callback properties; null when no old-style callback is set.</summary>
        public static LegacyTrayCallbacks? Read(SDL_PropertiesID props)
        {
            var callbacks = new LegacyTrayCallbacks
            {
                _oldLeft = Get(props, SDL_PROP_TRAY_CREATE_LEFTCLICK_CALLBACK_POINTER),
                _oldRight = Get(props, SDL_PROP_TRAY_CREATE_RIGHTCLICK_CALLBACK_POINTER),
                _oldMiddle = Get(props, SDL_PROP_TRAY_CREATE_MIDDLECLICK_CALLBACK_POINTER),
            };
            if (callbacks._oldLeft == IntPtr.Zero && callbacks._oldRight == IntPtr.Zero && callbacks._oldMiddle == IntPtr.Zero)
                return null;

            callbacks._userdata = Get(props, SDL_PROP_TRAY_CREATE_USERDATA_POINTER);
            callbacks._newActivate = Get(props, SDL_PROP_TRAY_CREATE_ACTIVATE_CALLBACK_POINTER);
            callbacks._newContextMenu = Get(props, SDL_PROP_TRAY_CREATE_CONTEXT_MENU_CALLBACK_POINTER);
            callbacks._newSecondary = Get(props, SDL_PROP_TRAY_CREATE_SECONDARY_ACTIVATE_CALLBACK_POINTER);
            return callbacks;
        }

        /// <summary>Points every callback slot in use at a shim, and the userdata at this object.</summary>
        public void InstallShims(SDL_PropertiesID copy, IntPtr self)
        {
            if (_oldLeft != IntPtr.Zero || _newActivate != IntPtr.Zero)
                Set(copy, SDL_PROP_TRAY_CREATE_ACTIVATE_CALLBACK_POINTER, (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, SDL_Tray*, SDL_FPoint*, void>)&OnActivate);
            if (_oldRight != IntPtr.Zero || _newContextMenu != IntPtr.Zero)
                Set(copy, SDL_PROP_TRAY_CREATE_CONTEXT_MENU_CALLBACK_POINTER, (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, SDL_Tray*, SDL_FPoint*, void>)&OnContextMenu);
            if (_oldMiddle != IntPtr.Zero || _newSecondary != IntPtr.Zero)
                Set(copy, SDL_PROP_TRAY_CREATE_SECONDARY_ACTIVATE_CALLBACK_POINTER, (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, SDL_Tray*, SDL_FPoint*, void>)&OnSecondary);
            Set(copy, SDL_PROP_TRAY_CREATE_USERDATA_POINTER, self);
        }

        public static void Register(SDL_Tray* tray, GCHandle handle)
        {
            lock (Registered) Registered[(IntPtr)tray] = handle;
        }

        public static void Unregister(SDL_Tray* tray)
        {
            GCHandle handle;
            lock (Registered)
            {
                if (!Registered.Remove((IntPtr)tray, out handle))
                    return;
            }
            handle.Free();
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OnActivate(IntPtr self, SDL_Tray* tray, SDL_FPoint* position) =>
            From(self).Dispatch(tray, position, c => c._oldLeft, c => c._newActivate, oldReturnShowsMenu: true);

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OnContextMenu(IntPtr self, SDL_Tray* tray, SDL_FPoint* position) =>
            From(self).Dispatch(tray, position, c => c._oldRight, c => c._newContextMenu, oldReturnShowsMenu: true);

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OnSecondary(IntPtr self, SDL_Tray* tray, SDL_FPoint* position) =>
            From(self).Dispatch(tray, position, c => c._oldMiddle, c => c._newSecondary, oldReturnShowsMenu: false);

        private static LegacyTrayCallbacks From(IntPtr self) => (LegacyTrayCallbacks)GCHandle.FromIntPtr(self).Target!;

        private void Dispatch(SDL_Tray* tray, SDL_FPoint* position, Func<LegacyTrayCallbacks, IntPtr> oldSlot,
                              Func<LegacyTrayCallbacks, IntPtr> newSlot, bool oldReturnShowsMenu)
        {
            // A new-style callback in the same slot takes precedence, as SDL itself would honour only it.
            var newCallback = newSlot(this);
            if (newCallback != IntPtr.Zero)
            {
                ((delegate* unmanaged[Cdecl]<IntPtr, SDL_Tray*, SDL_FPoint*, void>)newCallback)(_userdata, tray, position);
                return;
            }

            var oldCallback = oldSlot(this);
            var showMenu = ((delegate* unmanaged[Cdecl]<IntPtr, SDL_Tray*, SDLBool>)oldCallback)(_userdata, tray);
            if (oldReturnShowsMenu && showMenu)
                SDL_ShowTrayMenu(tray, position);
        }

        private static IntPtr Get(SDL_PropertiesID props, ReadOnlySpan<byte> name)
        {
            fixed (byte* p = name) return SDL_GetPointerProperty(props, p, IntPtr.Zero);
        }

        private static void Set(SDL_PropertiesID props, ReadOnlySpan<byte> name, IntPtr value)
        {
            fixed (byte* p = name) SDL_SetPointerProperty(props, p, value);
        }
    }
}
