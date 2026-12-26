using System;
using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Sites;

public class BuildEstimateTests
{
    private const string One = "Building the backend to read its REST endpoints and hubs ...\nBuilding the main site (cargo, wasm-bindgen) ...\n";
    private const string Two = One + "Building the shop (cargo, wasm-bindgen) ...\n";

    private static readonly WebPlatformBuilder.CrateCount Nothing = new(0, 0);

    [Fact]
    public void Make_begins_near_zero()
    {
        BuildEstimate.Make("", 2, Nothing, TimeSpan.Zero).Fraction.Should().BeLessThan(0.05);
        BuildEstimate.Make("Building the backend to read its REST endpoints and hubs ...", 2, Nothing, TimeSpan.Zero).Stage.Should().Be("Building the backend");
    }

    [Fact]
    public void Make_never_goes_back_during_a_build()
    {
        //Act
        double[] fractions =
        [
            BuildEstimate.Make(One, 2, Nothing, TimeSpan.Zero).Fraction,
            BuildEstimate.Make(One, 2, new(150, 300), TimeSpan.Zero).Fraction,
            BuildEstimate.Make(One, 2, new(299, 300), TimeSpan.Zero).Fraction,
            BuildEstimate.Make(One, 2, new(299, 300), TimeSpan.FromMinutes(3)).Fraction,
            BuildEstimate.Make(One, 2, new(300, 300), TimeSpan.FromHours(3)).Fraction,
            BuildEstimate.Make(Two, 2, Nothing, TimeSpan.Zero).Fraction,
            BuildEstimate.Make(Two, 2, new(300, 300), TimeSpan.FromHours(3)).Fraction,
            BuildEstimate.Make(Two + "Compressed 9 files\n", 2, new(300, 300), TimeSpan.Zero).Fraction,
        ];

        //Assert
        fractions.Should().BeInAscendingOrder();
        fractions[^1].Should().BeLessThan(1);
    }

    [Fact]
    public void Make_says_which_part_it_is_at()
    {
        BuildEstimate.Make(One, 2, new(150, 300), TimeSpan.Zero).Stage.Should().Be("Frontend 1 of 2: libraries, 150 of 300");
        BuildEstimate.Make(Two, 2, new(299, 300), TimeSpan.Zero).Stage.Should().StartWith("Frontend 2 of 2: its own code");
    }
}
