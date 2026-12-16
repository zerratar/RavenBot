using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenBot.Core.Ravenfall;

namespace ROBot.Tests
{
    [TestClass]
    public class TravelDestinationTests
    {
        [DataTestMethod]
        [DataRow("to eldara", "eldara")]
        [DataRow("to the tower", "tower")]
        [DataRow("the tower", "tower")]
        [DataRow("  to   kyo ", "kyo")]
        [DataRow("eldara", "eldara")]
        [DataRow("tower", "tower")]
        [DataRow("to", "to")]
        [DataRow("tobias kyo", "tobias kyo")]
        [DataRow("to kyo zerratar", "kyo zerratar")]
        public void FillersAreDropped(string typed, string sent) => Assert.AreEqual(sent, RavenfallApi.TravelDestination(typed));
    }
}
