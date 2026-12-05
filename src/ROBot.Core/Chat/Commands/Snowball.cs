using RavenBot.Core.Handlers;
using ROBot.Core.GameServer;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ROBot.Core.Chat.Commands
{
    /// <summary>
    ///     The winter festival's snowball fight (2026-12-05): !snowball <name> throws one of your Snowballs at another
    ///     player on your island. The game does it as "!use snowball <name>", so this is only the shorter way to say it.
    /// </summary>
    public class Snowball : ChatCommandHandler
    {
        public override string Description => "Throw a snowball at another player on your island. Snowballs come ten for a Christmas Token (!redeem snowball) during the winter festival.";
        public override string UsageExample => "!snowball zerratar";
        public override string Category => "Items";
        public override IReadOnlyList<ChatCommandInput> Inputs { get; } = new List<ChatCommandInput>
        {
            ChatCommandInput.Create("player", "Who to throw it at: a player on the same island.").Required(),
        };

        public override async Task HandleAsync(IBotServer game, IChatCommandClient chat, ICommand cmd)
        {
            var session = game.GetSession(cmd.Channel);
            if (session == null) return;
            var connection = game.GetConnection(session);
            if (connection == null) return;
            var player = session.Get(cmd);
            await connection[cmd].UseItemAsync(player, ("snowball " + (cmd.Arguments ?? "")).Trim());
        }
    }
}
