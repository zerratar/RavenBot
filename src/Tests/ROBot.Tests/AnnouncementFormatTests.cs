using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenBot.Core;
using RavenBot.Core.Templating;

namespace ROBot.Tests
{
    /// <summary>A server announcement goes to chat as its own format, braces made round (AnnouncementPacketHandler).</summary>
    [TestClass]
    public class AnnouncementFormatTests
    {
        private static string Format(string text)
        {
            var f = new ChatMessageFormatter(new StringProvider(), new StringTemplateProcessor(), new StringTemplateParser());
            return f.Format(text.Replace('{', '(').Replace('}', ')'), new object[0]);
        }

        [TestMethod]
        public void TextComesOutAsTyped()
        {
            Assert.AreEqual("Servers restart in 5 minutes, see you soon!", Format("Servers restart in 5 minutes, see you soon!"));
        }

        [TestMethod]
        public void BracesInTheTextBecomeRound()
        {
            Assert.AreEqual("Type !join (class) to play (0)", Format("Type !join {class} to play {0}"));
        }
    }
}
