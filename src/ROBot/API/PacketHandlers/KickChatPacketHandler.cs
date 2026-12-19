using Microsoft.Extensions.Logging;
using ROBot.Core.Chat.Kick;
using Shinobytes.Network;
using System;
using System.Threading.Tasks;

namespace ROBot.API.PacketHandlers
{
    /// <summary>
    ///     "kickchat": a chat message from a streamer's Kick chat. Kick only delivers chat as webhooks to a public address,
    ///     so RavenNest takes them, checks Kick's signature and passes each message on to us here.
    /// </summary>
    public class KickChatPacketHandler : IServerPacketHandler
    {
        private readonly ILogger logger;
        private readonly IKickCommandClient kick;

        public KickChatPacketHandler(ILogger logger, IKickCommandClient kick)
        {
            this.logger = logger;
            this.kick = kick;
        }

        public async Task HandleAsync(INetworkClient client, ServerPacket packet)
        {
            if (packet.Data == null || (packet.Data.Buffer?.Length ?? 0) == 0) return;
            KickChatMessage msg;
            try
            {
                using var reader = packet.Data.GetReader();
                // same order as RavenNest's RavenBotApiClient.SendKickChatAsync
                msg = new KickChatMessage
                {
                    StreamerUserId = Guid.Parse(reader.ReadString()),
                    MessageId = reader.ReadString(),
                    AccessToken = reader.ReadString(),
                    BroadcasterId = reader.ReadString(),
                    SenderId = reader.ReadString(),
                    SenderName = reader.ReadString(),
                    SenderDisplayName = reader.ReadString(),
                    Color = reader.ReadString(),
                };
                var flags = reader.ReadString() ?? "";
                msg.IsBroadcaster = flags.Contains('b');
                msg.IsModerator = flags.Contains('m');
                msg.IsSubscriber = flags.Contains('s');
                msg.IsVip = flags.Contains('v');
                msg.Content = reader.ReadString();
            }
            catch (Exception exc)
            {
                logger.LogError("[KICK] Bad Kick chat packet: " + exc.Message);
                return;
            }

            await kick.HandleAsync(msg);
        }
    }
}
