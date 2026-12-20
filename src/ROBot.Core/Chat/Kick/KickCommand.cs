using RavenBot.Core.Handlers;
using System;
using System.Linq;

namespace ROBot.Core.Chat.Kick
{
    /// <summary>A command typed in a streamer's Kick chat, as RavenNest relays it from Kick's webhook.</summary>
    public class KickCommand : ICommand
    {
        public KickCommand(KickChatMessage msg, string sessionName, bool isGameAdmin, bool isGameModerator, string ravenfallName = null)
        {
            var text = (msg.Content ?? "").Trim();
            if (text.StartsWith("!")) text = text.Substring(1);
            var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Command = parts.Length > 0 ? parts[0].ToLowerInvariant() : string.Empty;
            Arguments = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : string.Empty;
            Channel = new KickChannel(sessionName);
            Sender = new KickSender(msg, isGameAdmin, isGameModerator, ravenfallName);
            CorrelationId = msg.MessageId;
            Mention = msg.SenderDisplayName;
        }

        public ICommandSender Sender { get; }
        public ICommandChannel Channel { get; }
        public string Command { get; }
        public string Arguments { get; }
        public string CorrelationId { get; }
        public string Mention { get; }

        public class KickSender : ICommandSender
        {
            public KickSender(KickChatMessage msg, bool isGameAdmin, bool isGameModerator, string ravenfallName = null)
            {
                UserId = msg.SenderId;
                // a Kick login linked to an account goes by the account's name: the game finds a character by platform id
                // or name, and one already in the game under Twitch (the streamer's own, or a viewer on both) has neither
                // the Kick id nor the Kick name, so !leave and the rest said "not playing" while !join said "already playing"
                Username = string.IsNullOrWhiteSpace(ravenfallName) ? msg.SenderName : ravenfallName.Trim().ToLowerInvariant();
                DisplayName = string.IsNullOrEmpty(msg.SenderDisplayName) ? msg.SenderName : msg.SenderDisplayName;
                ColorHex = string.IsNullOrEmpty(msg.Color) ? "#53FC18" : msg.Color;
                IsBroadcaster = msg.IsBroadcaster;
                IsModerator = msg.IsModerator;
                IsSubscriber = msg.IsSubscriber;
                IsVip = msg.IsVip;
                IsGameAdmin = isGameAdmin;
                IsGameModerator = isGameModerator;
            }

            public string UserId { get; }
            public string Platform => "kick";
            public string Username { get; }
            public string DisplayName { get; }
            public bool IsGameAdmin { get; }
            public bool IsGameModerator { get; }
            public bool IsBroadcaster { get; }
            public bool IsModerator { get; }
            public bool IsSubscriber { get; }
            public bool IsVip { get; }
            public bool IsVerifiedBot => false;
            public string ColorHex { get; }
        }

        /// <summary>
        ///     The streamer's game session, by its name. The id stays 0: Kick ids and Twitch ids are both numbers, and the
        ///     sessions are also looked up by channel id, so a Kick id could find another streamer's Twitch session.
        /// </summary>
        public class KickChannel : ICommandChannel
        {
            public KickChannel(string name) { Name = name; }
            public ulong Id { get; set; }
            public string Name { get; set; }
            public override string ToString() => "kick:" + Name;
        }
    }

    public class KickChatMessage
    {
        public Guid StreamerUserId { get; set; }
        public string AccessToken { get; set; }
        public string BroadcasterId { get; set; }
        public string MessageId { get; set; }
        public string SenderId { get; set; }
        public string SenderName { get; set; }
        public string SenderDisplayName { get; set; }
        public string Color { get; set; }
        public bool IsBroadcaster { get; set; }
        public bool IsModerator { get; set; }
        public bool IsSubscriber { get; set; }
        public bool IsVip { get; set; }
        public string Content { get; set; }
    }
}
