using Xunit;

namespace Api.IntegrationTests;

public class ExampleIntegrationTests
{
    [Fact]
    public void Example_Integration_Test_Passes()
    {
        // Integration tests go here
        // These should test actual endpoints, databases, etc.
        var expected = 2;

        var result = 1 + 1;

        Assert.Equal(expected, result);
    }
}
