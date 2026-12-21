using Microsoft.Extensions.Logging;
using RavenBot.Core.Net;
using ROBot.Core;
using ROBot.Core.GameServer;
using Shinobytes.Core;
using Shinobytes.Network;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ROBot.API.PacketHandlers
{
    /// <summary>
    ///     "announcement": a server announcement from the admin page. Said once in the chat of every stream connected to
    ///     this bot, Twitch and Kick, the way a raid or a gate opening is. Streams on a local bot do not get it.
    /// </summary>
    public class AnnouncementPacketHandler : IServerPacketHandler
    {
        private readonly ILogger logger;
        private readonly IBotServer server;
        private readonly IMessageBus messageBus;

        public AnnouncementPacketHandler(ILogger logger, IBotServer server, IMessageBus messageBus)
        {
            this.logger = logger;
            this.server = server;
            this.messageBus = messageBus;
        }

        public Task HandleAsync(INetworkClient client, ServerPacket packet)
        {
            if (packet.Data == null || (packet.Data.Buffer?.Length ?? 0) == 0) return Task.CompletedTask;

            string text;
            try
            {
                using var reader = packet.Data.GetReader();
                text = reader.ReadString()?.Trim();
            }
            catch (Exception exc)
            {
                logger.LogError("[ANNOUNCE] Bad announcement packet: " + exc.Message);
                return Task.CompletedTask;
            }

            if (string.IsNullOrEmpty(text)) return Task.CompletedTask;

            // chat formatting reads {..} as a template and drops the braces, even in an argument
            text = text.Replace('{', '(').Replace('}', ')');

            // one per stream: a session can have more than one link while it reconnects
            var done = new HashSet<Guid>();
            foreach (var connection in server.AllConnections())
            {
                var session = connection?.Session;
                if (session == null || session.RavenfallUserId == Guid.Empty || !done.Add(session.RavenfallUserId)) continue;

                var message = new GameMessageResponse("announcement",
                    new GameMessageRecipent(Guid.Empty, Guid.Empty, "system", "", ""),
                    text, Array.Empty<object>(), Array.Empty<string>(), "", null);
                messageBus.Send(MessageBus.Broadcast, new SessionGameMessageResponse(session, message));
            }

            logger.LogInformation("[ANNOUNCE] Server announcement sent to " + done.Count + " streams: " + text);
            return Task.CompletedTask;
        }
    }
}
