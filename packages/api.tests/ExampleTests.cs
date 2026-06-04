using Xunit;

namespace Api.Tests;

public class ExampleTests
{
    [Fact]
    public void Example_Test_Passes()
    {
        // Arrange
        var expected = 2;

        // Act
        var result = 1 + 1;

        // Assert
        Assert.Equal(expected, result);
    }
}
