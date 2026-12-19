
namespace Funk.UnitTest.Basics.Untyped
{
    public class FunctionEvaluationTest : BaseTest
    {
        [Fact]
        public async Task FirstParameter()
        {
            var script = $"let f(x, y) = x;f(42,51)";
            var result = await ToIntegerAsync(script);

            Assert.Equal(42, result);
        }

        [Fact]
        public async Task SecondParameter()
        {
            var script = $"let f(x, y) = y;f(42,51)";
            var result = await ToIntegerAsync(script);

            Assert.Equal(51, result);
        }
    }
}