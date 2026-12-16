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
        [DataRow("to", "")]
        [DataRow("to the", "")]
        [DataRow(null, "")]
        [DataRow("home island", "home")]
        [DataRow("to the home island", "home")]
        [DataRow("kyo island zerratar", "kyo zerratar")]
        [DataRow("zerratar kyo", "zerratar kyo")]
        [DataRow("tobias kyo", "tobias kyo")]
        [DataRow("to kyo zerratar", "kyo zerratar")]
        public void FillersAreDropped(string typed, string sent) => Assert.AreEqual(sent, RavenfallApi.TravelDestination(typed));
    }
}
