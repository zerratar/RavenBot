using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using RavenBot.Core.Chat.Twitch;
using RavenBot.Core.Handlers;
using RavenBot.Core.Ravenfall;
using RavenBot.Core.Ravenfall.Models;
using ROBot.Core.Chat.Twitch;
using ROBot.Core.GameServer;
using Shinobytes.Core;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace ROBot.Core.Chat.Kick
{
    /// <summary>
    ///     Kick chat for the hosted bot. Kick has no chat connection to open (only webhooks), so RavenNest takes Kick's
    ///     webhook and hands each message to us with the streamer's Kick token (KickChatPacketHandler). Commands run
    ///     through the same handlers as Twitch; answers go to Kick's chat API as the app's bot, into the streamer's chat.
    /// </summary>
    public class KickCommandClient : IKickCommandClient
    {
        private const string ChatUrl = "https://api.kick.com/public/v1/chat";
        // Kick takes up to 500 characters; the splitter keeps a part under this
        private const int MaxMessageLength = 499;
        // Kick does not say how fast a bot may post; one per second per channel, and back off on a 429
        private static readonly TimeSpan SendGap = TimeSpan.FromMilliseconds(1100);

        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        private readonly ILogger logger;
        private readonly IBotServer game;
        private readonly IUserSettingsManager settingsManager;
        private readonly RavenBot.Core.IChatMessageFormatter messageFormatter;
        private readonly RavenBot.Core.IChatMessageTransformer messageTransformer;
        private readonly ITwitchCommandController commands;
        private readonly IMessageBusSubscription broadcastSubscription;
        private readonly ConcurrentDictionary<Guid, KickChannelState> channels = new();
        private bool disposed;

        public KickCommandClient(
            ILogger logger,
            IBotServer game,
            IMessageBus messageBus,
            IUserSettingsManager settingsManager,
            RavenBot.Core.IChatMessageFormatter messageFormatter,
            RavenBot.Core.IChatMessageTransformer messageTransformer,
            ITwitchCommandController commands)
        {
            this.logger = logger;
            this.game = game;
            this.settingsManager = settingsManager;
            this.messageFormatter = messageFormatter;
            this.messageTransformer = messageTransformer;
            this.commands = commands;
            broadcastSubscription = messageBus.Subscribe<SessionGameMessageResponse>(MessageBus.Broadcast, BroadcastAsync);
        }

        public Task StartAsync() => Task.CompletedTask;
        public void Stop() { }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { broadcastSubscription?.Unsubscribe(); } catch { }
        }

        public async Task HandleAsync(KickChatMessage msg)
        {
            if (msg == null || msg.StreamerUserId == Guid.Empty) return;

            var state = channels.GetOrAdd(msg.StreamerUserId, id => new KickChannelState(id));
            state.Token = msg.AccessToken;
            state.TokenRefused = false;
            state.LastChat = DateTime.UtcNow;

            var session = game.GetSessionByUserId(msg.StreamerUserId);

            // the game shows "Not in your chat" until it hears that some chat reaches it; Kick chat does now
            if (session != null) await AnnounceKickChatAsync(session, state);

            // no text: RavenNest only brings the token (a game started with Kick chat on), so game messages reach Kick
            // before anybody there has typed
            if (string.IsNullOrWhiteSpace(msg.Content)) return;
            if (session == null)
            {
                // the server only passes chat on while the streamer's game runs, so this should be rare: a game that has
                // not reached the bot (a local bot, or just after a restart)
                if (msg.Content.TrimStart().StartsWith("!"))
                    logger.LogWarning("[KICK] Command dropped, no game session here for " + msg.StreamerUserId + " (From: " + msg.SenderName + ")");
                return;
            }

            try
            {
                var content = msg.Content.Trim();
                if (!content.StartsWith("!"))
                {
                    // plain chat: the game shows it over the player's head, like Twitch chat
                    var player = session.Get(msg.SenderId);
                    if (player != null && player.Platform == "kick" && !string.IsNullOrEmpty(player.Username))
                    {
                        var connection = game.GetConnection(session);
                        if (connection != null) await connection[msg.MessageId].SendChatMessageAsync(player, content);
                    }
                    return;
                }

                var settings = settingsManager.Get(msg.SenderId, "kick");
                var ravenfallName = settings != null && settings.HasValues ? settings.RavenfallUserName : null;
                var cmd = new KickCommand(msg, session.Name, settings?.IsAdministrator ?? false, settings?.IsModerator ?? false, ravenfallName);
                if (string.IsNullOrEmpty(cmd.Command)) return;

                var handler = commands.GetHandler(cmd.Command);
                if (handler == null) return;

                session.Get(cmd);
                logger.LogDebug("[KICK] Command (Session: " + session.Name + " Command: " + cmd.Command + " From: " + msg.SenderName + ")");
                await handler.HandleAsync(game, this, cmd);
            }
            catch (Exception exc)
            {
                logger.LogError("[KICK] Error handling a chat message (Session: " + session.Name + "): " + exc);
            }
        }

        public async Task BroadcastAsync(SessionGameMessageResponse cmd)
        {
            var session = cmd?.Session;
            var message = cmd?.Message;
            if (session == null || message?.Recipent == null) return;
            if (!channels.TryGetValue(session.RavenfallUserId, out var state) || !state.CanSend) return;

            if (message.Recipent.Platform == "system")
            {
                // messages for everyone (a raid starts, a gate opens) go to every chat of the stream
                await SendAsync(state, Format(message.Format, message.Args), null);
                return;
            }

            if (message.Recipent.Platform == "kick")
            {
                var text = Format(message.Format, message.Args);
                if (!IsKickMessageId(message.CorrelationId) && !string.IsNullOrEmpty(message.Recipent.PlatformUserName) && !string.IsNullOrEmpty(text))
                {
                    text = "@" + message.Recipent.PlatformUserName + ", " + text;
                }
                await SendAsync(state, text, message.CorrelationId);
            }
        }

        public async Task SendReplyAsync(ICommand command, string format, params object[] args)
        {
            var state = StateOf(command?.Channel);
            if (state == null) return;
            await SendAsync(state, Format(format, args), command.CorrelationId);
        }

        public async Task SendMessageAsync(ICommandChannel channel, string format, object[] args)
        {
            var state = StateOf(channel);
            if (state == null) return;
            await SendAsync(state, Format(format, args), null);
        }

        private KickChannelState StateOf(ICommandChannel channel)
        {
            if (channel == null) return null;
            var session = game.GetSession(channel);
            if (session == null) return null;
            return channels.TryGetValue(session.RavenfallUserId, out var s) && s.CanSend ? s : null;
        }

        private string Format(string format, object[] args)
        {
            if (string.IsNullOrWhiteSpace(format)) return null;
            return messageFormatter.Format(format, args);
        }

        private static bool IsKickMessageId(string id) => !string.IsNullOrEmpty(id) && Guid.TryParse(id, out _);

        private async Task SendAsync(KickChannelState state, string message, string replyTo)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            message = await TransformAsync(state.UserId, message);
            var parts = RavenBot.Core.MessageUtilities.SplitMessage(message, MaxMessageLength);
            for (var i = 0; i < parts.Count; ++i)
            {
                state.Queue.Enqueue(new Outgoing(parts[i], i == 0 && IsKickMessageId(replyTo) ? replyTo : null));
            }
            state.Drain(this);
        }

        private async Task<string> TransformAsync(Guid userId, string message)
        {
            try
            {
                var settings = settingsManager.Get(userId);
                var transform = settings.ChatMessageTransformation;
                if (transform == ChatMessageTransformation.TranslateAndPersonalize)
                    return await messageTransformer.TranslateAndPersonalizeAsync(message, settings.ChatBotLanguage);
                if (transform == ChatMessageTransformation.Translate)
                    return await messageTransformer.TranslateAsync(message, settings.ChatBotLanguage);
                if (transform == ChatMessageTransformation.Personalize)
                    return await messageTransformer.PersonalizeAsync(message);
            }
            catch (Exception exc)
            {
                logger.LogError("[KICK] Message transformation failed: " + exc.Message);
            }
            return message;
        }

        // one sender per channel, in order, at most one message a second; a 429 waits and tries the same message again
        private async Task SendQueueAsync(KickChannelState state)
        {
            try
            {
                while (state.Queue.TryPeek(out var next))
                {
                    if (!state.CanSend)
                    {
                        state.Queue.Clear();
                        return;
                    }

                    var wait = state.NextSend - DateTime.UtcNow;
                    if (wait > TimeSpan.Zero) await Task.Delay(wait);

                    var status = await PostAsync(state.Token, next.Content, next.ReplyTo);
                    state.NextSend = DateTime.UtcNow + SendGap;

                    if (status == (HttpStatusCode)429)
                    {
                        state.NextSend = DateTime.UtcNow + TimeSpan.FromSeconds(5);
                        continue;
                    }

                    state.Queue.TryDequeue(out _);

                    if (status == HttpStatusCode.Unauthorized || status == HttpStatusCode.Forbidden)
                    {
                        // the streamer took the permission back or the token ran out: wait for the next chat message, which
                        // brings a fresh token from RavenNest
                        state.TokenRefused = true;
                        logger.LogWarning("[KICK] Kick refused the token of " + state.UserId + " (" + (int)status + "); waiting for a new one.");
                    }
                    else if ((int)status >= 400)
                    {
                        logger.LogError("[KICK] Sending to Kick failed (" + (int)status + ") for " + state.UserId);
                    }
                }
            }
            catch (Exception exc)
            {
                logger.LogError("[KICK] Sending to Kick failed: " + exc.Message);
            }
            finally
            {
                state.Sending = 0;
                // something may have come in after the loop looked
                if (!state.Queue.IsEmpty && state.CanSend) state.Drain(this);
            }
        }

        /// <summary>Posts one message to Kick chat as the app's bot, in the channel the token belongs to.</summary>
        protected virtual async Task<HttpStatusCode> PostAsync(string token, string content, string replyTo)
        {
            var body = new JObject { ["type"] = "bot", ["content"] = content };
            if (replyTo != null) body["reply_to_message_id"] = replyTo;
            using var req = new HttpRequestMessage(HttpMethod.Post, ChatUrl);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            req.Content = new StringContent(body.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json");
            using var res = await http.SendAsync(req);
            return res.StatusCode;
        }

        private readonly record struct Outgoing(string Content, string ReplyTo);

        private async Task AnnounceKickChatAsync(IGameSession session, KickChannelState state)
        {
            try
            {
                if (string.IsNullOrEmpty(session.Name)) return;
                var kickState = new ChannelStateChangedEvent("kick", session.Name, true, null);
                ChannelStates.Set(kickState); // a game that connects later is told too (RavenfallConnection)

                var connection = game.GetConnection(session);
                if (connection == null || ReferenceEquals(state.AnnouncedTo, connection)) return;
                state.AnnouncedTo = connection;
                await connection.Api.SendChannelStateAsync("kick", session.Name, true, null);
            }
            catch (Exception exc)
            {
                logger.LogError("[KICK] Could not tell the game Kick chat is on (Session: " + session?.Name + "): " + exc.Message);
            }
        }

        private class KickChannelState
        {
            public object AnnouncedTo;
            public KickChannelState(Guid userId) { UserId = userId; }
            public Guid UserId { get; }
            public string Token;
            public bool TokenRefused;
            public DateTime LastChat;
            public DateTime NextSend;
            public int Sending;
            public readonly ConcurrentQueue<Outgoing> Queue = new();

            // posting needs a token that Kick has not refused, and Kick chat that was used lately: a stream whose Kick
            // chat went quiet for hours most likely ended there, and its game messages need not go to Kick
            public bool CanSend => !string.IsNullOrEmpty(Token) && !TokenRefused && DateTime.UtcNow - LastChat < TimeSpan.FromHours(6);

            public void Drain(KickCommandClient client)
            {
                if (System.Threading.Interlocked.CompareExchange(ref Sending, 1, 0) != 0) return;
                _ = Task.Run(() => client.SendQueueAsync(this));
            }
        }
    }
}
