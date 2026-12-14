using Xunit;

public class LoginTests
{
    [Theory]
    [InlineData(100, 254, 256, true)]
    [InlineData(101, 254, 256, false)]
    [InlineData(100, 255, 256, false)]
    [InlineData(100, 254, 257, false)]
    [InlineData(0, 1, 1, false)]
    [InlineData(1, 0, 1, false)]
    [InlineData(1, 1, 0, false)]
    public void EnforcesRequestLimits(int workspace, int email, int password, bool expected)
    {
        var request = new Login(new string('w', workspace), new string('e', email), new string('p', password));
        Assert.Equal(expected, request.IsValid());
    }
}
