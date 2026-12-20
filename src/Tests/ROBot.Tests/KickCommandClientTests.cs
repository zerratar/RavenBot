using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenBot.Core.Handlers;
using RavenBot.Core.Net;
using RavenBot.Core.Ravenfall;
using RavenBot.Core.Ravenfall.Models;
using ROBot.Core;
using ROBot.Core.Chat;
using ROBot.Core.Chat.Kick;
using ROBot.Core.Chat.Twitch;
using ROBot.Core.GameServer;
using Shinobytes.Core;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using TwitchLib.Client.Models;
using TwitchLib.PubSub.Events;

namespace ROBot.Tests
{
    [TestClass]
    public class KickCommandClientTests
    {
        private static readonly Guid Streamer = Guid.NewGuid();

        private FakeServer server;
        private FakeController controller;
        private RecordingKickClient kick;
        private MessageBus bus;
        private UserSettingsManager settings;

        [TestInitialize]
        public void Setup()
        {
            server = new FakeServer();
            server.Sessions.Add(new FakeSession("zerratar", Streamer));
            controller = new FakeController();
            bus = new MessageBus();
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kick-test-settings-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            settings = new UserSettingsManager(dir);
            kick = new RecordingKickClient(server, bus, settings, controller);
        }

        private static KickChatMessage Msg(string content, string flags = "", string id = null, string token = "tok-1") => new KickChatMessage
        {
            StreamerUserId = Streamer,
            AccessToken = token,
            BroadcasterId = "880000222",
            MessageId = id ?? Guid.NewGuid().ToString(),
            SenderId = "555001",
            SenderName = "kickviewer",
            SenderDisplayName = "KickViewer",
            Color = "#FF5733",
            IsModerator = flags.Contains('m'),
            IsSubscriber = flags.Contains('s'),
            Content = content,
        };

        private async Task<List<(string Token, string Content, string ReplyTo)>> SentAsync(int expected)
        {
            for (var i = 0; i < 100 && kick.Sent.Count < expected; ++i) await Task.Delay(50);
            await Task.Delay(100);
            return kick.Sent.ToList();
        }

        [TestMethod]
        public async Task CommandRunsTheSameHandlerAsTwitch()
        {
            var id = Guid.NewGuid().ToString();
            await kick.HandleAsync(Msg("!join 2", "ms", id));

            Assert.AreEqual(1, controller.Handled.Count);
            var cmd = controller.Handled[0];
            Assert.AreEqual("join", cmd.Command);
            Assert.AreEqual("2", cmd.Arguments);
            Assert.AreEqual("kick", cmd.Sender.Platform);
            Assert.AreEqual("555001", cmd.Sender.UserId);
            Assert.AreEqual("kickviewer", cmd.Sender.Username);
            Assert.AreEqual("KickViewer", cmd.Sender.DisplayName);
            Assert.IsTrue(cmd.Sender.IsModerator);
            Assert.IsTrue(cmd.Sender.IsSubscriber);
            Assert.IsFalse(cmd.Sender.IsBroadcaster);
            Assert.AreEqual("zerratar", cmd.Channel.Name);
            Assert.AreEqual(0UL, cmd.Channel.Id);
            Assert.AreEqual(id, cmd.CorrelationId);

            // the handler answered: it goes to Kick as a reply to the player's message, with the streamer's token
            var sent = await SentAsync(1);
            Assert.AreEqual(1, sent.Count);
            Assert.AreEqual("tok-1", sent[0].Token);
            Assert.AreEqual("joined: join 2", sent[0].Content);
            Assert.AreEqual(id, sent[0].ReplyTo);
        }

