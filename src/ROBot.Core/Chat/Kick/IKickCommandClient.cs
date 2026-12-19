using System.Threading.Tasks;

namespace ROBot.Core.Chat.Kick
{
    public interface IKickCommandClient : IChatCommandClient
    {
        /// <summary>A chat message from a streamer's Kick chat (RavenNest relays Kick's webhook to us).</summary>
        Task HandleAsync(KickChatMessage message);
    }
}
