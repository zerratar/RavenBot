using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shinobytes.Network;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace ROBot.Tests
{
    [TestClass]
    public class NetworkClientTests
    {
        // RavenNest opens a connection per message, writes and closes at once; the data used to be dropped when it
        // arrived before the server had subscribed to the new client (Kick chat !join went unanswered)
        [TestMethod]
        public async Task DataBeforeSubscribeIsHandedToTheFirstSubscriber()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                using (var sender = new TcpClient())
                {
                    await sender.ConnectAsync(IPAddress.Loopback, port);
                    var accepted = await listener.AcceptTcpClientAsync();
                    await sender.GetStream().WriteAsync(new byte[] { 1, 2, 3, 4, 5 });
                    await sender.GetStream().FlushAsync();
                    sender.Close();

                    using var client = new ServerClient(accepted);
                    await Task.Delay(300); // the read thread has read it (and seen the close) before anybody listens

                    var got = new TaskCompletionSource<byte[]>();
                    client.DataReceived += (s, p) =>
                    {
                        var b = new byte[p.Length];
                        System.Array.Copy(p.Buffer, p.Offset, b, 0, p.Length);
                        got.TrySetResult(b);
                    };

                    var done = await Task.WhenAny(got.Task, Task.Delay(2000));
                    Assert.AreSame(got.Task, done, "the early data was dropped");
                    CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, got.Task.Result);
                }
            }
            finally { listener.Stop(); }
        }
    }
}
