using RavenBot.Core.Chat;
using RavenBot.Core.Chat.Twitch;
using ROBot.Core.GameServer;
using Shinobytes.Core;
using System.Threading.Tasks;
using TwitchLib.Client.Models;

namespace ROBot.Core.Chat.Twitch
{
    public class TwitchChatMessageHandler : ITwitchChatMessageHandler
    {
        private readonly IMessageBus messageBus;

        public void Dispose()
        {
        }

        public TwitchChatMessageHandler(IMessageBus messageBus)
        {
            this.messageBus = messageBus;
        }

        public async Task HandleAsync(
            IBotServer game,
            ITwitchCommandClient twitch,
            TwitchLib.Client.Models.ChatMessage msg)
        {
            // cheers count for the cheerer's loyalty with the streamer (RavenNest) whether the game is running or not;
            // the game hears of them only while it is (RavenfallConnection)
            if (msg.Bits > 0)
            {
                messageBus.Send(
                    nameof(CheerBitsEvent),
                    new CheerBitsEvent(
                        "twitch",
                        msg.Channel,
                        msg.UserId,
                        msg.Username,
                        msg.DisplayName,
                        msg.IsModerator,
                        msg.IsSubscriber,
                        msg.IsVip,
                        msg.Bits,
                        msg.Id)
                );
                return;
            }

            var channel = new TwitchCommand.TwitchChannel(msg.Channel);
            var session = game.GetSession(channel);
            if (session != null)
            {
                var m = msg.Message;
                if (string.IsNullOrEmpty(m) || m.StartsWith("!"))
                {
                    return;
                }

                var connection = game.GetConnection(session);
                if (connection != null)
                {
                    var player = session.Get(msg.UserId);
                    if (player != null && !string.IsNullOrEmpty(player.Username))
                    {
                        await connection[msg.Id].SendChatMessageAsync(player, msg.Message);
                    }
                }

                // check if this contains the name of the bot
                //var mention = "@" + twitch.GetBotName();

                //if (msg.Message.ToLower().Contains(mention.ToLower()))
                //{
                //    // check if message contains any known command names
                //    // if so, use chatgpt with description of all commands on how they can be used.
                //    // ooor. just return the description of the command.
                //}
            }
        }
    }
}