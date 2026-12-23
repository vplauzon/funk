
namespace Funk.UnitTest.Basics.Typed
{
    public class IntegerFunctionTest : BaseTest
    {
        [Fact]
        public async Task WorkingFunction()
        {
            var expectedValue = 4;
            var script = $"let f(integer x) = x; f({expectedValue})";
            var value = await ToIntegerAsync(script);

            Assert.Equal(expectedValue, value);
        }

        //[Fact]
        //public async Task NonWorkingFunction()
        //{
        //    var expectedValue = 4;
        //    var script = $"let f(real x) = x; f({expectedValue})";
        //    var value = await ToIntegerAsync(script);

        //    Assert.Equal(expectedValue, value);
        //}
    }
}