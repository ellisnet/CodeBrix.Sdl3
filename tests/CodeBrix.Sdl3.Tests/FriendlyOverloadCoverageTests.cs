using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests;

// The friendly overloads (Utf8String in place of `const char *` parameters, string in place of
// Unsafe_* `byte*` returns) are committed source in src/CodeBrix.Sdl3/Bindings/FriendlyOverloads/,
// written by tools/sdl3_binding_generation (CodeBrix.Sdl3.BindingGenerator) - nothing generates them
// during the build. This guard fails when a C-string method has no friendly overload, i.e. when the
// tool was not re-run after the SDL snapshot or a hand-written SDL_* binding changed. The fix is
// always: run the tool (`--overloads-only` after a hand-written change), never edit the files.
public class FriendlyOverloadCoverageTests
{
    private const string UnsafePrefix = "Unsafe_";
    private static readonly string[] SdlPrefixes = ["SDL_", "TTF_", "IMG_", "MIX_"];

    // [NativeTypeName] is [Conditional("DEBUG")], so it is only in a Debug build of CodeBrix.Sdl3. With
    // it, `const char *` parameters are known and every overload is checked exactly. Without it
    // (Release), only the Unsafe_* string returns can be recognised, and their friendly methods are
    // matched by name and parameter count. The Debug run is the complete check.
    private static readonly bool NativeTypeNamesPresent =
        typeof(SDL3).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .SelectMany(m => m.GetParameters())
                    .Any(p => p.CustomAttributes.Any(a => a.AttributeType.Name == "NativeTypeNameAttribute"));

    [Fact]
    public void Every_C_string_method_has_its_friendly_overload()
    {
        //Arrange
        var missing = new List<string>();
        var types = typeof(SDL3).Assembly.GetTypes().Where(t => t.Namespace == "CodeBrix.Sdl3" && t.IsClass);
        if (!NativeTypeNamesPresent)
            TestContext.Current.SendDiagnosticMessage("Release build: [NativeTypeName] is compiled out; checking Unsafe_* string returns by name and parameter count only.");

        //Act
        foreach (var type in types)
        {
            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly);
            foreach (var method in methods)
            {
                var expected = ExpectedFriendlyOverload(method);
                if (expected is null) continue;
                var (name, parameterTypes) = expected.Value;
                bool found = NativeTypeNamesPresent
                    ? methods.Any(m => m.Name == name &&
                                       m.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameterTypes))
                    : methods.Any(m => m.Name == name && m.ReturnType == typeof(string) &&
                                       m.GetParameters().Length == parameterTypes.Length);
                if (!found)
                    missing.Add($"{type.Name}.{name}({string.Join(", ", parameterTypes.Select(t => t.Name))}) for {method.Name}");
            }
        }

        //Assert
        missing.Should().BeEmpty(
            "every C-string method needs its friendly overload - run tools/sdl3_binding_generation " +
            "(CodeBrix.Sdl3.BindingGenerator --overloads-only) to regenerate Bindings/FriendlyOverloads; missing: " +
            string.Join("; ", missing));
    }

    [Fact]
    public void A_known_friendly_overload_exists()
    {
        //Act
        var setHint = typeof(SDL3).GetMethod("SDL_SetHint", [typeof(Utf8String), typeof(Utf8String)]);
        var getError = typeof(SDL3).GetMethod("SDL_GetError", Type.EmptyTypes);

        //Assert
        (setHint is not null).Should().BeTrue();
        (getError is not null && getError.ReturnType == typeof(string)).Should().BeTrue();
    }

    // The same selection as the overload writer (FriendlyOverloads/UnfriendlyMethodFinder.cs):
    // SDL_* or Unsafe_* methods, not C-variadic, with a `const char *` parameter or an Unsafe_*
    // `byte*` return. Returns the overload that must exist, or null when none is due.
    private static (string Name, Type[] ParameterTypes)? ExpectedFriendlyOverload(MethodInfo method)
    {
        bool isUnsafe = method.Name.StartsWith(UnsafePrefix, StringComparison.Ordinal);
        if (!isUnsafe && !SdlPrefixes.Any(p => method.Name.StartsWith(p, StringComparison.Ordinal))) return null;
        if (method.CallingConvention.HasFlag(CallingConventions.VarArgs)) return null;

        var parameters = method.GetParameters();
        bool changesReturn = isUnsafe && method.ReturnType == typeof(byte*);
        bool changesParameters = parameters.Any(IsConstCharPtr);
        if (!changesReturn && !changesParameters) return null;

        string name = changesReturn ? method.Name.Replace(UnsafePrefix, string.Empty) : method.Name;
        var types = parameters.Select(p => IsConstCharPtr(p) ? typeof(Utf8String) : p.ParameterType).ToArray();
        return (name, types);
    }

    private static bool IsConstCharPtr(ParameterInfo parameter)
        => parameter.CustomAttributes.Any(a => a.AttributeType.Name == "NativeTypeNameAttribute" &&
                                               a.ConstructorArguments.Count == 1 &&
                                               a.ConstructorArguments[0].Value is "const char *" or "const char*");
}
