using RavenBot.Core.Handlers;
using ROBot.Core.Chat.Twitch;
using ROBot.Core.GameServer;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ROBot.Core.Chat.Commands
{
    /// <summary>
    ///     Looks (the game's docs/event-cosmetics-and-pets-design.md): a look item has no stats and goes over what is worn in
    ///     its slot. !skin sends "skin_command" with what came after it; the game answers. Games with looks (after 0.9.8.3a) read it.
    /// </summary>
    public class Skin : ChatCommandHandler
    {
        public override string Category => "Items";
        public override string Description => "Looks have no stats and go over what you wear in their slot, and they stay when you change gear there. Alone, lists the looks you wear; a look's name puts it on (as !equip does); off and a slot takes the look there off, back into your bag.";
        public override string UsageExample => "!skin, !skin santa coat, !skin off chest";
        public override IReadOnlyList<ChatCommandInput> Inputs { get; } = new List<ChatCommandInput>
        {
            ChatCommandInput.Create("look", "A look you have (santa coat, candy cane), or off and a slot (head, chest, legs, hands, feet, weapon, off-hand, amulet).", "off").NotRequired(),
        };

        public override async Task HandleAsync(IBotServer game, IChatCommandClient chat, ICommand cmd)
        {
            var session = game.GetSession(cmd.Channel);
            if (session == null) return;
            var connection = game.GetConnection(session);
            if (connection == null) return;
            var player = session.Get(cmd);
            if (player == null) return;
            await connection[cmd].SkinAsync(player, (cmd.Arguments ?? string.Empty).Trim());
        }
    }

    public class Skins : Skin { }
}