        // XTERMY's own character was in his game under Twitch (xtermy81): from Kick, !join said "already playing" (the
        // server knows the link) and !leave said "not playing" (the game looked for the Kick id and the Kick name)
        [TestMethod]
        public async Task LinkedKickLoginGoesByTheAccountName()
        {
            var account = Guid.NewGuid();
            settings.Set(account, "ravenfall_id", account.ToString());
            settings.Set(account, "ravenfall_name", "XTermy81");
            settings.Set(account, "kick_id", "555001");

            await kick.HandleAsync(Msg("!join"));
            Assert.AreEqual(1, controller.Handled.Count);
            var cmd = controller.Handled[0];
            Assert.AreEqual("xtermy81", cmd.Sender.Username);
            Assert.AreEqual("kick", cmd.Sender.Platform);
            Assert.AreEqual("555001", cmd.Sender.UserId);
            Assert.AreEqual("KickViewer", cmd.Sender.DisplayName);
        }

        // the game warned "Not in your chat" with a Twitch icon for a streamer on Kick only (XTERMY, his Twitch suspended):
        // a Kick token for a running game now counts as being in chat, kept apart from the Twitch state
        [TestMethod]
        public async Task KickChatIsKeptAsItsOwnChannelState()
        {
            RavenBot.Core.Chat.Twitch.ChannelStates.Set(new RavenBot.Core.Chat.Twitch.ChannelStateChangedEvent("twitch", "zerratar", false, null));
            var start = Msg(null);
            await kick.HandleAsync(start);

            Assert.IsTrue(RavenBot.Core.Chat.Twitch.ChannelStates.TryGet("kick", "zerratar", out var k));
            Assert.IsTrue(k.InChannel);
            Assert.IsTrue(RavenBot.Core.Chat.Twitch.ChannelStates.TryGet("zerratar", out var t));
            Assert.IsFalse(t.InChannel);
            Assert.AreEqual("twitch", t.Platform);
        }

        [TestMethod]
        public async Task UnknownCommandsAndOtherSessionsAreIgnored()
        {
            await kick.HandleAsync(Msg("!notacommand"));
            var other = Msg("!join");
            other.StreamerUserId = Guid.NewGuid();
            await kick.HandleAsync(other);
            Assert.AreEqual(0, controller.Handled.Count);
            Assert.AreEqual(0, (await SentAsync(0)).Count);
        }

        [TestMethod]
        public async Task GameMessagesGoToKickOnlyForKickPlayersAndEveryone()
        {
            await kick.HandleAsync(Msg("", token: "tok-session")); // a game start only brings the token
            var session = server.Sessions[0];
            var replyId = Guid.NewGuid().ToString();
            await kick.BroadcastAsync(new SessionGameMessageResponse(session, new GameMessageResponse("x",
                new GameMessageRecipent(Guid.Empty, Guid.Empty, "kick", "555001", "kickviewer"), "you found a gem", new object[0], new string[0], null, replyId)));
            await kick.BroadcastAsync(new SessionGameMessageResponse(session, new GameMessageResponse("x",
                new GameMessageRecipent(Guid.Empty, Guid.Empty, "twitch", "1", "someone"), "twitch only", new object[0], new string[0], null, "abc")));
            await kick.BroadcastAsync(new SessionGameMessageResponse(session, new GameMessageResponse("x",
                new GameMessageRecipent(Guid.Empty, Guid.Empty, "kick", "555002", "otherviewer"), "level up", new object[0], new string[0], null, null)));
            await kick.BroadcastAsync(new SessionGameMessageResponse(session, new GameMessageResponse("x",
                new GameMessageRecipent(Guid.Empty, Guid.Empty, "system", null, null), "A raid boss appeared!", new object[0], new string[0], null, null)));

            var sent = await SentAsync(3);
            Assert.AreEqual(3, sent.Count, string.Join(" | ", sent.Select(x => x.Content)));
            Assert.AreEqual("you found a gem", sent[0].Content);
            Assert.AreEqual(replyId, sent[0].ReplyTo);
            Assert.AreEqual("@otherviewer, level up", sent[1].Content);
            Assert.IsNull(sent[1].ReplyTo);
            Assert.AreEqual("A raid boss appeared!", sent[2].Content);
            Assert.IsTrue(sent.All(x => x.Token == "tok-session"));
        }

