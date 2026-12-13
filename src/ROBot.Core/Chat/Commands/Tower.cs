using RavenBot.Core.Handlers;
using ROBot.Core.Chat.Twitch;
using ROBot.Core.GameServer;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ROBot.Core.Chat.Commands
{
    /// <summary>
    ///     The tower (the game's docs/tower-design.md; floors and parts: docs/tower-worlds-proposal.md sections 12 and
    ///     13): sends "tower_command" with what came after !tower; the game answers.
    /// </summary>
    public class Tower : ChatCommandHandler
    {
        public override string Category => "Events";
        public override string Description => "The tower: a climb the whole stream makes together. It has floors, each a world with its own town, and every floor has parts. On its own !tower takes you to the part the climb is on, or to the town where everyone waits between parts (you keep training there); !tower leave takes you back to your training. A part has objectives that count by themselves while the stream plays (its monsters defeated, materials gathered wherever you train, hidden things found); then its mini boss can be challenged with !tower boss (the streamer or a moderator can skip the countdown with !tower boss now; a knocked out player recovers and comes back into the fight), and the last part's floor boss opens the next floor. After a clear everyone rests in the town until !tower climb takes them up. A part the stream has cleared stays open to train on: !tower part <number> takes only you there (a part of the floor you are on; !tower 1-3 names the floor too, !tower floor <number> goes to a floor's latest part), and !tower brings you back to the climb. Up to three parts are open at once. The streamer or a moderator decides for everyone at once, or players in the tower vote: !tower boss, !tower climb, !tower all part <number> (everyone goes to that part; !tower all alone brings everyone back to the climb) and !tower close (everyone out for now). !tower info shows the floor and part, its objectives and the boss; !tower map shows the floor's map in the game. A boss the stream has beaten comes back after a while (30 minutes, an hour for every fifth part, two hours for a floor boss) and can be fought again on its part with !tower boss, for a smaller reward; a Tower Boss Scroll calls every beaten boss back at once (!tower scroll, from anywhere). Every won fight is timed: !tower records shows the stream's fastest kills, !tower records 1-10 one boss's beside the world's. !tower rush is a boss rush: the climbing group fights the stream's beaten bosses one after another, lowest part first (!tower rush 4 for floor 4's, !tower rush 3-1 4-10 for a range, !tower rush all for every one; !tower rush stop ends it, !tower rush info shows where it is). The tower can also go on by itself (a setting, on by default): the climb's boss is called on its own two minutes after its objectives are done, and everyone in the town climbs on after a short break; !tower wait asks for five more minutes (the streamer or a moderator holds it, !tower wait off lets it go on). !auto tower on takes you into the tower whenever someone in the stream climbs (free).";
        public override string UsageExample => "!tower, !tower leave, !tower boss, !tower climb, !tower close, !tower boss now, !tower part 3, !tower 1-3, !tower floor 1, !tower all part 3, !tower all, !tower map, !tower info, !tower scroll, !tower records, !tower records 1-10, !tower rush, !tower rush 4, !tower rush 3-1 4-10, !tower rush stop, !tower wait, !tower auto on";
        public override IReadOnlyList<ChatCommandInput> Inputs { get; } = new List<ChatCommandInput>
        {
            ChatCommandInput.Create("action", "leave, boss, climb, close, part, floor, all, town, rest, talk, map, info, scroll, records, rush, wait or auto, or a place such as 1-3; leave it out to join the climb.", "leave", "boss", "climb", "close", "part", "floor", "all", "town", "rest", "talk", "map", "info", "scroll", "records", "rush", "wait", "auto").NotRequired(),
        };

        public override async Task HandleAsync(IBotServer game, IChatCommandClient chat, ICommand cmd)
        {
            var session = game.GetSession(cmd.Channel);
            if (session == null) return;
            var connection = game.GetConnection(session);
            if (connection == null) return;
            var player = session.Get(cmd);
            if (player == null) return;
            await connection[cmd].TowerAsync(player, (cmd.Arguments ?? string.Empty).Trim());
        }
    }
}
