using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests.Notifications;

public class NotificationIdAllocatorTests
{
    [Fact]
    public void Next_starts_after_the_given_start()
    {
        //Arrange
        var allocator = new NotificationIdAllocator(41);

        //Act
        var first = allocator.Next();
        var second = allocator.Next();

        //Assert
        first.Should().Be(42u);
        second.Should().Be(43u);
    }

    [Fact]
    public void Next_never_returns_zero_and_wraps_to_one_after_int_MaxValue()
    {
        //Arrange
        var allocator = new NotificationIdAllocator(int.MaxValue - 1);

        //Act
        var last = allocator.Next();
        var wrapped = allocator.Next();

        //Assert
        last.Should().Be((uint)int.MaxValue);
        wrapped.Should().Be(1u);
    }

    [Fact]
    public void A_negative_start_is_treated_as_zero()
        => new NotificationIdAllocator(-7).Next().Should().Be(1u);
}
