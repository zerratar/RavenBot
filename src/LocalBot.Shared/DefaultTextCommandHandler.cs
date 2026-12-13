using RavenBot.Core;
using RavenBot.Core.Handlers;
using RavenBot.Core.Ravenfall.Commands;
using Shinobytes.Core;

namespace RavenBot
{
    public class DefaultTextCommandHandler : TextCommandHandler
    {
        public DefaultTextCommandHandler(IoC ioc)
            : base(ioc)
        {
            var commandBindingProvider = ioc.Resolve<ICommandBindingProvider>();
#if DEBUG
            Register<DropEventCommandProcessor>(commandBindingProvider.Get("drop"));
            Register<ForceAddPlayerCommandProcessor>(commandBindingProvider.Get("add"));
#endif
            Register<RavenfallInfoCommandProcessor>(commandBindingProvider.Get("ravenfall"));
            Register<AppearanceCommandProcessor>(commandBindingProvider.Get("appearance"));//, "looks");
            Register<StatsCommandProcessor>(commandBindingProvider.Get("stats", "skills"));//, "status");
            Register<EquipmentCommandProcessor>(commandBindingProvider.Get("eq", "equipment"));

            Register<ResourcesCommandProcessor>(commandBindingProvider.Get("coins", "gold", "res", "resources", "resource"));
            Register<TownResourcesCommandProcessor>(commandBindingProvider.Get("townres", "townresources"));
            Register<HighestSkillCommandProcessor>(commandBindingProvider.Get("highest", "top"));//, "top");
            Register<HighscoreSkillCommandProcessor>(commandBindingProvider.Get("leaderboard", "highscore", "hs"));
            Register<DungeonCommandProcessor>(commandBindingProvider.Get("dungeon"));
            Register<AutoCommandProcessor>(commandBindingProvider.Get("auto"));

            Register<ClanCommandProcessor>(commandBindingProvider.Get("clan"));

            Register<DuelCommandProcessor>(commandBindingProvider.Get("duel"));//, "fight");
            Register<KickCommandProcessor>(commandBindingProvider.Get("kick"));//);
            Register<ArenaCommandProcessor>(commandBindingProvider.Get("arena"));
            Register<CraftCommandProcessor>(commandBindingProvider.Get("craft"));

            Register<BrewCommandProcessor>(commandBindingProvider.Get("brew", "conjure", "alchemise", "alchemize"));
            Register<CookCommandProcessor>(commandBindingProvider.Get("cook", "prepare"));

            Register<GatherCommandProcessor>(commandBindingProvider.Get("gather"));
            Register<MineCommandProcessor>(commandBindingProvider.Get("mine"));
            Register<FarmCommandProcessor>(commandBindingProvider.Get("farm"));
            Register<ChopCommandProcessor>(commandBindingProvider.Get("chop"));
            Register<FishCommandProcessor>(commandBindingProvider.Get("fish"));

            Register<JoinCommandProcessor>(commandBindingProvider.Get("join"));//, "play");

            Register<UnstuckCommandProcessor>(commandBindingProvider.Get("unstuck", "stuck"));

            Register<LeaveCommandProcessor>(commandBindingProvider.Get("leave"));//, "exit", "quit") ;
            Register<IslandInfoCommandProcessor>(commandBindingProvider.Get("where", "island"));
            Register<TrainingInfoCommandProcessor>(commandBindingProvider.Get("training"));//"skill", "training"); 
            Register<LootCommandProcessor>(commandBindingProvider.Get("loot"));

            Register<VendorItemCommandProcessor>(commandBindingProvider.Get("vendor"));
            Register<DisenchantItemCommandProcessor>(commandBindingProvider.Get("disenchant"));

            Register<GiftItemCommandProcessor>(commandBindingProvider.Get("gift"));
            Register<ValueItemCommandProcessor>(commandBindingProvider.Get("value"));
            Register<CraftRequirementCommandProcessor>(commandBindingProvider.Get("req", "requirement"));

            Register<ToggleCommandProcessor>(commandBindingProvider.Get("toggle"));
            Register<RavenfallCommandProcessor>(commandBindingProvider.Get("rpg"));
            Register<ObserveCommandProcessor>(commandBindingProvider.Get("show"));//"observe", "show", "display");
            Register<SendItemCommandProcessor>(commandBindingProvider.Get("send", "transfer"));
            Register<MonsterCommandProcessor>(commandBindingProvider.Get("monster"));

            Register<TinyPlayerCommandProcessor>(commandBindingProvider.Get("small"));
            Register<GiantPlayerCommandProcessor>(commandBindingProvider.Get("big"));

            Register<SetDayCommandProcessor>(commandBindingProvider.Get("day"));
            Register<SetNightCommandProcessor>(commandBindingProvider.Get("night"));
            Register<WeatherCommandProcessor>(commandBindingProvider.Get("weather"));

            Register<TravelCommandProcessor>(commandBindingProvider.Get("travel"));
            Register<PlayerCountCommandProcessor>(commandBindingProvider.Get("online"));//, "players");

            Register<PetCommandProcessor>(commandBindingProvider.Get("pet"));
            Register<MultiplierCommandProcessor>(commandBindingProvider.Get("multiplier"));
            //Register<ReloadCommandProcessor>(commandBindingProvider.Get("reload"));
            //Register<UpdateCommandProcessor>(commandBindingProvider.Get("update"));
            //Register<RestartCommandProcessor>(commandBindingProvider.Get("restart"));

            Register<UnequipCommandProcessor>(commandBindingProvider.Get("unequip"));
            Register<EquipCommandProcessor>(commandBindingProvider.Get("equip"));
            Register<EnchantCommandProcessor>(commandBindingProvider.Get("enchant"));

            Register<RaidCommandProcessor>(commandBindingProvider.Get("raid", "raidwar"));

            Register<DiaperModeProcessor>(commandBindingProvider.Get("diaper"));

            Register<InspectCommandProcessor>(commandBindingProvider.Get("inspect"));
            Register<ScrollsCommandProcessor>(commandBindingProvider.Get("scrolls"));
            Register<UseExpMultiplierScrollProcessor>(commandBindingProvider.Get("exp"));

            Register<ExamineItemProcessor>(commandBindingProvider.Get("examine"));
            Register<StatusCommandProcessor>(commandBindingProvider.Get("status", "effects"));
            Register<UseItemProcessor>(commandBindingProvider.Get("use", "consume", "eat", "drink"));
            Register<TeleportProcessor>(commandBindingProvider.Get("teleport"));

            Register<ToggleItemRequirementsProcessor>("!noitemreq");
            Register<ExpMultiplierProcessor>("!exp");
            Register<ExpMultiplierLimitProcessor>("!explimit");

            Register<StreamerTokenReedeemProcessor>(commandBindingProvider.Get("claim", "redeem"));
            Register<StreamerTokenProcessor>(commandBindingProvider.Get("token", "tokens"));

            Register<TradeItemCommandProcessor>(commandBindingProvider.Get("sell", "buy"));
            Register<TrainCommandProcessor>(commandBindingProvider.Get("train", "task"));
            Register<SailCommandProcessor>(commandBindingProvider.Get("sail", "disembark"));
            Register<FerryCommandProcessor>(commandBindingProvider.Get("ferry"));
            Register<MarketCommandProcessor>(commandBindingProvider.Get("market"));
            Register<HelpCommandProcessor>(commandBindingProvider.Get("help"));

            Register<OnsenCommandProcessor>(commandBindingProvider.Get("onsen", "rest"));
            Register<RestedCommandProcessor>(commandBindingProvider.Get("rested"));
            Register<VersionCommandProcessor>(commandBindingProvider.Get("version"));
            Register<ItemCountCommandProcessor>(commandBindingProvider.Get("count", "items"));
            Register<ItemUsageCommandProcessor>(commandBindingProvider.Get("usage", "uses"));

            Register<VillageCommandProcessor>(commandBindingProvider.Get("village", "town"));
            Register<VillagersCommandProcessor>(commandBindingProvider.Get("villagers", "huts"));

            Register<PubSubActivateCommandProcessor>(commandBindingProvider.Get("pubsub", "channelpointrewards"));//, "points", "rewards"));

            Register<DpsCommandProcessor>(commandBindingProvider.Get("dps", "damage", "dmg"));
            Register<UploadCommandProcessor>(commandBindingProvider.Get("upload"));

            // tavern games
            Register<TicTacToeCommandProcessor>(commandBindingProvider.Get("tictactoe", "ttt"));
            Register<RacingCommandProcessor>(commandBindingProvider.Get("race", "racing"));
            Register<QuestCommandProcessor>(commandBindingProvider.Get("quest", "quests"));
            Register<TitleCommandProcessor>(commandBindingProvider.Get("title", "titles"));
            Register<AchievementsCommandProcessor>(commandBindingProvider.Get("achievements", "achievement"));
            Register<RavebridgeCommandProcessor>(commandBindingProvider.Get("ravebridge", "rb"));
            Register<HeroCommandProcessor>(commandBindingProvider.Get("hero"));
            Register<ShopCommandProcessor>(commandBindingProvider.Get("shop", "shelves"));
            Register<DecorCommandProcessor>(commandBindingProvider.Get("decor"));
            Register<BoatCommandProcessor>(commandBindingProvider.Get("boat"));
            Register<SkillTreeCommandProcessor>(commandBindingProvider.Get("tree", "skilltree", "talents"));
            Register<LearnCommandProcessor>(commandBindingProvider.Get("learn"));
            Register<LoadoutCommandProcessor>(commandBindingProvider.Get("loadout"));
            Register<RespecCommandProcessor>(commandBindingProvider.Get("respec"));
            Register<GemsCommandProcessor>(commandBindingProvider.Get("gems", "gem"));
            Register<SocketCommandProcessor>(commandBindingProvider.Get("socket"));
            Register<UnsocketCommandProcessor>(commandBindingProvider.Get("unsocket"));
            Register<PetsCommandProcessor>(commandBindingProvider.Get("pets", "battlepet"));
            Register<TameCommandProcessor>(commandBindingProvider.Get("tame"));
            Register<OutfitCommandProcessor>(commandBindingProvider.Get("outfit", "outfits"));
            Register<SkinCommandProcessor>(commandBindingProvider.Get("skin", "skins"));
            Register<TowerCommandProcessor>(commandBindingProvider.Get("tower"));
            Register<DigCommandProcessor>(commandBindingProvider.Get("dig"));
            Register<BananaCommandProcessor>(commandBindingProvider.Get("banana", "bananas"));
            Register<RegattaCommandProcessor>(commandBindingProvider.Get("regatta"));
            Register<PiratesCommandProcessor>(commandBindingProvider.Get("pirates", "pirate"));

            commandBindingProvider.EnsureBindingsFile();
        }
    }
}