        [TestMethod]
        public async Task NothingGoesToKickBeforeATokenCame()
        {
            var session = server.Sessions[0];
            await kick.BroadcastAsync(new SessionGameMessageResponse(session, new GameMessageResponse("x",
                new GameMessageRecipent(Guid.Empty, Guid.Empty, "system", null, null), "A raid boss appeared!", new object[0], new string[0], null, null)));
            Assert.AreEqual(0, (await SentAsync(0)).Count);
        }

        [TestMethod]
        public async Task LongMessagesGoInPartsAndOnlyTheFirstIsAReply()
        {
            await kick.HandleAsync(Msg(""));
            var session = server.Sessions[0];
            var replyId = Guid.NewGuid().ToString();
            var longText = string.Join(" ", Enumerable.Repeat("Bronze Sword x3,", 60));
            await kick.BroadcastAsync(new SessionGameMessageResponse(session, new GameMessageResponse("x",
                new GameMessageRecipent(Guid.Empty, Guid.Empty, "kick", "555001", "kickviewer"), longText, new object[0], new string[0], null, replyId)));
            var sent = await SentAsync(3);
            Assert.IsTrue(sent.Count >= 2);
            Assert.IsTrue(sent.All(x => x.Content.Length <= 500));
            Assert.AreEqual(replyId, sent[0].ReplyTo);
            Assert.IsTrue(sent.Skip(1).All(x => x.ReplyTo == null));
        }

        [TestMethod]
        public async Task RateLimitedMessageIsSentAgain()
        {
            kick.Answers.Enqueue((HttpStatusCode)429);
            await kick.HandleAsync(Msg("!join"));
            var sent = await SentAsync(2);
            Assert.AreEqual(2, sent.Count, "tried, got 429, tried again");
            Assert.AreEqual(sent[0].Content, sent[1].Content);
        }

        [TestMethod]
        public async Task RefusedTokenStopsPostingUntilANewOneComes()
        {
            kick.Answers.Enqueue(HttpStatusCode.Unauthorized);
            await kick.HandleAsync(Msg("!join"));
            await SentAsync(1);
            var session = server.Sessions[0];
            await kick.BroadcastAsync(new SessionGameMessageResponse(session, new GameMessageResponse("x",
                new GameMessageRecipent(Guid.Empty, Guid.Empty, "system", null, null), "dropped", new object[0], new string[0], null, null)));
            await Task.Delay(300);
            Assert.AreEqual(1, kick.Sent.Count);

            await kick.HandleAsync(Msg("!join", token: "tok-2"));
            var sent = await SentAsync(2);
            Assert.AreEqual(2, sent.Count);
            Assert.AreEqual("tok-2", sent[1].Token);
        }

        private class RecordingKickClient : KickCommandClient
        {
            public readonly ConcurrentQueue<(string, string, string)> SentQueue = new();
            public readonly ConcurrentQueue<HttpStatusCode> Answers = new();
            public List<(string Token, string Content, string ReplyTo)> Sent => SentQueue.ToList();

            public RecordingKickClient(IBotServer game, IMessageBus bus, IUserSettingsManager settings, ITwitchCommandController controller)
                : base(NullLogger.Instance, game, bus, settings, new PlainFormatter(), new NoTransform(), controller) { }

            protected override Task<HttpStatusCode> PostAsync(string token, string content, string replyTo)
            {
                SentQueue.Enqueue((token, content, replyTo));
                return Task.FromResult(Answers.TryDequeue(out var s) ? s : HttpStatusCode.OK);
            }
        }

        private class PlainFormatter : RavenBot.Core.IChatMessageFormatter
        {
            public string Format(string message, params object[] args) => message;
            public string Format(string message, object[] args, RavenBot.Core.Templating.StringTemplateParserOption options) => message;
        }

