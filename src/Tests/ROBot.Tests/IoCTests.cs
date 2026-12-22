using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shinobytes.Core;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ROBot.Tests
{
    /// <summary>
    ///     A packet that comes in while the bot is starting resolves services at the same time as the bot itself. Both must
    ///     get the same ones.
    /// </summary>
    [TestClass]
    public class IoCTests
    {
        public class Sessions { public Sessions() { Thread.Sleep(200); } }
        public class Server { public Sessions Sessions; public Server(Sessions s) { Sessions = s; Thread.Sleep(100); } }
        public class App { public Server Server; public App(Server s) { Server = s; } }
        public class PacketHandler { public Server Server; public PacketHandler(Server s) { Server = s; } }

        [TestMethod]
        public async Task ResolvingFromTwoThreadsGivesTheSameSharedServices()
        {
            var ioc = new IoC();
            ioc.RegisterShared<Sessions, Sessions>();
            ioc.RegisterShared<Server, Server>();
            ioc.RegisterShared<App, App>();
            ioc.RegisterShared<PacketHandler, PacketHandler>();

            var app = Task.Run(() => ioc.Resolve<App>());
            await Task.Delay(50);
            var packets = Enumerable.Range(0, 4).Select(_ => Task.Run(() => ioc.Resolve<PacketHandler>())).ToArray();
            await Task.WhenAll(packets);
            var a = await app;

            Assert.IsTrue(packets.All(p => ReferenceEquals(p.Result, packets[0].Result)));
            Assert.AreSame(a.Server, packets[0].Result.Server);
            Assert.AreSame(a.Server.Sessions, ioc.Resolve<Sessions>());
        }
    }
}
