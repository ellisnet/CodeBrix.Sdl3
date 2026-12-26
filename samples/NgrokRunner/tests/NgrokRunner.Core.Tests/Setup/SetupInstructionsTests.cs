using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Setup;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Setup;

public class SetupInstructionsTests
{
    [Fact]
    public void CopyKey_uses_the_port_only_when_there_is_one()
    {
        SetupInstructions.CopyKey(new ComputerAddress("user", "my-server.local", null)).Should().Be("ssh-copy-id user@my-server.local");
        SetupInstructions.CopyKey(new ComputerAddress("user", "my-server.local", 2222)).Should().Be("ssh-copy-id -p 2222 user@my-server.local");
    }
}