        private class NoTransform : RavenBot.Core.IChatMessageTransformer
        {
            public Task<string> TranslateAndPersonalizeAsync(string message, string language) => Task.FromResult(message);
            public Task<string> TranslateAsync(string message, string language) => Task.FromResult(message);
            public Task<string> PersonalizeAsync(string message) => Task.FromResult(message);
        }

        private class JoinHandler : ChatCommandHandler
        {
            private readonly FakeController owner;
            public JoinHandler(FakeController owner) { this.owner = owner; }
            public override async Task HandleAsync(IBotServer game, IChatCommandClient chat, ICommand cmd)
            {
                owner.Handled.Add(cmd);
                await chat.SendReplyAsync(cmd, "joined: " + cmd.Command + (string.IsNullOrEmpty(cmd.Arguments) ? "" : " " + cmd.Arguments));
            }
        }

        private class FakeController : ITwitchCommandController
        {
            public readonly List<ICommand> Handled = new();
            public ICollection<Type> RegisteredCommandHandlers => new List<Type>();
            public IChatCommandHandler GetHandler(string cmd) => cmd == "join" ? new JoinHandler(this) : null;
            public Task<bool> HandleAsync(IBotServer game, IChatCommandClient chat, ChatCommand cmd, ChatMessage msg) => throw new NotImplementedException();
            public Task<bool> HandleAsync(IBotServer game, IChatCommandClient chat, ChatMessage msg) => throw new NotImplementedException();
            public Task<bool> HandleAsync(IBotServer game, IChatCommandClient chat, OnChannelPointsRewardRedeemedArgs reward) => throw new NotImplementedException();
        }

        private class FakeServer : IBotServer
        {
            public readonly List<IGameSession> Sessions = new();
            public void Start() { }
            public void Dispose() { }
            public IReadOnlyList<IRavenfallConnection> AllConnections() => new List<IRavenfallConnection>();
            public IGameSession GetSession(ICommandChannel channel)
            {
                var s = Sessions.FirstOrDefault(x => x.Name.Equals(channel.Name, StringComparison.OrdinalIgnoreCase));
                if (s != null) s.Channel = channel;
                return s;
            }
            public IGameSession GetSessionByUserId(Guid ravenfallUserId) => Sessions.FirstOrDefault(x => x.RavenfallUserId == ravenfallUserId);
            public void OnClientDisconnected(IRavenfallConnection connection) { }
            public IRavenfallConnection GetConnection(IGameSession session) => null;
            public IRavenfallConnection GetConnectionByUserId(Guid ravenfallUserId) => null;
            public bool EnqueuePendingRequest(Guid ravenfallUserId, string request) => false;
        }

        private class FakeSession : IGameSession
        {
            private readonly List<User> users = new();
            public FakeSession(string name, Guid userId) { Name = name; RavenfallUserId = userId; Id = Guid.NewGuid(); }
            public Guid Id { get; }
            public Guid RavenfallUserId { get; set; }
            public ICommandChannel Channel { get; set; }
            public User Owner { get; set; }
            public string Name { get; set; }
            public DateTime Created => DateTime.UtcNow;
            public int UserCount => users.Count;
            public User GetBroadcaster() => Owner;
            public User Get(string twitchId) => users.FirstOrDefault(x => x.PlatformId == twitchId);
            public User GetUserByName(string username) => users.FirstOrDefault(x => x.Username == username);
            public User Get(ICommandSender user)
            {
                var u = users.FirstOrDefault(x => x.PlatformId == user.UserId && x.Platform == user.Platform);
                if (u == null) users.Add(u = new User { Platform = user.Platform, PlatformId = user.UserId, Username = user.Username });
                return u;
            }
            public User Join(ICommandSender user, string identifier = "1") => Get(user);
            public User Get(ICommand cmd) => Get(cmd.Sender);
            public bool Contains(string userId) => Get(userId) != null;
            public bool ContainsUsername(string username) => GetUserByName(username) != null;
            public void Leave(string userId) { }
        }
    }
}
