using Microsoft.Extensions.Hosting;

using NUnit.Framework;

namespace ProductKeyManager.UnitTests
{
    [TestFixture]
    public sealed class ProgramTests
    {
        [Test]
        public void GivenEmptyArguments_WhenCreateHostBuilderIsCalled_ThenReturnsHostBuilder()
        {
            IHostBuilder hostBuilder = Program.CreateHostBuilder([]);

            Assert.That(hostBuilder, Is.Not.Null);
        }

        [Test]
        public void GivenArguments_WhenCreateHostBuilderIsCalled_ThenReturnsHostBuilder()
        {
            IHostBuilder hostBuilder = Program.CreateHostBuilder(["--environment", "UnitTests"]);

            Assert.That(hostBuilder, Is.Not.Null);
        }
    }
}
