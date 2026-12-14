using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Enemies
        //
        //  EnemyDef.MeshId is an open-ended string, usually "<kind>_<theme>". Three layers turn any
        //  string into a model:
        //    1. a keyword table maps the most specific word in the id to a body plan
        //       (drone, crab, turret, wisp, manta …) — this covers every id that exists today;
        //    2. theme words (jungle, ember, frost, neon, void …) add decorations to whatever the
        //       body plan is;
        //    3. if no word is recognised, the enemy's archetype and a stable hash of the id choose
        //       a plan, so any string still gives a distinct, sensible model.
        //  Hostile machines are "corrupted cute": round, a little grumpy, with glowing accent eyes.
        //  Everything is authored at roughly unit radius, nose towards +Y, then fitted to the
        //  enemy's collision radius.
        // =========================================================================================

        private enum Plan
        {
            Drone, Glider, Bird, Robot, Crab, Turret, Launcher, Rock, Log, Islet, Creeper, Bookcase, Crate, Pod, Balloon, Dummy,
            Blob, Droplet, Dart, PaperDart, Geode, Wisp, Chime, Totem, Statue, Sentinel, Manta, Fish, Jelly, Squid, Shark, Plant,
            Flower, Mushroom, Lens, Gate, Rift, Snake, Bee, Moth, Cupcake, Lollipop, Donut, Bean, Marshmallow, Snowflake, Icicle,
            Penguin, Snowman, Saucer, Tank, Ship, Bat, Clock, Teddy, JackBox, Puppet, Pillow, Soldier, MusicBox, Gargoyle, Croc,
            Cat, Cloud, Mine, Miner, Satellite, Emitter, GumMachine, Block, Roller, Buoy, Banner, Wreck, Count
        }

        [Flags]
        private enum Theme
        {
            None = 0, Leaf = 1, Fire = 2, Ice = 4, Neon = 8, Rock = 16, Sweet = 32, Gear = 64, Wing = 128, Void = 256, Dream = 512,
            Night = 1024, Fruit = 2048, Water = 4096, Storm = 8192, Coconut = 16384, Gold = 32768
        }

        private struct Kw
        {
            public string Word; public Plan Plan; public int Weight;
            public Kw(string word, Plan plan, int weight) { Word = word; Plan = plan; Weight = weight; }
        }

        // Weight 3 = a specific thing, 2 = a kind, 1 = a vague word that only decides when nothing better is present.
        private static readonly Kw[] PlanWords =
        {
            new Kw("drone", Plan.Drone, 2), new Kw("copter", Plan.Drone, 2), new Kw("scout", Plan.Drone, 1), new Kw("bot", Plan.Drone, 1),
            new Kw("glider", Plan.Glider, 2), new Kw("thief", Plan.Glider, 2), new Kw("raider", Plan.Glider, 2), new Kw("jet", Plan.Glider, 2),
            new Kw("fighter", Plan.Glider, 1), new Kw("interceptor", Plan.Glider, 1), new Kw("wing", Plan.Glider, 1),
            new Kw("bird", Plan.Bird, 2), new Kw("toucan", Plan.Bird, 3), new Kw("hawk", Plan.Bird, 3), new Kw("eagle", Plan.Bird, 3), new Kw("parrot", Plan.Bird, 3),
            new Kw("owl", Plan.Bird, 3), new Kw("crow", Plan.Bird, 3), new Kw("raven", Plan.Bird, 3), new Kw("gull", Plan.Bird, 3), new Kw("griffin", Plan.Bird, 3),
            new Kw("phoenix", Plan.Bird, 3), new Kw("duck", Plan.Bird, 3),
            new Kw("robot", Plan.Robot, 2), new Kw("mech", Plan.Robot, 1), new Kw("enforcer", Plan.Robot, 2), new Kw("golem", Plan.Robot, 2), new Kw("titan", Plan.Robot, 2),
            new Kw("android", Plan.Robot, 2), new Kw("brute", Plan.Robot, 2), new Kw("heavy", Plan.Robot, 1),
            new Kw("crab", Plan.Crab, 3), new Kw("lobster", Plan.Crab, 3), new Kw("scorpion", Plan.Crab, 3), new Kw("spider", Plan.Crab, 3),
            new Kw("turret", Plan.Turret, 2), new Kw("cannon", Plan.Turret, 2), new Kw("gun", Plan.Turret, 2), new Kw("tower", Plan.Turret, 2), new Kw("sniper", Plan.Turret, 1),
            new Kw("launcher", Plan.Launcher, 2), new Kw("mortar", Plan.Launcher, 2), new Kw("artillery", Plan.Launcher, 2), new Kw("battery", Plan.Launcher, 2),
            new Kw("obstacle", Plan.Rock, 1), new Kw("rock", Plan.Rock, 2), new Kw("boulder", Plan.Rock, 3), new Kw("asteroid", Plan.Rock, 3), new Kw("moonlet", Plan.Rock, 3),
            new Kw("meteor", Plan.Rock, 3), new Kw("comet", Plan.Rock, 3), new Kw("debris", Plan.Rock, 2), new Kw("rubble", Plan.Rock, 2), new Kw("stone", Plan.Rock, 1),
            new Kw("log", Plan.Log, 3), new Kw("trunk", Plan.Log, 3), new Kw("barrel", Plan.Log, 3), new Kw("driftwood", Plan.Log, 3),
            new Kw("islet", Plan.Islet, 3), new Kw("island", Plan.Islet, 3), new Kw("isle", Plan.Islet, 3),
            new Kw("creeper", Plan.Creeper, 3), new Kw("bramble", Plan.Creeper, 3), new Kw("tangle", Plan.Creeper, 3), new Kw("thicket", Plan.Creeper, 3), new Kw("tumbleweed", Plan.Creeper, 3),
            new Kw("bookcase", Plan.Bookcase, 3), new Kw("bookshelf", Plan.Bookcase, 3), new Kw("book", Plan.Bookcase, 3), new Kw("library", Plan.Bookcase, 3),
            new Kw("crate", Plan.Crate, 3), new Kw("chest", Plan.Crate, 3), new Kw("cargo", Plan.Crate, 2), new Kw("container", Plan.Crate, 2),
            new Kw("pod", Plan.Pod, 2), new Kw("rescue", Plan.Pod, 3), new Kw("cage", Plan.Pod, 3), new Kw("capsule", Plan.Pod, 2),
            new Kw("balloon", Plan.Balloon, 3), new Kw("blimp", Plan.Balloon, 3), new Kw("dummy", Plan.Dummy, 3), new Kw("target", Plan.Dummy, 2), new Kw("scarecrow", Plan.Dummy, 3),
            new Kw("blob", Plan.Blob, 2), new Kw("slime", Plan.Blob, 2), new Kw("ooze", Plan.Blob, 2), new Kw("goo", Plan.Blob, 2), new Kw("jelly", Plan.Blob, 2), new Kw("pudding", Plan.Blob, 3),
            new Kw("droplet", Plan.Droplet, 3), new Kw("drop", Plan.Droplet, 2), new Kw("tear", Plan.Droplet, 2), new Kw("ember", Plan.Droplet, 1), new Kw("spark", Plan.Droplet, 1),
            new Kw("dart", Plan.Dart, 2), new Kw("needle", Plan.Dart, 2), new Kw("arrow", Plan.Dart, 2), new Kw("rocket", Plan.Dart, 2), new Kw("missile", Plan.Dart, 2),
            new Kw("torpedo", Plan.Dart, 2), new Kw("lance", Plan.Dart, 2), new Kw("stinger", Plan.Dart, 2),
            new Kw("paper", Plan.PaperDart, 3), new Kw("origami", Plan.PaperDart, 3), new Kw("kite", Plan.PaperDart, 3),
            new Kw("geode", Plan.Geode, 3), new Kw("crystal", Plan.Geode, 2), new Kw("gem", Plan.Geode, 2), new Kw("shard", Plan.Geode, 2), new Kw("prism", Plan.Geode, 2),
            new Kw("wisp", Plan.Wisp, 2), new Kw("spirit", Plan.Wisp, 2), new Kw("ghost", Plan.Wisp, 2), new Kw("phantom", Plan.Wisp, 2), new Kw("spectre", Plan.Wisp, 2),
            new Kw("hologram", Plan.Wisp, 2), new Kw("shade", Plan.Wisp, 2), new Kw("wraith", Plan.Wisp, 2), new Kw("sprite", Plan.Wisp, 2),
            new Kw("chime", Plan.Chime, 3), new Kw("bell", Plan.Chime, 3), new Kw("gong", Plan.Chime, 3),
            new Kw("totem", Plan.Totem, 3), new Kw("idol", Plan.Totem, 3), new Kw("pillar", Plan.Totem, 2), new Kw("obelisk", Plan.Totem, 3), new Kw("monolith", Plan.Totem, 3),
            new Kw("generator", Plan.Totem, 1), new Kw("statue", Plan.Statue, 3), new Kw("bust", Plan.Statue, 3), new Kw("sphinx", Plan.Statue, 3),
            new Kw("sentinel", Plan.Sentinel, 2), new Kw("guardian", Plan.Sentinel, 2), new Kw("herald", Plan.Sentinel, 2), new Kw("knight", Plan.Sentinel, 3),
            new Kw("warden", Plan.Sentinel, 2), new Kw("paladin", Plan.Sentinel, 3), new Kw("templar", Plan.Sentinel, 3), new Kw("elite", Plan.Sentinel, 1), new Kw("captain", Plan.Sentinel, 2),
            new Kw("manta", Plan.Manta, 3), new Kw("ray", Plan.Manta, 2), new Kw("stingray", Plan.Manta, 3),
            new Kw("fish", Plan.Fish, 2), new Kw("piranha", Plan.Fish, 3), new Kw("angler", Plan.Fish, 3), new Kw("puffer", Plan.Fish, 3), new Kw("seahorse", Plan.Fish, 3),
            new Kw("jellyfish", Plan.Jelly, 3), new Kw("medusa", Plan.Jelly, 3), new Kw("squid", Plan.Squid, 3), new Kw("octopus", Plan.Squid, 3), new Kw("kraken", Plan.Squid, 3),
            new Kw("nautilus", Plan.Squid, 3), new Kw("shark", Plan.Shark, 3), new Kw("whale", Plan.Shark, 3), new Kw("orca", Plan.Shark, 3), new Kw("dolphin", Plan.Shark, 3),
            new Kw("plant", Plan.Plant, 2), new Kw("snapvine", Plan.Plant, 3), new Kw("flytrap", Plan.Plant, 3), new Kw("vine", Plan.Plant, 1), new Kw("weed", Plan.Plant, 2),
            new Kw("cactus", Plan.Plant, 3), new Kw("thorn", Plan.Plant, 2), new Kw("sprout", Plan.Plant, 2),
            new Kw("flower", Plan.Flower, 3), new Kw("blossom", Plan.Flower, 3), new Kw("bloom", Plan.Flower, 3), new Kw("lotus", Plan.Flower, 3), new Kw("daisy", Plan.Flower, 3),
            new Kw("petal", Plan.Flower, 2), new Kw("mushroom", Plan.Mushroom, 3), new Kw("shroom", Plan.Mushroom, 3), new Kw("fungus", Plan.Mushroom, 3), new Kw("spore", Plan.Mushroom, 2),
            new Kw("lens", Plan.Lens, 3), new Kw("eye", Plan.Lens, 2), new Kw("orb", Plan.Lens, 2), new Kw("watcher", Plan.Lens, 2), new Kw("seer", Plan.Lens, 2), new Kw("beam", Plan.Lens, 1),
            new Kw("anchor", Plan.Gate, 3), new Kw("gate", Plan.Gate, 3), new Kw("portal", Plan.Gate, 3), new Kw("ring", Plan.Gate, 1), new Kw("pylon", Plan.Gate, 2), new Kw("beacon", Plan.Gate, 2),
            new Kw("anomaly", Plan.Rift, 3), new Kw("rift", Plan.Rift, 2), new Kw("glitch", Plan.Rift, 3), new Kw("fracture", Plan.Rift, 3), new Kw("distortion", Plan.Rift, 3),
            new Kw("snake", Plan.Snake, 3), new Kw("serpent", Plan.Snake, 3), new Kw("worm", Plan.Snake, 3), new Kw("eel", Plan.Snake, 3), new Kw("centipede", Plan.Snake, 3),
            new Kw("caterpillar", Plan.Snake, 3), new Kw("dragon", Plan.Snake, 2), new Kw("wyrm", Plan.Snake, 3),
            new Kw("bee", Plan.Bee, 3), new Kw("wasp", Plan.Bee, 3), new Kw("hornet", Plan.Bee, 3), new Kw("bug", Plan.Bee, 2), new Kw("beetle", Plan.Bee, 3), new Kw("fly", Plan.Bee, 2),
            new Kw("ladybird", Plan.Bee, 3), new Kw("firefly", Plan.Bee, 3), new Kw("mosquito", Plan.Bee, 3), new Kw("insect", Plan.Bee, 2),
            new Kw("moth", Plan.Moth, 3), new Kw("butterfly", Plan.Moth, 3),
            new Kw("cupcake", Plan.Cupcake, 3), new Kw("muffin", Plan.Cupcake, 3), new Kw("cake", Plan.Cupcake, 3), new Kw("sundae", Plan.Cupcake, 3),
            new Kw("lollipop", Plan.Lollipop, 3), new Kw("lolly", Plan.Lollipop, 3), new Kw("candy", Plan.Lollipop, 1), new Kw("sweet", Plan.Lollipop, 1),
            new Kw("donut", Plan.Donut, 3), new Kw("doughnut", Plan.Donut, 3), new Kw("bagel", Plan.Donut, 3), new Kw("pretzel", Plan.Donut, 3),
            new Kw("bean", Plan.Bean, 3), new Kw("jellybean", Plan.Bean, 3), new Kw("gummy", Plan.Bean, 3), new Kw("gumdrop", Plan.Bean, 3),
            new Kw("marshmallow", Plan.Marshmallow, 3), new Kw("mallow", Plan.Marshmallow, 3), new Kw("nougat", Plan.Marshmallow, 3), new Kw("fudge", Plan.Marshmallow, 3),
            new Kw("snowflake", Plan.Snowflake, 3), new Kw("flake", Plan.Snowflake, 3), new Kw("icicle", Plan.Icicle, 3), new Kw("ice", Plan.Icicle, 1),
            new Kw("penguin", Plan.Penguin, 3), new Kw("puffin", Plan.Penguin, 3), new Kw("snowball", Plan.Snowman, 3), new Kw("snowman", Plan.Snowman, 3), new Kw("yeti", Plan.Snowman, 3),
            new Kw("saucer", Plan.Saucer, 3), new Kw("ufo", Plan.Saucer, 3), new Kw("alien", Plan.Saucer, 2), new Kw("invader", Plan.Saucer, 2),
            new Kw("tank", Plan.Tank, 3), new Kw("crawler", Plan.Tank, 3), new Kw("rover", Plan.Tank, 3), new Kw("walker", Plan.Tank, 2), new Kw("bulldozer", Plan.Tank, 3),
            new Kw("ship", Plan.Ship, 2), new Kw("carrier", Plan.Ship, 2), new Kw("cruiser", Plan.Ship, 3), new Kw("frigate", Plan.Ship, 3), new Kw("freighter", Plan.Ship, 3),
            new Kw("barge", Plan.Ship, 3), new Kw("rogue", Plan.Ship, 1), new Kw("destroyer", Plan.Ship, 3), new Kw("gunship", Plan.Ship, 3), new Kw("submarine", Plan.Ship, 3),
            new Kw("bat", Plan.Bat, 3), new Kw("vampire", Plan.Bat, 3),
            new Kw("clock", Plan.Clock, 3), new Kw("watch", Plan.Clock, 2), new Kw("alarm", Plan.Clock, 3), new Kw("timer", Plan.Clock, 3),
            new Kw("teddy", Plan.Teddy, 3), new Kw("bear", Plan.Teddy, 3), new Kw("plush", Plan.Teddy, 3), new Kw("doll", Plan.Teddy, 3), new Kw("toy", Plan.Teddy, 1),
            new Kw("jack", Plan.JackBox, 3), new Kw("jester", Plan.JackBox, 3), new Kw("clown", Plan.JackBox, 3), new Kw("toybox", Plan.JackBox, 2),
            new Kw("puppet", Plan.Puppet, 3), new Kw("marionette", Plan.Puppet, 3),
            new Kw("pillow", Plan.Pillow, 3), new Kw("cushion", Plan.Pillow, 3), new Kw("blanket", Plan.Pillow, 3),
            new Kw("soldier", Plan.Soldier, 3), new Kw("trooper", Plan.Soldier, 3), new Kw("nutcracker", Plan.Soldier, 3), new Kw("guard", Plan.Soldier, 2),
            new Kw("musicbox", Plan.MusicBox, 3), new Kw("music", Plan.MusicBox, 2), new Kw("mender", Plan.MusicBox, 2), new Kw("organ", Plan.MusicBox, 3), new Kw("drum", Plan.MusicBox, 3),
            new Kw("gargoyle", Plan.Gargoyle, 3), new Kw("imp", Plan.Gargoyle, 3), new Kw("demon", Plan.Gargoyle, 3), new Kw("fiend", Plan.Gargoyle, 3),
            new Kw("croc", Plan.Croc, 3), new Kw("gator", Plan.Croc, 3), new Kw("alligator", Plan.Croc, 3), new Kw("lizard", Plan.Croc, 3), new Kw("dino", Plan.Croc, 3), new Kw("salamander", Plan.Croc, 3),
            new Kw("pouncer", Plan.Cat, 3), new Kw("cat", Plan.Cat, 3), new Kw("jaguar", Plan.Cat, 3), new Kw("panther", Plan.Cat, 3), new Kw("tiger", Plan.Cat, 3), new Kw("fox", Plan.Cat, 3),
            new Kw("wolf", Plan.Cat, 3), new Kw("hound", Plan.Cat, 3), new Kw("lynx", Plan.Cat, 3), new Kw("animal", Plan.Cat, 2), new Kw("beast", Plan.Cat, 2), new Kw("lurker", Plan.Cat, 2),
            new Kw("cloud", Plan.Cloud, 3), new Kw("nimbus", Plan.Cloud, 3), new Kw("fog", Plan.Cloud, 3), new Kw("mist", Plan.Cloud, 3), new Kw("puff", Plan.Cloud, 2),
            new Kw("mine", Plan.Mine, 3), new Kw("bomb", Plan.Mine, 3), new Kw("urchin", Plan.Mine, 3), new Kw("spike", Plan.Mine, 2),
            new Kw("miner", Plan.Miner, 3), new Kw("drill", Plan.Miner, 3), new Kw("borer", Plan.Miner, 3), new Kw("excavator", Plan.Miner, 3), new Kw("digger", Plan.Miner, 3),
            new Kw("satellite", Plan.Satellite, 3), new Kw("probe", Plan.Satellite, 3), new Kw("scanner", Plan.Satellite, 3), new Kw("relay", Plan.Satellite, 3),
            new Kw("shield", Plan.Emitter, 3), new Kw("barrier", Plan.Emitter, 3), new Kw("projector", Plan.Emitter, 3), new Kw("emitter", Plan.Emitter, 3), new Kw("aegis", Plan.Emitter, 3),
            new Kw("machine", Plan.GumMachine, 3), new Kw("dispenser", Plan.GumMachine, 3), new Kw("gumball", Plan.GumMachine, 2), new Kw("vending", Plan.GumMachine, 3),
            new Kw("block", Plan.Block, 3), new Kw("dice", Plan.Block, 3), new Kw("cube", Plan.Block, 3), new Kw("brick", Plan.Block, 3),
            new Kw("roller", Plan.Roller, 3), new Kw("jawbreaker", Plan.Roller, 3), new Kw("gobstopper", Plan.Roller, 3), new Kw("marble", Plan.Roller, 3), new Kw("ball", Plan.Roller, 2),
            new Kw("buoy", Plan.Buoy, 3), new Kw("float", Plan.Buoy, 2), new Kw("lighthouse", Plan.Buoy, 3),
            new Kw("banner", Plan.Banner, 3), new Kw("flag", Plan.Banner, 3), new Kw("standard", Plan.Banner, 3), new Kw("pennant", Plan.Banner, 3),
            new Kw("station", Plan.Wreck, 3), new Kw("wreck", Plan.Wreck, 3), new Kw("scrap", Plan.Wreck, 3), new Kw("hull", Plan.Wreck, 3), new Kw("derelict", Plan.Wreck, 3),
            new Kw("junk", Plan.Wreck, 3), new Kw("sentry", Plan.Lens, 2), new Kw("seal", Plan.Gate, 2), new Kw("rune", Plan.Gate, 2), new Kw("sigil", Plan.Gate, 2),
            new Kw("glyph", Plan.Gate, 2), new Kw("mining", Plan.Miner, 3), new Kw("marksman", Plan.Wisp, 1)
        };

        private struct Tw
        {
            public string Word; public Theme Theme;
            public Tw(string word, Theme theme) { Word = word; Theme = theme; }
        }

        private static readonly Tw[] ThemeWords =
        {
            new Tw("jungle", Theme.Leaf), new Tw("forest", Theme.Leaf), new Tw("leaf", Theme.Leaf), new Tw("palm", Theme.Leaf), new Tw("canopy", Theme.Leaf), new Tw("vine", Theme.Leaf),
            new Tw("seed", Theme.Leaf), new Tw("emerald", Theme.Leaf), new Tw("amazon", Theme.Leaf), new Tw("moss", Theme.Leaf), new Tw("bamboo", Theme.Leaf), new Tw("verdant", Theme.Leaf),
            new Tw("ember", Theme.Fire), new Tw("fire", Theme.Fire), new Tw("flame", Theme.Fire), new Tw("magma", Theme.Fire), new Tw("lava", Theme.Fire), new Tw("cinder", Theme.Fire),
            new Tw("pyro", Theme.Fire), new Tw("inferno", Theme.Fire), new Tw("volcan", Theme.Fire), new Tw("blaze", Theme.Fire), new Tw("molten", Theme.Fire),
            new Tw("frost", Theme.Ice), new Tw("ice", Theme.Ice), new Tw("snow", Theme.Ice), new Tw("frozen", Theme.Ice), new Tw("aurora", Theme.Ice), new Tw("glacier", Theme.Ice),
            new Tw("arctic", Theme.Ice), new Tw("icy", Theme.Ice), new Tw("chill", Theme.Ice),
            new Tw("cyber", Theme.Neon), new Tw("neon", Theme.Neon), new Tw("holo", Theme.Neon), new Tw("laser", Theme.Neon), new Tw("security", Theme.Neon), new Tw("circuit", Theme.Neon),
            new Tw("digital", Theme.Neon), new Tw("pixel", Theme.Neon), new Tw("techno", Theme.Neon), new Tw("data", Theme.Neon),
            new Tw("asteroid", Theme.Rock), new Tw("stone", Theme.Rock), new Tw("rock", Theme.Rock), new Tw("obsidian", Theme.Rock), new Tw("rubble", Theme.Rock), new Tw("basalt", Theme.Rock),
            new Tw("granite", Theme.Rock), new Tw("mining", Theme.Rock),
            new Tw("candy", Theme.Sweet), new Tw("sugar", Theme.Sweet), new Tw("choc", Theme.Sweet), new Tw("berry", Theme.Sweet), new Tw("cream", Theme.Sweet), new Tw("sprinkle", Theme.Sweet),
            new Tw("caramel", Theme.Sweet), new Tw("toffee", Theme.Sweet), new Tw("frosting", Theme.Sweet), new Tw("honey", Theme.Sweet), new Tw("syrup", Theme.Sweet),
            new Tw("clockwork", Theme.Gear), new Tw("windup", Theme.Gear), new Tw("gear", Theme.Gear), new Tw("steam", Theme.Gear), new Tw("brass", Theme.Gear), new Tw("cog", Theme.Gear),
            new Tw("sky", Theme.Wing), new Tw("wind", Theme.Wing), new Tw("temple", Theme.Wing | Theme.Gold), new Tw("angel", Theme.Wing), new Tw("flying", Theme.Wing),
            new Tw("celestial", Theme.Wing | Theme.Gold), new Tw("feather", Theme.Wing), new Tw("winged", Theme.Wing), new Tw("golden", Theme.Gold), new Tw("royal", Theme.Gold),
            new Tw("void", Theme.Void), new Tw("darkmatter", Theme.Void), new Tw("graviton", Theme.Void), new Tw("gravity", Theme.Void), new Tw("wormhole", Theme.Void), new Tw("rift", Theme.Void),
            new Tw("horizon", Theme.Void), new Tw("singular", Theme.Void), new Tw("cosmic", Theme.Void), new Tw("nebula", Theme.Void), new Tw("space", Theme.Void), new Tw("astro", Theme.Void),
            new Tw("dream", Theme.Dream), new Tw("lullaby", Theme.Dream), new Tw("sleepy", Theme.Dream), new Tw("wish", Theme.Dream), new Tw("fairy", Theme.Dream), new Tw("story", Theme.Dream),
            new Tw("nightmare", Theme.Night), new Tw("dark", Theme.Night), new Tw("shadow", Theme.Night), new Tw("midnight", Theme.Night), new Tw("corrupt", Theme.Night), new Tw("cursed", Theme.Night),
            new Tw("doom", Theme.Night), new Tw("citadel", Theme.Night), new Tw("grumpy", Theme.Night), new Tw("gloom", Theme.Night), new Tw("umbra", Theme.Night), new Tw("dread", Theme.Night),
            new Tw("mirage", Theme.Dream), new Tw("diver", Theme.Water),
            new Tw("fruit", Theme.Fruit), new Tw("orange", Theme.Fruit), new Tw("citrus", Theme.Fruit), new Tw("melon", Theme.Fruit), new Tw("apple", Theme.Fruit), new Tw("cherry", Theme.Fruit),
            new Tw("banana", Theme.Fruit), new Tw("pineapple", Theme.Fruit), new Tw("coconut", Theme.Coconut),
            new Tw("ocean", Theme.Water), new Tw("bubble", Theme.Water), new Tw("sea", Theme.Water), new Tw("reef", Theme.Water), new Tw("coral", Theme.Water), new Tw("tide", Theme.Water),
            new Tw("aqua", Theme.Water), new Tw("wave", Theme.Water), new Tw("marine", Theme.Water), new Tw("deep", Theme.Water),
            new Tw("storm", Theme.Storm), new Tw("thunder", Theme.Storm), new Tw("lightning", Theme.Storm), new Tw("volt", Theme.Storm), new Tw("electric", Theme.Storm),
            new Tw("shock", Theme.Storm), new Tw("tesla", Theme.Storm), new Tw("spark", Theme.Storm)
        };

        /// <summary>Colours and variation for one enemy.</summary>
        private struct Style
        {
            public uint Main, Accent, Dark, Light, Eye, Brow, Metal, MetalDark;
            public uint Seed;
            public Theme Themes;
            public string[] T;

            public bool Is(Theme t) => (Themes & t) != 0;
            public bool Word(params string[] words) => Has(T, words);
        }

        /// <summary>Where decorations attach on a finished body plan.</summary>
        private struct Anchor
        {
            public V3 Top, Back;
            public float R;
            public bool Machine;
            public Anchor(float topY, float topZ, float backY, float backZ, float r, bool machine = true)
            {
                Top = new V3(0f, topY, topZ); Back = new V3(0f, backY, backZ); R = r; Machine = machine;
            }
        }

        private static Style StyleFor(string id, uint main, uint accent)
        {
            Style s;
            s.T = Tokens(id);
            s.Seed = Hashing.Of(id ?? "");
            s.Main = Tint.Matte(main);
            s.Accent = Tint.Matte(accent);
            s.Dark = Tint.Dark(s.Main, 0.42f);
            s.Light = Tint.Light(s.Main, 0.32f);
            uint eye = Tint.Luma(s.Accent) >= 0.3f ? s.Accent : Tint.Light(Tint.Shift(s.Main, 40f, 1.2f), 0.6f);
            s.Eye = Tint.Glow(eye, 255);
            s.Brow = Tint.Dark(s.Main, 0.62f);
            s.Metal = Tint.Steel;
            s.MetalDark = Tint.Gunmetal;
            Theme themes = Theme.None;
            for (int t = 0; t < s.T.Length; t++)
                for (int w = 0; w < ThemeWords.Length; w++)
                    if (s.T[t] == ThemeWords[w].Word || (ThemeWords[w].Word.Length >= 4 && s.T[t].Contains(ThemeWords[w].Word))) themes |= ThemeWords[w].Theme;
            s.Themes = themes;
            return s;
        }

        private static bool PlanFromWords(string[] tokens, out Plan plan)
        {
            plan = Plan.Drone;
            int best = 0;
            for (int t = 0; t < tokens.Length; t++)
            {
                for (int w = 0; w < PlanWords.Length; w++)
                {
                    Kw k = PlanWords[w];
                    bool exact = tokens[t] == k.Word;
                    bool partial = !exact && k.Word.Length >= 4 && tokens[t].Contains(k.Word);
                    if (!exact && !partial) continue;
                    int score = k.Weight * 4 + (exact ? 1 : 0);
                    if (score > best) { best = score; plan = k.Plan; }
                }
            }
            return best > 0;
        }

        private static Plan PlanFromArchetype(EnemyArchetype archetype, uint seed)
        {
            Plan[] options;
            switch (archetype)
            {
                case EnemyArchetype.BasicFighter: options = new[] { Plan.Drone, Plan.Saucer, Plan.Bee, Plan.Fish }; break;
                case EnemyArchetype.FastInterceptor: options = new[] { Plan.Dart, Plan.Glider, Plan.Bat, Plan.Wisp }; break;
                case EnemyArchetype.HeavyFighter: options = new[] { Plan.Robot, Plan.Tank, Plan.Manta, Plan.Ship }; break;
                case EnemyArchetype.Armoured: options = new[] { Plan.Crab, Plan.Sentinel, Plan.Tank, Plan.Croc }; break;
                case EnemyArchetype.Sniper: options = new[] { Plan.Lens, Plan.Turret, Plan.Sentinel }; break;
                case EnemyArchetype.ShieldGenerator: options = new[] { Plan.Emitter, Plan.Gate, Plan.Totem }; break;
                case EnemyArchetype.MissileLauncher: options = new[] { Plan.Launcher, Plan.Tank, Plan.Ship }; break;
                case EnemyArchetype.SupportDrone: options = new[] { Plan.Chime, Plan.Saucer, Plan.Satellite, Plan.MusicBox }; break;
                case EnemyArchetype.BeamEmitter: options = new[] { Plan.Lens, Plan.Geode, Plan.Emitter }; break;
                case EnemyArchetype.Turret: options = new[] { Plan.Turret, Plan.Launcher }; break;
                case EnemyArchetype.Carrier: options = new[] { Plan.Ship, Plan.Saucer }; break;
                case EnemyArchetype.FormationLeader: options = new[] { Plan.Sentinel, Plan.Bird, Plan.Manta }; break;
                case EnemyArchetype.Elite: options = new[] { Plan.Sentinel, Plan.Robot, Plan.Gargoyle }; break;
                case EnemyArchetype.EnvironmentalCreature: options = new[] { Plan.Blob, Plan.Fish, Plan.Plant, Plan.Bee, Plan.Snake, Plan.Cloud }; break;
                case EnemyArchetype.Obstacle: options = new[] { Plan.Rock, Plan.Crate, Plan.Mine, Plan.Block }; break;
                case EnemyArchetype.RescuePod: options = new[] { Plan.Pod }; break;
                case EnemyArchetype.Generator: options = new[] { Plan.Totem, Plan.Gate, Plan.Emitter }; break;
                default: options = new[] { Plan.Drone, Plan.Robot, Plan.Lens }; break;
            }
            return options[Pick(seed, 91, options.Length)];
        }

        /// <summary>
        /// The model for an enemy record. Boss bodies and boss modules (which the content database also
        /// registers as enemies) are forwarded to <see cref="BossBody"/> and <see cref="BossModule"/>.
        /// The XY footprint is <see cref="EnemyFootprint"/> × <see cref="EnemyDef.Radius"/>.
        /// </summary>
        public static MeshData Enemy(EnemyDef def)
        {
            if (def == null) def = new EnemyDef { Id = "", MeshId = "" };
            if (def.Archetype == EnemyArchetype.BossBody || def.Archetype == EnemyArchetype.BossModule)
            {
                MeshData viaBoss = BossPartForEnemy(def);
                if (viaBoss != null) return viaBoss;
            }
            string id = string.IsNullOrEmpty(def.MeshId) ? (def.Id ?? "") : def.MeshId;
            Style s = StyleFor(id, def.Colour, def.ColourAccent);
            if (!PlanFromWords(s.T, out Plan plan)) plan = PlanFromArchetype(def.Archetype, s.Seed);
            float radius = def.Radius > 0f ? def.Radius : 0.4f;
            int budget = def.Archetype == EnemyArchetype.BossBody ? BossTriangleBudget : EnemyTriangleBudget;
            bool elite = (def.Flags & EnemyFlags.Elite) != 0 || def.Archetype == EnemyArchetype.Elite;
            MeshBuilder b = BuildCapped(budget, mb =>
            {
                Anchor a = BuildPlan(mb, plan, s);
                Decorate(mb, s, a, plan, elite);
            });
            b.AmbientOcclusion(0.5f);
            b.GroundShade(0.16f);
            b.FitRadius(radius * EnemyFootprint);
            return b.ToMesh();
        }

        /// <summary>The body plan an id resolves to — exposed so tools and tests can report coverage.</summary>
        public static string EnemyBodyPlan(EnemyDef def)
        {
            if (def == null) return Plan.Drone.ToString();
            string id = string.IsNullOrEmpty(def.MeshId) ? (def.Id ?? "") : def.MeshId;
            string[] t = Tokens(id);
            if (!PlanFromWords(t, out Plan plan)) plan = PlanFromArchetype(def.Archetype, Hashing.Of(id));
            return plan.ToString();
        }

        private static Anchor BuildPlan(MeshBuilder b, Plan plan, Style s)
        {
            switch (plan)
            {
                case Plan.Glider: return EnGlider(b, s);
                case Plan.Bird: return EnBird(b, s);
                case Plan.Robot: return EnRobot(b, s);
                case Plan.Crab: return EnCrab(b, s);
                case Plan.Turret: return EnTurret(b, s);
                case Plan.Launcher: return EnLauncher(b, s);
                case Plan.Rock: return EnRock(b, s);
                case Plan.Log: return EnLog(b, s);
                case Plan.Islet: return EnIslet(b, s);
                case Plan.Creeper: return EnCreeper(b, s);
                case Plan.Bookcase: return EnBookcase(b, s);
                case Plan.Crate: return EnCrate(b, s);
                case Plan.Pod: return EnPod(b, s);
                case Plan.Balloon: return EnBalloon(b, s);
                case Plan.Dummy: return EnDummy(b, s);
                case Plan.Blob: return EnBlob(b, s);
                case Plan.Droplet: return EnDroplet(b, s);
                case Plan.Dart: return EnDart(b, s);
                case Plan.PaperDart: return EnPaperDart(b, s);
                case Plan.Geode: return EnGeode(b, s);
                case Plan.Wisp: return EnWisp(b, s);
                case Plan.Chime: return EnChime(b, s);
                case Plan.Totem: return EnTotem(b, s);
                case Plan.Statue: return EnStatue(b, s);
                case Plan.Sentinel: return EnSentinel(b, s);
                case Plan.Manta: return EnManta(b, s);
                case Plan.Fish: return EnFish(b, s);
                case Plan.Jelly: return EnJelly(b, s);
                case Plan.Squid: return EnSquid(b, s);
                case Plan.Shark: return EnShark(b, s);
                case Plan.Plant: return EnPlant(b, s);
                case Plan.Flower: return EnFlower(b, s);
                case Plan.Mushroom: return EnMushroom(b, s);
                case Plan.Lens: return EnLens(b, s);
                case Plan.Gate: return EnGate(b, s);
                case Plan.Rift: return EnRift(b, s);
                case Plan.Snake: return EnSnake(b, s);
                case Plan.Bee: return EnBee(b, s);
                case Plan.Moth: return EnMoth(b, s);
                case Plan.Cupcake: return EnCupcake(b, s);
                case Plan.Lollipop: return EnLollipop(b, s);
                case Plan.Donut: return EnDonut(b, s);
                case Plan.Bean: return EnBean(b, s);
                case Plan.Marshmallow: return EnMarshmallow(b, s);
                case Plan.Snowflake: return EnSnowflake(b, s);
                case Plan.Icicle: return EnIcicle(b, s);
                case Plan.Penguin: return EnPenguin(b, s);
                case Plan.Snowman: return EnSnowman(b, s);
                case Plan.Saucer: return EnSaucer(b, s);
                case Plan.Tank: return EnTank(b, s);
                case Plan.Ship: return EnShip(b, s);
                case Plan.Bat: return EnBat(b, s);
                case Plan.Clock: return EnClock(b, s);
                case Plan.Teddy: return EnTeddy(b, s);
                case Plan.JackBox: return EnJackBox(b, s);
                case Plan.Puppet: return EnPuppet(b, s);
                case Plan.Pillow: return EnPillow(b, s);
                case Plan.Soldier: return EnSoldier(b, s);
                case Plan.MusicBox: return EnMusicBox(b, s);
                case Plan.Gargoyle: return EnGargoyle(b, s);
                case Plan.Croc: return EnCroc(b, s);
                case Plan.Cat: return EnCat(b, s);
                case Plan.Cloud: return EnCloud(b, s);
                case Plan.Mine: return EnMine(b, s);
                case Plan.Miner: return EnMiner(b, s);
                case Plan.Satellite: return EnSatellite(b, s);
                case Plan.Emitter: return EnEmitter(b, s);
                case Plan.GumMachine: return EnGumMachine(b, s);
                case Plan.Block: return EnBlock(b, s);
                case Plan.Roller: return EnRoller(b, s);
                case Plan.Buoy: return EnBuoy(b, s);
                case Plan.Banner: return EnBanner(b, s);
                case Plan.Wreck: return EnWreck(b, s);
                default: return EnDrone(b, s);
            }
        }

        // ---- small shared enemy parts ---------------------------------------------------------------

        private static void Thruster(MeshBuilder b, float x, float y, float z, float r, uint glow)
        {
            b.Colour = Tint.Gunmetal;
            b.Torus(x, y, z, r * 0.8f, r * 0.26f, 8, 4, 'Y');
            b.Colour = glow;
            b.Ellipsoid(x, y + r * 0.1f, z, r * 0.7f, r * 0.8f, r * 0.7f, 6, 3, 'Y', -90f, 0f, Cap.None, Cap.None);
        }

        /// <summary>Glowing machine eyes with grumpy brows.</summary>
        private static void MachineEyes(MeshBuilder b, Style s, float halfSpacing, float y, float z, float r)
            => Eyes(b, halfSpacing, y, z, r, s.Eye, s.Brow, true, false, 6);

        /// <summary>White creature eyes with pupils and grumpy brows.</summary>
        private static void CreatureEyes(MeshBuilder b, Style s, float halfSpacing, float y, float z, float r, bool grumpy = true)
            => Eyes(b, halfSpacing, y, z, r, Tint.Glow(Tint.White, 60), s.Brow, grumpy, true, 6);

        private static void Teeth(MeshBuilder b, float y, float z, float halfWidth, int count, float size, bool down = true)
        {
            b.Colour = Tint.White;
            for (int i = 0; i < count; i++)
            {
                float x = count == 1 ? 0f : -halfWidth + 2f * halfWidth * i / (count - 1);
                b.Cone(P3(x, y, z), P3(x, y + size * 0.3f, z + (down ? -size : size)), size * 0.45f, 4, Cap.None);
            }
        }

        // ---- flying machines --------------------------------------------------------------------------

        private static Anchor EnDrone(MeshBuilder b, Style s)
        {
            int variant = Pick(s.Seed, 3, 3);
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.Ellipsoid(0f, 0f, 0f, 0.6f, 0.64f, 0.5f, 14, 7);
            b.Colour = s.Dark;
            b.Torus(0f, 0f, -0.06f, 0.6f, 0.1f, 14, 5, 'Z', 0.08f);
            CyclopsEye(b, 0.36f, 0.3f, 0.23f, s.Eye, s.Brow);
            // A heavy brow plate makes it scowl.
            b.Colour = s.Dark;
            using (b.At(0f, 0.2f, 0.47f))
            {
                b.RotX(-28f);
                b.RBox(0f, 0f, 0f, 0.3f, 0.09f, 0.045f, 0.04f, 1, 1);
            }
            if (variant == 0)
            {
                b.Sym(() =>
                {
                    b.Colour = s.Light;
                    b.Ellipsoid(0.78f, -0.06f, 0.04f, 0.2f, 0.3f, 0.15f, 8, 4);
                    b.Colour = s.Eye;
                    b.Ball(0.8f, 0.2f, 0.05f, 0.07f, 5, 3);
                    b.Colour = s.Dark;
                    b.Capsule(0.5f, -0.05f, 0.03f, 0.7f, -0.05f, 0.03f, 0.08f, 5);
                });
            }
            else if (variant == 1)
            {
                // Four little rotors.
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? 0.62f : -0.62f, y = i < 2 ? 0.5f : -0.5f;
                    b.Colour = s.Dark;
                    b.Capsule(x * 0.5f, y * 0.5f, 0.1f, x, y, 0.12f, 0.06f, 5);
                    b.Colour = s.Light;
                    b.Coin(x, y, 0.2f, 0.3f, 0.02f, 10);
                    b.Colour = s.Eye;
                    b.Ball(x, y, 0.23f, 0.06f, 5, 2);
                }
            }
            else
            {
                b.Colour = s.Light;
                b.Torus(0f, -0.04f, 0.02f, 0.86f, 0.07f, 16, 5, 'Z', 0.05f);
                b.Colour = s.Dark;
                b.Radial(3, i => b.Capsule(0f, 0.5f, 0.02f, 0f, 0.82f, 0.02f, 0.05f, 5), 60f);
            }
            Thruster(b, 0f, -0.6f, 0f, 0.2f, s.Eye);
            b.Colour = s.Dark;
            b.Cyl(P3(0f, -0.15f, 0.45f), P3(0f, -0.25f, 0.72f), 0.03f, 0.02f, 4, Cap.None, Cap.None);
            b.Colour = s.Eye;
            b.Ball(0f, -0.25f, 0.74f, 0.06f, 5, 3);
            return new Anchor(-0.02f, 0.5f, -0.62f, 0f, 0.6f);
        }

        private static Anchor EnGlider(MeshBuilder b, Style s)
        {
            bool thief = s.Word("thief", "raider", "bandit");
            b.Colour = s.Main;
            b.LoftY(12, Cap.Round, Cap.Round, S(0f, -0.55f, 0.02f, 0.12f, 0.1f), S(0f, -0.2f, 0.04f, 0.26f, 0.2f), S(0f, 0.2f, 0.04f, 0.27f, 0.21f), S(0f, 0.5f, 0f, 0.16f, 0.13f));
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Gradient(s.Light);
                b.Wing(8, Cap.None, Cap.Round, 2f, 0.18f, 0.02f, 0.02f, 0.26f, 0.06f, 0.6f, -0.14f, 0.02f, 0.17f, 0.04f, 0.94f, -0.36f, 0.04f, 0.07f, 0.02f);
                b.Colour = s.Accent;
                b.Capsule(0.93f, -0.46f, 0.04f, 0.93f, -0.24f, 0.04f, 0.045f, 5);
                b.Colour = s.Dark;
                b.Wing(6, Cap.None, Cap.Round, 2f, 0.08f, -0.5f, 0.06f, 0.1f, 0.025f, 0.32f, -0.64f, 0.16f, 0.05f, 0.015f);
            });
            if (thief)
            {
                // Bandit mask and a stolen orange in a sack.
                b.Colour = Tint.Ink;
                b.LoftY(12, Cap.None, Cap.None, S(0f, 0.22f, 0.05f, 0.275f, 0.212f), S(0f, 0.3f, 0.045f, 0.262f, 0.2f), S(0f, 0.38f, 0.03f, 0.236f, 0.178f));
                b.Colour = Tint.Orange;
                b.Ball(0f, -0.2f, 0.28f, 0.17f, 8, 5);
                b.Colour = Tint.Leaf;
                b.Blade(P3(0f, -0.2f, 0.44f), P3(0.14f, -0.26f, 0.5f), V3.UnitZ, 0.09f, 0.02f, 3, 5);
                b.Colour = 0xC9B79C;
                b.Torus(0f, -0.2f, 0.19f, 0.17f, 0.045f, 10, 4);
            }
            MachineEyes(b, s, 0.12f, 0.3f, 0.2f, 0.075f);
            Thruster(b, 0f, -0.62f, 0.02f, 0.11f, s.Eye);
            return new Anchor(-0.05f, 0.25f, -0.62f, 0.03f, 0.3f);
        }

        private static Anchor EnBird(MeshBuilder b, Style s)
        {
            bool toucan = s.Word("toucan", "parrot", "puffin");
            b.Colour = s.Main;
            b.LoftY(12, Cap.Round, Cap.Round, S(0f, -0.4f, 0.02f, 0.14f, 0.12f), S(0f, -0.1f, 0.03f, 0.27f, 0.22f), S(0f, 0.2f, 0.07f, 0.24f, 0.22f), S(0f, 0.4f, 0.1f, 0.2f, 0.19f));
            b.Colour = Tint.White;
            b.Ellipsoid(0f, 0.3f, -0.02f, 0.17f, 0.2f, 0.14f, 8, 4);
            // Beak.
            b.Colour = Tint.Luma(s.Accent) < 0.3f ? Tint.Gold : s.Accent;
            if (toucan)
            {
                b.Gradient(Tint.Dark(b.Colour, 0.35f));
                b.LoftY(10, Cap.None, Cap.Round, S(0f, 0.5f, 0.1f, 0.14f, 0.15f), S(0f, 0.75f, 0.09f, 0.13f, 0.14f), S(0f, 0.96f, 0.03f, 0.07f, 0.08f));
            }
            else b.Cyl(P3(0f, 0.5f, 0.1f), P3(0f, 0.86f, 0.04f), 0.12f, 0f, 8, Cap.None, Cap.None);
            CreatureEyes(b, s, 0.15f, 0.42f, 0.22f, 0.07f);
            b.Sym(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = (-8f - 24f * i) * MathX.Deg2Rad, len = 0.78f - 0.12f * i;
                    b.Colour = i == 0 ? s.Dark : s.Main;
                    b.Gradient(i == 2 ? s.Light : s.Main);
                    b.Blade(P3(0.16f, 0.04f - 0.06f * i, 0.04f + 0.01f * i), P3(0.16f + MathF.Cos(a) * len, 0.04f + MathF.Sin(a) * len, 0.05f), V3.UnitZ, 0.3f, 0.05f, 4, 6, 0.6f, 0.05f);
                }
                b.Colour = s.Dark;
                b.Blade(P3(0.04f, -0.36f, 0.03f), P3(0.2f, -0.86f, 0.04f), V3.UnitZ, 0.2f, 0.04f, 3, 6, 0.6f);
            });
            b.Colour = s.Main;
            b.Blade(P3(0f, -0.36f, 0.04f), P3(0f, -0.94f, 0.05f), V3.UnitZ, 0.22f, 0.04f, 3, 6, 0.6f);
            return new Anchor(0.3f, 0.3f, -0.5f, 0.05f, 0.27f, false);
        }

        private static Anchor EnRobot(MeshBuilder b, Style s)
        {
            // Chunky torso, domed head with a visor, cannon arms.
            b.Colour = s.Main;
            b.RBox(0f, -0.06f, 0f, 0.48f, 0.4f, 0.34f, 0.2f, 3, 2);
            b.Colour = s.Dark;
            b.RBox(0f, -0.08f, -0.1f, 0.52f, 0.44f, 0.12f, 0.1f, 2, 1);
            b.Colour = s.Light;
            b.Dome(0f, 0.08f, 0.3f, 0.34f, 0.34f, 0.3f, 12, 4, 'Z', Cap.None);
            b.Colour = s.Brow;
            b.LoftY(10, Cap.Flat, Cap.Round, S(0f, 0.2f, 0.4f, 0.27f, 0.1f, 3f), S(0f, 0.4f, 0.36f, 0.24f, 0.09f, 3f));
            MachineEyes(b, s, 0.12f, 0.42f, 0.38f, 0.07f);
            b.Sym(() =>
            {
                b.Colour = s.Light;
                b.Ball(0.62f, -0.02f, 0.1f, 0.22f, 8, 5);
                b.Colour = s.Dark;
                b.Capsule(0.66f, 0.02f, 0.04f, 0.68f, 0.4f, 0f, 0.14f, 6);
                Barrel(b, 0.68f, 0f, 0.36f, 0.8f, 0.1f, s.MetalDark, s.Eye);
                Thruster(b, 0.26f, -0.46f, 0f, 0.15f, s.Eye);
            });
            b.Colour = s.Eye;
            b.Ellipsoid(0f, -0.1f, 0.35f, 0.14f, 0.1f, 0.04f, 6, 2);
            return new Anchor(0.05f, 0.6f, -0.48f, 0f, 0.4f);
        }

        private static Anchor EnCrab(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.Ellipsoid(0f, -0.05f, 0.05f, 0.6f, 0.44f, 0.3f, 14, 6);
            b.Colour = s.Accent;
            b.Ellipsoid(0f, -0.14f, 0.24f, 0.4f, 0.26f, 0.12f, 10, 3, 'Z', 0f, 90f, Cap.None, Cap.Flat);
            b.Colour = s.Dark;
            b.Torus(0f, -0.05f, 0.0f, 0.57f, 0.07f, 14, 4, 'Z', 0.05f);
            b.Sym(() =>
            {
                // Claw arm and pincer.
                b.Colour = s.Dark;
                b.Tube(new[] { P3(0.42f, 0.2f, 0.04f), P3(0.72f, 0.36f, 0.08f), P3(0.66f, 0.62f, 0.08f) }, 0.1f, 0.09f, 6, Cap.Round, Cap.Round, 2);
                b.Colour = s.Main;
                b.Ellipsoid(0.62f, 0.72f, 0.08f, 0.2f, 0.26f, 0.15f, 8, 4);
                b.Colour = s.Light;
                b.Blade(P3(0.7f, 0.8f, 0.08f), P3(0.6f, 1.12f, 0.08f), V3.UnitZ, 0.2f, 0.12f, 3, 6, 0.5f);
                b.Blade(P3(0.52f, 0.8f, 0.08f), P3(0.44f, 1.04f, 0.08f), V3.UnitZ, 0.14f, 0.1f, 3, 6, 0.5f);
                // Legs.
                b.Colour = s.Dark;
                for (int i = 0; i < 3; i++)
                {
                    float y = 0f - 0.2f * i;
                    b.Tube(new[] { P3(0.5f, y, 0f), P3(0.82f, y - 0.06f, 0.12f), P3(0.98f, y - 0.16f, -0.12f) }, 0.065f, 0.03f, 5, Cap.None, Cap.Point);
                }
                // Eye stalks.
                b.Colour = s.Dark;
                b.Capsule(0.16f, 0.3f, 0.2f, 0.18f, 0.38f, 0.42f, 0.045f, 5);
                b.Colour = s.Eye;
                b.Ball(0.18f, 0.39f, 0.47f, 0.095f, 7, 4);
                b.Colour = s.Brow;
                using (b.At(0.18f, 0.36f, 0.56f))
                {
                    b.RotZ(22f);
                    b.RBox(0f, 0f, 0f, 0.11f, 0.05f, 0.03f, 0.02f, 1, 1);
                }
            });
            return new Anchor(-0.12f, 0.36f, -0.5f, 0.05f, 0.5f);
        }

        private static Anchor EnTurret(MeshBuilder b, Style s)
        {
            bool windmill = s.Word("windmill", "mill", "fan");
            b.Colour = s.Dark;
            b.LatheZ(0f, 0f, 14, Cap.Flat, Cap.Flat, -0.2f, 0.7f, -0.05f, 0.72f, -0.05f, 0.72f, 0.02f, 0.6f);
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.Dome(0f, 0f, 0f, 0.56f, 0.56f, 0.5f, 14, 5, 'Z', Cap.None);
            b.Sym(() => Barrel(b, 0.2f, 0.2f, 0.2f, 0.95f, 0.1f, s.MetalDark, s.Eye));
            b.Colour = s.Dark;
            b.RBox(0f, 0.36f, 0.2f, 0.34f, 0.1f, 0.14f, 0.06f, 2, 1);
            CyclopsEye(b, 0.2f, 0.42f, 0.16f, s.Eye, s.Brow);
            if (windmill)
            {
                using (b.At(0f, -0.3f, 0.62f))
                {
                    b.RotX(-40f);
                    b.Colour = s.Dark;
                    b.Ball(0f, 0f, 0f, 0.1f, 6, 3);
                    b.Colour = s.Accent;
                    b.Radial(4, i => b.Extrude(new[] { 0.03f, 0.06f, 0.2f, 0.12f, 0.2f, 0.68f, 0.03f, 0.68f }, -0.015f, 0.015f), 20f);
                }
                b.Colour = s.Dark;
                b.Cyl(P3(0f, -0.2f, 0.3f), P3(0f, -0.3f, 0.62f), 0.07f, 0.05f, 6, Cap.None, Cap.None);
            }
            return new Anchor(-0.1f, 0.5f, -0.6f, 0.1f, 0.56f);
        }

        private static Anchor EnLauncher(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.RBox(0f, -0.05f, 0f, 0.5f, 0.52f, 0.24f, 0.14f, 3, 2);
            b.Colour = s.Dark;
            b.Sym(() => b.RBox(0.6f, -0.1f, -0.06f, 0.13f, 0.5f, 0.17f, 0.09f, 2, 1));
            // Missile rack tilted towards the nose.
            using (b.At(0f, -0.1f, 0.26f))
            {
                b.RotX(18f);
                b.Colour = s.Light;
                b.RBox(0f, 0f, 0.1f, 0.42f, 0.36f, 0.16f, 0.07f, 2, 1);
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? -0.2f : 0.2f, z = i < 2 ? 0.05f : 0.2f;
                    b.Colour = s.MetalDark;
                    b.Cyl(P3(x, 0.3f, z), P3(x, 0.42f, z), 0.085f, 0.085f, 7, Cap.None, Cap.Flat);
                    b.Colour = s.Eye;
                    b.Cyl(P3(x, 0.4f, z), P3(x, 0.56f, z), 0.06f, 0f, 6, Cap.None, Cap.None);
                }
            }
            MachineEyes(b, s, 0.2f, 0.47f, 0.16f, 0.07f);
            b.Sym(() => Thruster(b, 0.25f, -0.58f, 0f, 0.13f, s.Eye));
            return new Anchor(-0.1f, 0.62f, -0.6f, 0f, 0.5f);
        }

        private static Anchor EnSaucer(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.LatheZ(0f, 0f, 16, Cap.Soft, Cap.None, -0.16f, 0.3f, -0.06f, 0.82f, 0.02f, 0.9f, 0.1f, 0.8f, 0.2f, 0.42f);
            b.Colour = Tint.Glow(Tint.Mix(Tint.Glass, s.Accent, 0.35f), 90);
            b.Dome(0f, 0f, 0.18f, 0.42f, 0.42f, 0.36f, 12, 4, 'Z', Cap.None);
            b.Colour = s.Dark;
            b.Torus(0f, 0f, 0.19f, 0.43f, 0.05f, 12, 4);
            b.Colour = s.Eye;
            b.Radial(8, i => b.Ball(0f, 0.8f, 0.07f, 0.075f, 5, 3));
            // The little pilot glaring out.
            b.Colour = s.Light;
            b.Ball(0f, 0.04f, 0.26f, 0.2f, 8, 4);
            b.Sym(() =>
            {
                b.Colour = Tint.Ink;
                b.Ellipsoid(0.08f, 0.2f, 0.32f, 0.05f, 0.04f, 0.07f, 5, 3);
            });
            return new Anchor(0f, 0.56f, -0.85f, 0.03f, 0.42f);
        }

        private static Anchor EnTank(MeshBuilder b, Style s)
        {
            b.Sym(() =>
            {
                b.Colour = s.MetalDark;
                b.RBox(0.52f, 0f, -0.08f, 0.16f, 0.72f, 0.17f, 0.12f, 2, 2);
                b.Colour = s.Dark;
                for (int i = 0; i < 4; i++) b.Cyl(P3(0.69f, -0.5f + 0.33f * i, -0.08f), P3(0.72f, -0.5f + 0.33f * i, -0.08f), 0.12f, 0.1f, 7, Cap.None, Cap.Flat);
            });
            b.Colour = s.Main;
            b.RBox(0f, -0.02f, 0.02f, 0.42f, 0.62f, 0.2f, 0.12f, 2, 2);
            b.Colour = s.Light;
            b.Dome(0f, -0.08f, 0.2f, 0.34f, 0.36f, 0.26f, 12, 4, 'Z', Cap.None);
            Barrel(b, 0f, 0.3f, 0.2f, 1f, 0.1f, s.MetalDark, s.Eye);
            MachineEyes(b, s, 0.16f, 0.2f, 0.36f, 0.06f);
            b.Colour = s.Accent;
            b.RBox(0f, -0.5f, 0.18f, 0.3f, 0.08f, 0.05f, 0.03f, 1, 1);
            return new Anchor(-0.1f, 0.47f, -0.68f, 0.05f, 0.4f);
        }

        private static Anchor EnShip(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.LoftY(12, Cap.Round, Cap.Round, S(0f, -0.8f, 0f, 0.3f, 0.16f, 3f), S(0f, -0.4f, 0.02f, 0.42f, 0.2f, 3f), S(0f, 0.3f, 0.02f, 0.36f, 0.19f, 3f), S(0f, 0.8f, 0f, 0.16f, 0.12f, 2.4f));
            b.Colour = s.Accent;
            b.RBox(0f, 0f, 0.2f, 0.14f, 0.6f, 0.03f, 0.02f, 1, 1);
            b.Colour = s.Light;
            b.RBox(0f, -0.4f, 0.3f, 0.2f, 0.16f, 0.14f, 0.06f, 2, 1);
            b.Colour = s.Eye;
            b.RBox(0f, -0.25f, 0.33f, 0.16f, 0.03f, 0.05f, 0.02f, 1, 1);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.RBox(0.5f, -0.2f, 0f, 0.14f, 0.36f, 0.12f, 0.07f, 2, 1);
                b.Colour = s.Eye;
                b.RBox(0.6f, -0.1f, 0.03f, 0.06f, 0.18f, 0.05f, 0.03f, 1, 1);
                Thruster(b, 0.24f, -0.92f, 0f, 0.15f, s.Eye);
                Barrel(b, 0.3f, 0.16f, 0.3f, 0.66f, 0.05f, s.MetalDark, s.Eye);
            });
            return new Anchor(-0.4f, 0.44f, -0.95f, 0f, 0.4f);
        }

        private static Anchor EnDart(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.LatheY(0f, 0f, 10, Cap.Round, Cap.None, -0.6f, 0.16f, -0.2f, 0.24f, 0.3f, 0.2f, 0.7f, 0.08f, 0.95f, 0f);
            b.Colour = s.Accent;
            b.Torus(0f, 0.32f, 0f, 0.2f, 0.035f, 10, 4, 'Y');
            for (int i = 0; i < 4; i++)
            {
                using (b.Sub())
                {
                    b.RotY(45f + 90f * i);
                    b.Colour = s.Dark;
                    b.Wing(6, Cap.None, Cap.Round, 2f, 0.14f, -0.36f, 0f, 0.2f, 0.035f, 0.56f, -0.66f, 0f, 0.08f, 0.02f);
                }
            }
            MachineEyes(b, s, 0.1f, 0.28f, 0.17f, 0.06f);
            Thruster(b, 0f, -0.66f, 0f, 0.15f, s.Eye);
            return new Anchor(0f, 0.24f, -0.7f, 0f, 0.24f);
        }

        /// <summary>A thin triangular plate with real thickness (so outlines and back faces behave).</summary>
        private static void Slab(MeshBuilder b, V3 p0, V3 p1, V3 p2, float thickness)
        {
            V3 o = V3.Cross(p1 - p0, p2 - p0).Normalised() * thickness;
            b.Faceted(() =>
            {
                int a = b.V(p0), c = b.V(p1), d = b.V(p2), a2 = b.V(p0 - o), c2 = b.V(p1 - o), d2 = b.V(p2 - o);
                b.Tri(a, c, d);
                b.Tri(a2, d2, c2);
                b.Quad(a, a2, c2, c);
                b.Quad(c, c2, d2, d);
                b.Quad(d, d2, a2, a);
            });
        }

        private static Anchor EnPaperDart(MeshBuilder b, Style s)
        {
            // A folded paper aeroplane: flat plates, a crisp centre crease and a keel underneath.
            uint paper = Tint.Luma(s.Main) > 0.45f ? s.Main : Tint.Light(s.Main, 0.55f);
            b.Sym(() =>
            {
                b.Colour = paper;
                Slab(b, P3(0.01f, 0.95f, 0.05f), P3(0.15f, -0.7f, 0.17f), P3(0.84f, -0.7f, 0.23f), 0.035f);
                b.Colour = Tint.Dark(paper, 0.12f);
                Slab(b, P3(0f, 0.95f, 0.05f), P3(0f, -0.7f, 0.1f), P3(0.15f, -0.7f, 0.17f), 0.035f);
                b.Colour = Tint.Dark(paper, 0.26f);
                Slab(b, P3(0f, 0.93f, 0.03f), P3(0f, -0.7f, 0.08f), P3(0f, -0.7f, -0.24f), 0.025f);
                // A coloured stripe along each wing.
                b.Colour = s.Accent;
                Slab(b, P3(0.3f, -0.2f, 0.175f), P3(0.36f, -0.7f, 0.215f), P3(0.5f, -0.7f, 0.228f), 0.012f);
            });
            Eyes(b, 0.17f, 0.02f, 0.15f, 0.085f, s.Eye, Tint.Ink, true, false, 6);
            return new Anchor(-0.3f, 0.16f, -0.7f, 0.1f, 0.2f, false);
        }

        private static Anchor EnSatellite(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.RBox(0f, 0f, 0f, 0.3f, 0.36f, 0.26f, 0.1f, 2, 1);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Capsule(0.3f, 0f, 0f, 0.46f, 0f, 0f, 0.05f, 4);
                b.Colour = Tint.Mix(0x27408B, s.Accent, 0.3f);
                b.Box(0.74f, 0f, 0f, 0.28f, 0.3f, 0.02f);
                b.Colour = s.Eye;
                b.Box(0.74f, 0f, 0.022f, 0.02f, 0.3f, 0.004f);
            });
            b.Colour = s.Light;
            b.LatheY(0f, 0.1f, 10, Cap.None, Cap.None, 0.34f, 0.06f, 0.5f, 0.3f, 0.5f, 0.3f, 0.46f, 0.26f, 0.36f, 0.04f);
            CyclopsEye(b, 0.1f, 0.26f, 0.14f, s.Eye, s.Brow);
            return new Anchor(-0.1f, 0.3f, -0.4f, 0f, 0.3f);
        }

        private static Anchor EnMiner(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.RBox(0f, -0.2f, 0f, 0.46f, 0.42f, 0.3f, 0.14f, 3, 2);
            // Drill cone with a spiral.
            b.Colour = s.Metal;
            b.Cyl(P3(0f, 0.2f, 0f), P3(0f, 0.98f, 0f), 0.36f, 0f, 10, Cap.None, Cap.None);
            b.Colour = s.MetalDark;
            List<V3> spiral = new List<V3>();
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f, r = 0.37f * (1f - t), a = t * 12f;
                spiral.Add(P3(MathF.Cos(a) * r, 0.2f + 0.78f * t, MathF.Sin(a) * r));
            }
            b.Tube(spiral, 0.045f, 0.01f, 4, Cap.None, Cap.Point);
            b.Colour = Tint.Gold;
            b.Torus(0f, 0.2f, 0f, 0.38f, 0.06f, 10, 4, 'Y');
            MachineEyes(b, s, 0.2f, 0.06f, 0.3f, 0.08f);
            b.Sym(() =>
            {
                b.Colour = s.MetalDark;
                b.RBox(0.55f, -0.25f, -0.12f, 0.12f, 0.44f, 0.15f, 0.1f, 2, 1);
                Thruster(b, 0.22f, -0.63f, 0f, 0.13f, s.Eye);
            });
            b.Colour = s.Eye;
            b.Ball(0f, -0.3f, 0.36f, 0.09f, 6, 3);
            return new Anchor(-0.25f, 0.34f, -0.64f, 0f, 0.4f);
        }

        // ---- obstacles and props --------------------------------------------------------------------

        private static Anchor EnRock(MeshBuilder b, Style s)
        {
            bool moon = s.Word("moonlet", "moon", "planet");
            bool glowing = s.Is(Theme.Fire) || s.Word("boulder", "comet", "meteor") || moon;
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0f, 0f, 0.82f, 0.74f, 0.6f, 10, 6);
            b.Displace(v0, i0, V3.Zero, 0.2f, 1.7f, s.Seed, true);
            b.Paint(v0, (p, c) => Tint.Mix(c, p.Z > 0.25f ? s.Light : s.Dark, MathX.Clamp01(MathF.Abs(p.Z - 0.1f) * 0.9f)));
            if (moon)
            {
                // A shattered moonlet: a bright core showing through the break, fragments drifting off.
                b.Colour = Tint.Glow(s.Accent, 220);
                b.Ball(0.36f, 0.3f, 0.1f, 0.34f, 8, 5);
                for (int i = 0; i < 3; i++)
                {
                    int f0 = b.VertexCount, fi = b.IndexCount;
                    float a = 0.4f + i * 0.5f;
                    b.Colour = s.Main;
                    b.Ellipsoid(0.62f + 0.34f * MathF.Cos(a), 0.44f + 0.3f * MathF.Sin(a), 0.1f * i, 0.17f - 0.03f * i, 0.14f, 0.13f, 6, 3);
                    b.Displace(f0, fi, P3(0.62f + 0.34f * MathF.Cos(a), 0.44f + 0.3f * MathF.Sin(a), 0.1f * i), 0.25f, 2f, s.Seed + (uint)i, true);
                }
                b.Colour = s.Dark;
                b.Ellipsoid(-0.3f, -0.2f, 0.5f, 0.16f, 0.16f, 0.05f, 7, 2);
                b.Ellipsoid(-0.1f, 0.34f, 0.5f, 0.1f, 0.1f, 0.04f, 6, 2);
            }
            else if (glowing)
            {
                // Molten seams.
                b.Colour = Tint.Glow(s.Accent, 230);
                b.Tube(new[] { P3(-0.5f, -0.3f, 0.42f), P3(-0.2f, -0.05f, 0.62f), P3(0.05f, -0.2f, 0.64f), P3(0.3f, 0.1f, 0.56f), P3(0.5f, 0.05f, 0.4f) }, 0.05f, 0.03f, 4, Cap.Point, Cap.Point);
                b.Tube(new[] { P3(-0.1f, 0.5f, 0.42f), P3(-0.05f, 0.25f, 0.6f), P3(-0.2f, -0.05f, 0.62f) }, 0.04f, 0.03f, 4, Cap.Point, Cap.Point);
            }
            else
            {
                b.Colour = s.Dark;
                b.Ellipsoid(-0.25f, 0.1f, 0.55f, 0.15f, 0.15f, 0.05f, 7, 2);
                b.Colour = s.Accent;
                b.Faceted(() => b.Ellipsoid(0.5f, -0.4f, 0.2f, 0.22f, 0.2f, 0.18f, 6, 3));
            }
            return new Anchor(0f, 0.6f, -0.7f, 0f, 0.7f, false);
        }

        private static Anchor EnLog(MeshBuilder b, Style s)
        {
            // A drifting log, lying across the direction of travel.
            b.Colour = s.Main;
            b.Cyl(P3(-0.9f, 0f, 0f), P3(0.9f, 0f, 0f), 0.34f, 0.31f, 12, Cap.None, Cap.None);
            b.Colour = s.Accent;
            b.Cyl(P3(-0.9f, 0f, 0f), P3(-0.93f, 0f, 0f), 0.34f, 0.3f, 12, Cap.None, Cap.Flat);
            b.Cyl(P3(0.9f, 0f, 0f), P3(0.93f, 0f, 0f), 0.31f, 0.27f, 12, Cap.None, Cap.Flat);
            b.Colour = s.Dark;
            b.Torus(-0.935f, 0f, 0f, 0.16f, 0.02f, 8, 3, 'X');
            b.Torus(0.935f, 0f, 0f, 0.14f, 0.02f, 8, 3, 'X');
            b.Torus(-0.3f, 0f, 0f, 0.335f, 0.025f, 12, 3, 'X');
            b.Torus(0.42f, 0f, 0f, 0.325f, 0.025f, 12, 3, 'X');
            // Branch stub with a leaf, and a patch of moss.
            b.Colour = s.Main;
            b.Cyl(P3(0.1f, 0.1f, 0.26f), P3(0.2f, 0.24f, 0.5f), 0.09f, 0.07f, 6, Cap.None, Cap.Flat);
            Leaf(b, P3(0.2f, 0.24f, 0.5f), P3(0.46f, 0.36f, 0.56f), 0.2f, Tint.Leaf);
            b.Colour = 0x7BB661;
            b.Ellipsoid(-0.52f, -0.06f, 0.3f, 0.22f, 0.2f, 0.07f, 7, 2);
            b.Colour = s.Dark;
            b.Ellipsoid(0.62f, -0.12f, 0.28f, 0.07f, 0.09f, 0.04f, 5, 2);
            return new Anchor(0f, 0.34f, -0.3f, 0f, 0.34f, false);
        }

        private static Anchor EnIslet(MeshBuilder b, Style s)
        {
            // A floating islet: turf on top, rock tapering away underneath, one small tree.
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = s.Accent;
            b.LatheZ(0f, 0f, 10, Cap.Point, Cap.None, -0.75f, 0.12f, -0.4f, 0.4f, -0.1f, 0.74f, 0.02f, 0.84f);
            b.Displace(v0, i0, P3(0f, 0f, -0.2f), 0.12f, 2.2f, s.Seed, true);
            b.Colour = s.Main;
            b.Gradient(Tint.Light(s.Main, 0.25f));
            b.Ellipsoid(0f, 0f, 0f, 0.9f, 0.86f, 0.16f, 12, 3, 'Z', 0f, 90f, Cap.Flat, Cap.Flat);
            b.Colour = Tint.Wood;
            b.Cyl(P3(-0.3f, 0.1f, 0.1f), P3(-0.28f, 0.12f, 0.5f), 0.07f, 0.05f, 5, Cap.None, Cap.None);
            b.Colour = Tint.Dark(s.Main, 0.18f);
            b.Ball(-0.28f, 0.12f, 0.62f, 0.26f, 8, 4);
            b.Colour = Tint.Light(s.Main, 0.15f);
            b.Ball(-0.14f, 0.0f, 0.5f, 0.17f, 6, 3);
            b.Colour = s.Accent;
            b.Faceted(() => b.Ellipsoid(0.4f, -0.3f, 0.16f, 0.2f, 0.16f, 0.14f, 6, 3));
            b.Colour = Tint.Light(s.Accent, 0.3f);
            b.Cyl(P3(0.3f, 0.36f, 0.12f), P3(0.3f, 0.36f, 0.42f), 0.07f, 0.06f, 6, Cap.None, Cap.Flat);
            // A little pond, a winding path and a few flowers make it somewhere worth visiting.
            b.Colour = Tint.Glow(0x8FE3FF, 70);
            b.Ellipsoid(0.26f, -0.02f, 0.15f, 0.22f, 0.16f, 0.02f, 8, 2);
            b.Colour = Tint.Dark(s.Main, 0.25f);
            b.Torus(0f, 0f, 0.05f, 0.86f, 0.06f, 14, 4, 'Z', 0.05f);
            for (int i = 0; i < 5; i++)
            {
                float a = 0.7f + i * 1.3f, r = 0.55f + 0.14f * Rand(s.Seed, i);
                b.Colour = (i & 1) == 0 ? Tint.Pink : Tint.Gold;
                b.Ball(MathF.Cos(a) * r, MathF.Sin(a) * r, 0.15f, 0.05f, 4, 2);
            }
            return new Anchor(0.3f, 0.42f, -0.8f, 0f, 0.5f, false);
        }

        private static Anchor EnCreeper(MeshBuilder b, Style s)
        {
            // A thorny tangle of vines.
            for (int i = 0; i < 3; i++)
            {
                using (b.Sub())
                {
                    b.RotZ(60f * i + 10f);
                    b.RotX(i == 0 ? 12f : (i == 1 ? 78f : -60f));
                    b.Colour = i == 1 ? s.Accent : s.Main;
                    b.Torus(0f, 0f, 0f, 0.66f - 0.05f * i, 0.11f, 14, 5);
                    b.Colour = Tint.Light(s.Accent, 0.4f);
                    b.Radial(5, k => b.Cone(P3(0.72f - 0.05f * i, 0f, 0f), P3(0.96f - 0.05f * i, 0f, 0.04f), 0.05f, 4, Cap.None), 20f * i);
                }
            }
            b.Colour = s.Dark;
            b.Ball(0f, 0f, 0f, 0.36f, 8, 5);
            Leaf(b, P3(0.1f, 0.2f, 0.4f), P3(0.5f, 0.42f, 0.62f), 0.26f, s.Accent);
            Leaf(b, P3(-0.1f, -0.1f, 0.4f), P3(-0.52f, -0.3f, 0.6f), 0.24f, Tint.Light(s.Main, 0.2f));
            Eyes(b, 0.13f, 0.24f, 0.26f, 0.08f, Tint.Glow(0xFFE082, 255), Tint.Ink, true, false, 6);
            return new Anchor(0f, 0.5f, -0.7f, 0f, 0.5f, false);
        }

        private static Anchor EnBookcase(MeshBuilder b, Style s)
        {
            // Lying on its back so the spines face the sky.
            b.Colour = s.Main;
            b.RBox(0f, 0f, -0.1f, 0.62f, 0.86f, 0.14f, 0.05f, 1, 1);
            b.Sym(() => b.RBox(0.6f, 0f, 0.1f, 0.06f, 0.88f, 0.2f, 0.04f, 1, 1));
            for (int i = 0; i < 4; i++) b.RBox(0f, -0.84f + 0.56f * i, 0.1f, 0.6f, 0.05f, 0.2f, 0.03f, 1, 1);
            uint[] spines = { 0xD64550, 0x4F9DDE, 0xF2C14E, 0x5FB85A, 0x9B6BD6, 0xF4ECFF };
            for (int row = 0; row < 3; row++)
            {
                float y = -0.56f + 0.56f * row, x = -0.52f;
                for (int k = 0; k < 6; k++)
                {
                    float w = 0.06f + 0.05f * Rand(s.Seed, row * 10 + k);
                    float h = 0.16f + 0.08f * Rand(s.Seed, 50 + row * 10 + k);
                    if (x + w * 2f > 0.54f) break;
                    b.Colour = k == 2 && row == 1 ? s.Accent : spines[Pick(s.Seed, row * 7 + k, spines.Length)];
                    b.Box(x + w, y, 0.08f + h * 0.5f, w * 0.9f, 0.2f, h * 0.5f + 0.06f);
                    x += w * 2f;
                }
            }
            return new Anchor(0f, 0.34f, -0.86f, 0f, 0.5f, false);
        }

        private static Anchor EnCrate(MeshBuilder b, Style s)
        {
            uint wood = Tint.Luma(s.Accent) < 0.6f ? s.Accent : Tint.Wood;
            b.Colour = Tint.Light(wood, 0.25f);
            b.RBox(0f, 0f, 0f, 0.62f, 0.62f, 0.4f, 0.04f, 1, 1);
            b.Colour = wood;
            b.Sym(() =>
            {
                b.RBox(0.6f, 0f, 0.36f, 0.08f, 0.68f, 0.08f, 0.03f, 1, 1);
                b.RBox(0.6f, 0.6f, 0f, 0.08f, 0.08f, 0.42f, 0.03f, 1, 1);
                b.RBox(0.6f, -0.6f, 0f, 0.08f, 0.08f, 0.42f, 0.03f, 1, 1);
            });
            b.RBox(0f, 0.6f, 0.36f, 0.6f, 0.08f, 0.08f, 0.03f, 1, 1);
            b.RBox(0f, -0.6f, 0.36f, 0.6f, 0.08f, 0.08f, 0.03f, 1, 1);
            // The cargo, piled on top: oranges by default.
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f + 0.3f, r = i == 4 ? 0f : 0.26f;
                float x = MathF.Cos(a) * r, y = MathF.Sin(a) * r, z = i == 4 ? 0.62f : 0.46f;
                b.Colour = s.Main;
                b.Ball(x, y, z, 0.22f, 8, 5);
                b.Colour = Tint.LeafDark;
                b.Ball(x + 0.02f, y, z + 0.21f, 0.035f, 4, 2);
            }
            Leaf(b, P3(0.02f, 0f, 0.84f), P3(0.24f, 0.1f, 0.92f), 0.14f, Tint.Leaf);
            return new Anchor(0f, 0.86f, -0.66f, 0f, 0.5f, false);
        }

        private static Anchor EnPod(MeshBuilder b, Style s)
        {
            // A friendly rescue pod: stripes, a caged window with a worried little face inside.
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0f, 0f, 0.62f, 0.72f, 0.52f, 14, 7);
            b.Paint(v0, (p, c) => MathF.Abs(MathF.Abs(p.Y) - 0.42f) < 0.11f ? s.Accent : c);
            b.Colour = Tint.Glow(Tint.Glass, 60);
            b.Dome(0f, 0.02f, 0.3f, 0.4f, 0.42f, 0.34f, 12, 4, 'Z', Cap.None);
            // The stranded friend.
            b.Colour = Tint.Fur;
            b.Ellipsoid(0f, 0.04f, 0.5f, 0.2f, 0.24f, 0.17f, 8, 4);
            b.Colour = Tint.FurLight;
            b.Ellipsoid(0f, 0.22f, 0.5f, 0.13f, 0.1f, 0.11f, 6, 3);
            b.Sym(() =>
            {
                b.Colour = Tint.FurDark;
                b.Ball(0.14f, -0.1f, 0.63f, 0.055f, 5, 3);
                b.Colour = Tint.Ink;
                b.Ball(0.1f, 0.12f, 0.64f, 0.035f, 5, 2);
            });
            // Cage bars.
            b.Colour = s.MetalDark;
            b.Torus(0f, 0.02f, 0.32f, 0.41f, 0.04f, 14, 4);
            for (int i = 0; i < 3; i++)
            {
                List<V3> bar = new List<V3>();
                float x = -0.22f + 0.22f * i;
                for (int k = 0; k <= 4; k++)
                {
                    float a = MathF.PI * k / 4f, ry = 0.42f * MathF.Sqrt(MathF.Max(0f, 1f - (x / 0.41f) * (x / 0.41f)));
                    bar.Add(P3(x, 0.02f - MathF.Cos(a) * ry, 0.32f + MathF.Sin(a) * 0.37f * ry / 0.42f));
                }
                b.Tube(bar, 0.022f, 0.022f, 4, Cap.None, Cap.None);
            }
            b.Colour = Tint.Glow(Tint.Pink, 230);
            using (b.At(0f, -0.56f, 0.34f))
            {
                b.RotX(40f);
                b.Extrude(Shape2D.Heart(0.22f, 12), -0.02f, 0.03f);
            }
            b.Colour = s.Accent;
            b.Sym(() => b.Ellipsoid(0.6f, 0f, -0.05f, 0.1f, 0.22f, 0.1f, 6, 3));
            return new Anchor(0f, 0.7f, -0.72f, 0f, 0.5f, false);
        }

        private static Anchor EnBalloon(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(Tint.Light(s.Main, 0.3f));
            b.Ellipsoid(0f, 0f, 0f, 0.74f, 0.8f, 0.7f, 16, 8);
            // Painted target on top.
            b.Colour = s.Accent;
            b.Torus(0f, 0f, 0.48f, 0.52f, 0.05f, 14, 4, 'Z', 0.03f);
            b.Torus(0f, 0f, 0.63f, 0.28f, 0.05f, 12, 4, 'Z', 0.03f);
            b.Colour = Tint.Red;
            b.Ellipsoid(0f, 0f, 0.685f, 0.11f, 0.11f, 0.03f, 8, 2);
            b.Colour = Tint.Glow(Tint.White, 160);
            b.Ellipsoid(-0.36f, 0.34f, 0.44f, 0.12f, 0.08f, 0.04f, 6, 2);
            // Knot and string.
            b.Colour = Tint.Dark(s.Main, 0.25f);
            b.Cyl(P3(0f, -0.78f, -0.02f), P3(0f, -0.92f, -0.04f), 0.03f, 0.1f, 6, Cap.None, Cap.Flat);
            b.Colour = Tint.White;
            b.Tube(new[] { P3(0f, -0.92f, -0.04f), P3(0.08f, -1.08f, -0.1f), P3(-0.06f, -1.22f, -0.16f), P3(0.03f, -1.36f, -0.2f) }, 0.016f, 0.016f, 4, Cap.None, Cap.None, 2);
            return new Anchor(0f, 0.7f, -0.8f, 0f, 0.6f, false);
        }

        private static Anchor EnDummy(MeshBuilder b, Style s)
        {
            // A patched practice dummy on a post, target on its tummy.
            b.Colour = Tint.WoodDark;
            b.Coin(0f, 0f, -0.4f, 0.5f, 0.06f, 10);
            b.Cyl(P3(0f, 0f, -0.4f), P3(0f, 0f, 0.1f), 0.08f, 0.08f, 6, Cap.None, Cap.None);
            b.Cyl(P3(-0.8f, 0f, 0.12f), P3(0.8f, 0f, 0.12f), 0.07f, 0.07f, 6, Cap.Flat, Cap.Flat);
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0f, 0.05f, 0.44f, 0.42f, 0.4f, 12, 6);
            b.Sym(() => b.Ellipsoid(0.7f, 0f, 0.12f, 0.17f, 0.15f, 0.15f, 6, 3));
            b.Ellipsoid(0f, 0.04f, 0.62f, 0.32f, 0.32f, 0.28f, 12, 6);
            // Stitched face: crosses for eyes.
            b.Colour = Tint.Ink;
            b.Sym(() =>
            {
                using (b.At(0.12f, 0.24f, 0.78f))
                {
                    b.RotX(-35f);
                    b.RotZ(45f);
                    b.Box(0f, 0f, 0f, 0.07f, 0.015f, 0.012f);
                    b.Box(0f, 0f, 0f, 0.015f, 0.07f, 0.012f);
                }
            });
            b.Capsule(-0.08f, 0.34f, 0.62f, 0.08f, 0.34f, 0.62f, 0.014f, 4);
            // Target.
            using (b.At(0f, 0.4f, 0.08f))
            {
                b.RotX(-70f);
                b.Colour = Tint.White;
                b.Coin(0f, 0f, 0f, 0.3f, 0.02f, 12, 0.08f);
                b.Colour = s.Accent;
                b.Torus(0f, 0f, 0.02f, 0.2f, 0.03f, 12, 3, 'Z', 0.012f);
                b.Ellipsoid(0f, 0f, 0.022f, 0.08f, 0.08f, 0.015f, 7, 2);
            }
            b.Colour = 0x8E6B4B;
            b.RBox(-0.2f, -0.22f, 0.36f, 0.1f, 0.1f, 0.02f, 0.02f, 1, 1);
            return new Anchor(0f, 0.9f, -0.44f, 0.1f, 0.4f, false);
        }

        private static Anchor EnBlock(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.RBox(0f, 0f, 0f, 0.6f, 0.6f, 0.6f, 0.12f, 2, 2);
            b.Colour = s.Accent;
            b.RBox(0f, 0f, 0.56f, 0.4f, 0.4f, 0.06f, 0.04f, 1, 1);
            b.Sym(() => b.RBox(0.56f, 0f, 0f, 0.06f, 0.4f, 0.4f, 0.04f, 1, 1));
            b.RBox(0f, 0.56f, 0f, 0.4f, 0.06f, 0.4f, 0.04f, 1, 1);
            StarShape(b, 0f, 0f, 0.63f, 0.26f, 0.02f, Tint.Glow(Tint.Gold, 120));
            CreatureEyes(b, s, 0.2f, 0.6f, 0.12f, 0.1f);
            return new Anchor(0f, 0.64f, -0.62f, 0f, 0.5f, false);
        }

        // ---- creatures --------------------------------------------------------------------------------

        private static Anchor EnBlob(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.Ellipsoid(0f, 0f, -0.1f, 0.7f, 0.68f, 0.62f, 14, 6, 'Z', -20f, 90f, Cap.Flat, Cap.Flat);
            // Drips round the base.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f + Rand(s.Seed, i) * 0.5f, r = 0.62f + 0.12f * Rand(s.Seed, i + 9);
                b.Colour = s.Main;
                b.Ellipsoid(MathF.Cos(a) * r, MathF.Sin(a) * r, -0.24f, 0.2f, 0.2f, 0.13f, 6, 3);
            }
            if (s.Is(Theme.Fire))
            {
                b.Colour = Tint.Glow(Tint.Mix(s.Main, 0xFFD24D, 0.6f), 220);
                b.Ellipsoid(-0.25f, -0.25f, 0.32f, 0.16f, 0.2f, 0.06f, 6, 2);
                b.Ellipsoid(0.3f, -0.1f, 0.34f, 0.12f, 0.14f, 0.06f, 6, 2);
                b.Ellipsoid(0f, -0.42f, 0.16f, 0.14f, 0.1f, 0.06f, 6, 2);
            }
            else
            {
                b.Colour = Tint.Glow(Tint.White, 150);
                b.Ellipsoid(-0.3f, -0.1f, 0.36f, 0.14f, 0.1f, 0.05f, 6, 2);
            }
            Eyes(b, 0.22f, 0.4f, 0.24f, 0.14f, s.Eye, s.Brow, true, false, 7);
            b.Colour = s.Brow;
            b.Tube(new[] { P3(-0.14f, 0.62f, 0.04f), P3(0f, 0.66f, 0.08f), P3(0.14f, 0.62f, 0.04f) }, 0.025f, 0.025f, 4, Cap.Round, Cap.Round);
            return new Anchor(0f, 0.5f, -0.66f, 0f, 0.6f, false);
        }

        private static Anchor EnDroplet(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(Tint.Glow(Tint.Mix(s.Main, 0xFFD24D, s.Is(Theme.Fire) ? 0.6f : 0.2f), s.Is(Theme.Fire) ? 200 : 60));
            b.LatheY(0f, 0f, 12, Cap.None, Cap.None, 0.62f, 0f, 0.5f, 0.36f, 0.2f, 0.56f, -0.15f, 0.5f, -0.5f, 0.24f, -0.8f, 0.08f, -0.98f, 0f);
            Eyes(b, 0.2f, 0.34f, 0.34f, 0.12f, s.Eye, s.Brow, true, false, 6);
            b.Colour = Tint.Glow(Tint.White, 140);
            b.Ellipsoid(-0.25f, 0.05f, 0.44f, 0.1f, 0.14f, 0.04f, 5, 2);
            return new Anchor(0f, 0.5f, -0.9f, 0f, 0.5f, false);
        }

        private static Anchor EnWisp(MeshBuilder b, Style s)
        {
            uint body = Tint.Glow(s.Main, 90);
            b.Colour = body;
            b.Gradient(Tint.Glow(Tint.Light(s.Main, 0.5f), 170));
            b.Tube(new[] { P3(0f, 0.34f, 0.05f), P3(0f, 0f, 0.08f), P3(0.1f, -0.38f, 0.04f), P3(-0.1f, -0.7f, 0f), P3(0.12f, -0.98f, -0.02f) },
                new[] { 0.5f, 0.52f, 0.34f, 0.18f, 0.05f }, 12, Cap.Round, Cap.Point, 2);
            b.Sym(() =>
            {
                b.Colour = body;
                b.Gradient(Tint.Glow(Tint.Light(s.Main, 0.6f), 200));
                b.Tube(new[] { P3(0.36f, 0f, 0.04f), P3(0.66f, -0.2f, 0.04f), P3(0.6f, -0.5f, 0.02f) }, 0.16f, 0.03f, 6, Cap.None, Cap.Point, 2);
            });
            Eyes(b, 0.2f, 0.6f, 0.37f, 0.15f, s.Eye, Tint.Dark(s.Main, 0.55f), true, false, 7);
            b.Colour = Tint.Dark(s.Main, 0.6f);
            b.Ellipsoid(0f, 0.8f, 0.14f, 0.1f, 0.06f, 0.07f, 6, 3);
            if (s.Word("marksman", "sniper", "hunter"))
            {
                // A long spectral rifle carried across the body.
                Barrel(b, 0.5f, 0.12f, -0.1f, 1.0f, 0.06f, s.MetalDark, s.Eye);
                b.Colour = s.MetalDark;
                b.RBox(0.5f, 0.1f, 0.12f, 0.08f, 0.2f, 0.07f, 0.03f, 1, 1);
            }
            return new Anchor(0f, 0.58f, -0.9f, 0f, 0.5f, false);
        }

        private static Anchor EnChime(MeshBuilder b, Style s)
        {
            // A bell-shaped spirit with a clapper and trailing ribbons.
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.LatheZ(0f, 0f, 14, Cap.None, Cap.Round, -0.3f, 0.78f, -0.2f, 0.66f, 0.1f, 0.56f, 0.4f, 0.44f, 0.6f, 0.2f);
            b.Colour = s.Accent;
            b.Torus(0f, 0f, -0.28f, 0.76f, 0.06f, 14, 4);
            b.Torus(0f, 0f, 0.86f, 0.12f, 0.04f, 8, 4, 'Y');
            b.Colour = Tint.Glow(s.Accent, 200);
            b.Ball(0f, 0f, -0.4f, 0.17f, 7, 4);
            Eyes(b, 0.2f, 0.5f, 0.24f, 0.1f, Tint.Glow(Tint.White, 255), s.Brow, true, false, 6);
            b.Sym(() =>
            {
                b.Colour = s.Accent;
                b.Blade(P3(0.5f, -0.4f, -0.2f), P3(0.7f, -1f, -0.1f), V3.UnitZ, 0.16f, 0.03f, 3, 5, 0.6f, 0.1f);
            });
            return new Anchor(0f, 0.86f, -0.7f, 0f, 0.5f, false);
        }

        private static Anchor EnSnake(MeshBuilder b, Style s)
        {
            List<V3> pts = new List<V3>();
            List<float> rad = new List<float>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                pts.Add(P3(MathF.Sin(t * 7f) * 0.34f * (0.3f + t), 0.5f - 1.4f * t, 0.05f));
                rad.Add(0.24f - 0.19f * t);
            }
            b.Colour = s.Main;
            b.Gradient(s.Dark);
            b.Tube(pts, rad, 8, Cap.Round, Cap.Point, 2);
            // Head.
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0.66f, 0.1f, 0.32f, 0.36f, 0.24f, 10, 5);
            b.Colour = s.Light;
            b.Ellipsoid(0f, 0.84f, 0.04f, 0.22f, 0.2f, 0.14f, 8, 4);
            CreatureEyes(b, s, 0.17f, 0.7f, 0.28f, 0.09f);
            b.Colour = Tint.Red;
            b.Blade(P3(0f, 1f, 0.02f), P3(0f, 1.22f, 0f), V3.UnitZ, 0.08f, 0.02f, 2, 4);
            b.Colour = s.Accent;
            for (int i = 1; i < 6; i++)
            {
                float t = i / 8f * 1.2f;
                b.Ball(MathF.Sin(t * 7f) * 0.34f * (0.3f + t), 0.5f - 1.4f * t, 0.05f + 0.22f - 0.17f * t, 0.07f - 0.006f * i, 5, 2);
            }
            return new Anchor(0.64f, 0.36f, -0.9f, 0f, 0.3f, false);
        }

        private static Anchor EnBee(MeshBuilder b, Style s)
        {
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.Ellipsoid(0f, -0.3f, 0f, 0.4f, 0.52f, 0.36f, 12, 7, 'Y');
            b.Paint(v0, (p, c) => ((int)MathF.Floor((p.Y + 2f) / 0.17f) & 1) == 0 ? c : Tint.Ink);
            b.Colour = s.Dark;
            b.Ellipsoid(0f, 0.24f, 0.02f, 0.3f, 0.26f, 0.28f, 10, 5);
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0.56f, 0.04f, 0.27f, 0.24f, 0.24f, 10, 5);
            CreatureEyes(b, s, 0.15f, 0.68f, 0.14f, 0.1f);
            b.Sym(() =>
            {
                b.Colour = Tint.Glow(0xE8F8FF, 70);
                b.Blade(P3(0.14f, 0.2f, 0.24f), P3(0.86f, -0.1f, 0.34f), V3.UnitZ, 0.42f, 0.03f, 4, 6, 0.8f);
                b.Blade(P3(0.14f, 0.1f, 0.22f), P3(0.6f, -0.46f, 0.26f), V3.UnitZ, 0.28f, 0.03f, 3, 6, 0.8f);
                b.Colour = Tint.Ink;
                b.Tube(new[] { P3(0.1f, 0.74f, 0.22f), P3(0.2f, 0.92f, 0.36f), P3(0.32f, 0.98f, 0.34f) }, 0.022f, 0.022f, 4, Cap.None, Cap.Round);
            });
            b.Colour = s.Accent;
            b.Cyl(P3(0f, -0.78f, 0f), P3(0f, -1.04f, 0f), 0.09f, 0f, 6, Cap.None, Cap.None);
            return new Anchor(0.2f, 0.34f, -0.8f, 0f, 0.36f, false);
        }

        private static Anchor EnMoth(MeshBuilder b, Style s)
        {
            b.Colour = Tint.Light(s.Main, 0.5f);
            b.Ellipsoid(0f, -0.1f, 0f, 0.17f, 0.46f, 0.16f, 8, 5, 'Y');
            b.Colour = s.Light;
            b.Ball(0f, 0.36f, 0.04f, 0.19f, 8, 5);
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Gradient(s.Light);
                b.Blade(P3(0.1f, 0.12f, 0.04f), P3(0.96f, 0.42f, 0.1f), V3.UnitZ, 0.74f, 0.04f, 5, 8, 0.95f, 0.06f);
                b.Colour = s.Main;
                b.Gradient(s.Dark);
                b.Blade(P3(0.1f, -0.1f, 0.03f), P3(0.72f, -0.62f, 0.08f), V3.UnitZ, 0.56f, 0.04f, 4, 8, 0.9f, 0.06f);
                // Eye-spots.
                b.Colour = s.Accent;
                b.Ellipsoid(0.64f, 0.34f, 0.115f, 0.16f, 0.16f, 0.03f, 8, 2);
                b.Colour = Tint.Glow(Tint.White, 150);
                b.Ellipsoid(0.64f, 0.34f, 0.135f, 0.07f, 0.07f, 0.02f, 6, 2);
                b.Colour = s.Accent;
                b.Ellipsoid(0.5f, -0.4f, 0.09f, 0.1f, 0.1f, 0.03f, 6, 2);
                b.Colour = s.Dark;
                b.Blade(P3(0.07f, 0.5f, 0.12f), P3(0.3f, 0.86f, 0.2f), V3.UnitZ, 0.12f, 0.02f, 3, 4, 0.8f);
            });
            b.Sym(() =>
            {
                b.Colour = Tint.Ink;
                b.Ball(0.1f, 0.48f, 0.14f, 0.05f, 5, 3);
            });
            return new Anchor(0f, 0.22f, -0.6f, 0f, 0.2f, false);
        }

        private static Anchor EnBat(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0f, 0.02f, 0.3f, 0.36f, 0.26f, 10, 6);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Extrude(new[] { 0.16f, 0.24f, 0.16f, -0.2f, 0.36f, -0.08f, 0.44f, -0.32f, 0.64f, -0.14f, 0.74f, -0.38f, 0.98f, -0.04f, 0.7f, 0.3f }, -0.02f, 0.03f, 0.08f, 0.015f);
                b.Colour = s.Main;
                b.Capsule(P3(0.18f, 0.2f, 0.04f), P3(0.72f, 0.28f, 0.05f), 0.055f, 0.035f, 5);
                // Ears.
                b.Colour = s.Main;
                b.Cone(P3(0.16f, 0.16f, 0.16f), P3(0.26f, 0.2f, 0.56f), 0.11f, 6, Cap.None);
                b.Colour = s.Accent;
                b.Cone(P3(0.17f, 0.2f, 0.2f), P3(0.25f, 0.23f, 0.46f), 0.055f, 5, Cap.None);
            });
            Eyes(b, 0.12f, 0.26f, 0.16f, 0.075f, s.Eye, s.Brow, true, false, 6);
            Teeth(b, 0.36f, 0.02f, 0.07f, 2, 0.09f);
            return new Anchor(0f, 0.28f, -0.36f, 0f, 0.3f, false);
        }

        private static Anchor EnManta(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.LoftY(12, Cap.Round, Cap.Round, S(0f, -0.4f, 0.02f, 0.14f, 0.1f), S(0f, 0f, 0.05f, 0.3f, 0.18f), S(0f, 0.4f, 0.03f, 0.26f, 0.14f));
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Gradient(s.Dark);
                b.Wing(8, Cap.None, Cap.Point, 2f, 0.16f, 0.05f, 0.03f, 0.42f, 0.09f, 0.56f, -0.02f, 0.05f, 0.3f, 0.05f, 0.98f, -0.22f, 0.1f, 0.08f, 0.02f);
                // Cephalic fins.
                b.Colour = s.Dark;
                b.Tube(new[] { P3(0.16f, 0.42f, 0.02f), P3(0.24f, 0.66f, 0.02f), P3(0.16f, 0.84f, 0.0f) }, 0.075f, 0.03f, 6, Cap.None, Cap.Round, 2);
                // Glowing spots.
                b.Colour = s.Eye;
                b.Ellipsoid(0.44f, 0.0f, 0.11f, 0.07f, 0.07f, 0.03f, 6, 2);
                b.Ellipsoid(0.66f, -0.08f, 0.1f, 0.05f, 0.05f, 0.025f, 6, 2);
            });
            b.Colour = s.Dark;
            b.Tube(new[] { P3(0f, -0.4f, 0.03f), P3(0.05f, -0.7f, 0.03f), P3(-0.04f, -1f, 0.03f) }, 0.05f, 0.015f, 5, Cap.None, Cap.Point, 2);
            b.Colour = s.Eye;
            b.Ball(-0.04f, -1f, 0.03f, 0.055f, 5, 3);
            Eyes(b, 0.15f, 0.36f, 0.14f, 0.07f, s.Eye, s.Brow, true, false, 6);
            return new Anchor(0f, 0.24f, -0.45f, 0.03f, 0.3f, false);
        }

        private static Anchor EnFish(MeshBuilder b, Style s)
        {
            bool angler = s.Word("angler", "lantern") || Pick(s.Seed, 5, 3) == 0;
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.LoftY(12, Cap.Point, Cap.Round, S(0f, -0.6f, 0.02f, 0.07f, 0.1f), S(0f, -0.2f, 0.03f, 0.3f, 0.3f), S(0f, 0.3f, 0.04f, 0.36f, 0.34f), S(0f, 0.62f, 0.02f, 0.24f, 0.22f));
            b.Paint(v0, (p, c) => p.Z < -0.08f ? Tint.Mix(c, s.Light, 0.8f) : c);
            b.Colour = s.Accent;
            b.Sym(() =>
            {
                b.Blade(P3(0f, -0.56f, 0.02f), P3(0.34f, -1f, 0.02f), V3.UnitZ, 0.3f, 0.04f, 3, 6, 0.7f);
                b.Blade(P3(0.3f, 0.1f, -0.02f), P3(0.72f, -0.18f, 0f), V3.UnitZ, 0.26f, 0.04f, 3, 6, 0.7f);
            });
            b.Wing(6, Cap.None, Cap.Round, 2f, 0f, 0.05f, 0.3f, 0.24f, 0.03f, 0f, -0.2f, 0.56f, 0.08f, 0.015f);
            CreatureEyes(b, s, 0.26f, 0.5f, 0.2f, 0.1f);
            Teeth(b, 0.82f, 0.0f, 0.12f, 4, 0.07f);
            if (angler)
            {
                b.Colour = s.Dark;
                b.Tube(new[] { P3(0f, 0.36f, 0.36f), P3(0f, 0.66f, 0.62f), P3(0f, 0.98f, 0.5f) }, 0.03f, 0.02f, 4, Cap.None, Cap.None, 2);
                b.Colour = s.Eye;
                b.Ball(0f, 1.02f, 0.47f, 0.1f, 6, 4);
            }
            return new Anchor(0f, 0.36f, -0.6f, 0f, 0.34f, false);
        }

        private static Anchor EnShark(MeshBuilder b, Style s)
        {
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.LoftY(12, Cap.Point, Cap.Round, S(0f, -0.74f, 0.02f, 0.06f, 0.08f), S(0f, -0.3f, 0.02f, 0.24f, 0.22f), S(0f, 0.3f, 0.03f, 0.32f, 0.28f), S(0f, 0.74f, 0f, 0.2f, 0.16f));
            b.Paint(v0, (p, c) => p.Z < -0.06f ? Tint.White : c);
            b.Colour = s.Dark;
            b.Wing(6, Cap.None, Cap.Point, 2f, 0f, 0.1f, 0.26f, 0.22f, 0.035f, 0f, -0.2f, 0.66f, 0.05f, 0.012f);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Wing(6, Cap.None, Cap.Point, 2f, 0.26f, 0.2f, -0.02f, 0.18f, 0.035f, 0.76f, -0.14f, -0.04f, 0.05f, 0.012f);
                b.Blade(P3(0f, -0.7f, 0.02f), P3(0.36f, -1.04f, 0.03f), V3.UnitZ, 0.22f, 0.04f, 3, 6, 0.6f);
            });
            CreatureEyes(b, s, 0.22f, 0.58f, 0.16f, 0.08f);
            Teeth(b, 0.9f, -0.03f, 0.13f, 5, 0.07f);
            b.Colour = s.Accent;
            b.Sym(() => { for (int i = 0; i < 3; i++) b.Capsule(0.3f, 0.34f - 0.08f * i, 0.1f, 0.31f, 0.34f - 0.08f * i, -0.05f, 0.015f, 4); });
            return new Anchor(0f, 0.3f, -0.7f, 0f, 0.3f, false);
        }

        private static Anchor EnJelly(MeshBuilder b, Style s)
        {
            b.Colour = Tint.Glow(s.Main, 70);
            b.Gradient(Tint.Glow(s.Light, 120));
            b.Dome(0f, 0f, -0.05f, 0.7f, 0.7f, 0.6f, 14, 5, 'Z', Cap.Flat);
            b.Colour = Tint.Glow(s.Accent, 150);
            b.Torus(0f, 0f, -0.04f, 0.68f, 0.08f, 14, 5, 'Z', 0.07f);
            for (int i = 0; i < 6; i++)
            {
                float a = MathF.PI * (1.1f + 0.8f * i / 5f), x = MathF.Cos(a) * 0.5f, y = MathF.Sin(a) * 0.45f;
                b.Colour = Tint.Glow(s.Accent, 120);
                b.Tube(new[] { P3(x, y, -0.1f), P3(x * 1.1f + 0.06f, y - 0.24f, -0.16f), P3(x * 1.05f - 0.06f, y - 0.48f, -0.2f), P3(x * 1.1f + 0.04f, y - 0.7f, -0.22f) },
                    0.06f, 0.02f, 4, Cap.None, Cap.Point, 2);
            }
            Eyes(b, 0.2f, 0.42f, 0.22f, 0.11f, s.Eye, s.Brow, true, false, 6);
            b.Colour = Tint.Glow(Tint.White, 170);
            b.Ellipsoid(-0.26f, -0.12f, 0.42f, 0.13f, 0.1f, 0.04f, 6, 2);
            return new Anchor(0f, 0.55f, -0.7f, 0f, 0.6f, false);
        }

        private static Anchor EnSquid(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(s.Dark);
            b.LatheY(0f, 0.05f, 12, Cap.None, Cap.None, 0.1f, 0.4f, -0.2f, 0.42f, -0.6f, 0.28f, -0.9f, 0.1f, -1f, 0f);
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0.16f, 0.05f, 0.4f, 0.3f, 0.36f, 12, 5);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Blade(P3(0.2f, -0.6f, 0.05f), P3(0.6f, -0.86f, 0.05f), V3.UnitZ, 0.3f, 0.04f, 3, 6, 0.7f);
                for (int i = 0; i < 3; i++)
                {
                    float x = 0.1f + 0.13f * i, spread = 0.16f + 0.24f * i;
                    b.Colour = s.Main;
                    b.Gradient(s.Light);
                    b.Tube(new[] { P3(x, 0.3f, -0.02f), P3(x + spread * 0.5f, 0.62f, -0.04f), P3(x + spread, 0.86f, 0f), P3(x + spread * 0.8f, 1.02f, 0.04f) }, 0.085f, 0.03f, 5, Cap.None, Cap.Round, 2);
                }
            });
            CreatureEyes(b, s, 0.22f, 0.3f, 0.26f, 0.11f);
            b.Colour = s.Eye;
            b.Ellipsoid(0f, -0.3f, 0.44f, 0.1f, 0.16f, 0.04f, 6, 2);
            return new Anchor(0f, 0.42f, -0.95f, 0.05f, 0.4f, false);
        }

        private static Anchor EnPlant(MeshBuilder b, Style s)
        {
            // A snapping flytrap: two toothed jaws around a glowing gullet, on a coiled stem.
            uint leaf = Tint.Luma(s.Accent) > 0.25f ? s.Accent : Tint.Leaf;
            b.Colour = Tint.Dark(leaf, 0.2f);
            b.Tube(new[] { P3(0f, -0.7f, -0.2f), P3(0.26f, -0.5f, -0.05f), P3(-0.1f, -0.3f, 0.05f), P3(0f, -0.05f, 0.15f) }, 0.12f, 0.1f, 6, Cap.Round, Cap.None, 2);
            Leaf(b, P3(0.05f, -0.6f, -0.12f), P3(0.7f, -0.8f, 0f), 0.34f, leaf);
            Leaf(b, P3(-0.05f, -0.6f, -0.12f), P3(-0.66f, -0.56f, 0f), 0.3f, Tint.Light(leaf, 0.15f));
            b.Sym(() =>
            {
                using (b.At(0f, 0.1f, 0.16f))
                {
                    b.RotY(-24f);
                    b.Colour = s.Main;
                    b.Gradient(s.Light);
                    b.Ellipsoid(0.26f, 0.3f, 0f, 0.3f, 0.56f, 0.3f, 10, 5, 'X', 0f, 90f, Cap.None, Cap.Flat);
                    b.Colour = Tint.Glow(Tint.Mix(s.Main, 0xFF5C93, 0.6f), 130);
                    b.Ellipsoid(0.22f, 0.3f, 0f, 0.1f, 0.48f, 0.24f, 8, 3, 'X', -90f, 0f, Cap.Flat, Cap.None);
                    b.Colour = Tint.White;
                    for (int i = 0; i < 4; i++) b.Cone(P3(0.2f, 0.02f + 0.2f * i, 0.24f), P3(0.04f, 0.05f + 0.2f * i, 0.34f), 0.05f, 4, Cap.None);
                }
            });
            Eyes(b, 0.34f, 0.2f, 0.46f, 0.09f, s.Eye, s.Brow, true, false, 6);
            return new Anchor(0f, 0.5f, -0.7f, 0f, 0.4f, false);
        }

        private static Anchor EnFlower(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Radial(8, i =>
            {
                b.Colour = (i & 1) == 0 ? s.Main : s.Light;
                b.Blade(P3(0f, 0.3f, 0.08f), P3(0f, 0.98f, 0.14f), V3.UnitZ, 0.42f, 0.06f, 4, 6, 0.9f, 0.08f);
            });
            b.Colour = Tint.Luma(s.Accent) > 0.3f ? s.Accent : Tint.Gold;
            b.Ellipsoid(0f, 0f, 0.1f, 0.42f, 0.42f, 0.28f, 12, 5);
            CreatureEyes(b, s, 0.16f, 0.24f, 0.28f, 0.09f);
            Leaf(b, P3(0.2f, -0.3f, -0.1f), P3(0.8f, -0.7f, -0.1f), 0.3f, Tint.Leaf);
            Leaf(b, P3(-0.2f, -0.3f, -0.1f), P3(-0.8f, -0.7f, -0.1f), 0.3f, Tint.LeafDark);
            return new Anchor(0f, 0.4f, -0.5f, 0f, 0.4f, false);
        }

        private static Anchor EnMushroom(MeshBuilder b, Style s)
        {
            b.Colour = 0xF3E9D2;
            b.LatheZ(0f, 0f, 10, Cap.Flat, Cap.None, -0.5f, 0.34f, -0.2f, 0.28f, 0.1f, 0.3f);
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.Dome(0f, 0f, 0.05f, 0.8f, 0.8f, 0.56f, 14, 5, 'Z', Cap.Flat);
            b.Colour = Tint.Luma(s.Accent) > 0.5f ? s.Accent : Tint.White;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f + 0.4f, r = i == 0 ? 0f : 0.48f;
                float x = MathF.Cos(a) * r, y = MathF.Sin(a) * r, z = 0.05f + 0.56f * MathF.Sqrt(MathF.Max(0f, 1f - (x * x + y * y) / 0.64f));
                b.Ellipsoid(x, y, z, 0.13f, 0.13f, 0.04f, 6, 2);
            }
            CreatureEyes(b, s, 0.14f, 0.3f, -0.1f, 0.08f);
            return new Anchor(0f, 0.64f, -0.8f, 0f, 0.6f, false);
        }

        private static Anchor EnCroc(MeshBuilder b, Style s)
        {
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.LoftY(12, Cap.Round, Cap.Round,
                S(0f, -0.3f, 0.04f, 0.3f, 0.2f, 2.6f), S(0f, 0.1f, 0.05f, 0.34f, 0.22f, 2.6f), S(0f, 0.36f, 0.06f, 0.28f, 0.2f, 2.6f), S(0f, 0.6f, 0.02f, 0.2f, 0.12f, 3f), S(0f, 0.98f, 0f, 0.16f, 0.09f, 3f));
            b.Paint(v0, (p, c) => p.Z < -0.04f ? Tint.Mix(c, s.Light, 0.8f) : c);
            b.Colour = s.Main;
            b.Gradient(s.Dark);
            b.Tube(new[] { P3(0f, -0.3f, 0.04f), P3(0.1f, -0.6f, 0.03f), P3(-0.06f, -0.9f, 0.02f), P3(0.04f, -1.1f, 0.02f) }, 0.22f, 0.04f, 8, Cap.None, Cap.Point, 2);
            // Armour plates down the back.
            b.Colour = s.Accent;
            for (int i = 0; i < 4; i++) b.RBox(0f, 0.2f - 0.2f * i, 0.25f - 0.012f * i, 0.2f - 0.02f * i, 0.075f, 0.04f, 0.03f, 1, 1);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Capsule(P3(0.28f, 0.2f, -0.02f), P3(0.56f, 0.34f, -0.12f), 0.1f, 0.08f, 5);
                b.Capsule(P3(0.26f, -0.24f, -0.02f), P3(0.54f, -0.38f, -0.12f), 0.1f, 0.08f, 5);
                // Raised eye turrets.
                b.Colour = s.Main;
                b.Ball(0.16f, 0.42f, 0.23f, 0.1f, 6, 4);
                b.Colour = s.Eye;
                b.Ball(0.17f, 0.47f, 0.27f, 0.065f, 6, 3);
                b.Colour = Tint.White;
                for (int i = 0; i < 3; i++) b.Cone(P3(0.165f, 0.66f + 0.12f * i, 0.0f), P3(0.19f, 0.67f + 0.12f * i, -0.1f), 0.035f, 4, Cap.None);
                b.Colour = Tint.Ink;
                b.Ball(0.07f, 1.02f, 0.08f, 0.03f, 4, 2);
            });
            return new Anchor(0f, 0.3f, -0.6f, 0.05f, 0.3f);
        }

        private static Anchor EnCat(MeshBuilder b, Style s)
        {
            // A crouching hunter caught mid-pounce.
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.LoftY(12, Cap.Round, Cap.Round, S(0f, -0.5f, 0.04f, 0.24f, 0.2f), S(0f, -0.1f, 0.06f, 0.3f, 0.24f), S(0f, 0.24f, 0.08f, 0.26f, 0.22f));
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0.5f, 0.14f, 0.3f, 0.28f, 0.26f, 12, 6);
            // Spots / stripes in the accent colour.
            uint mark = s.Accent;
            b.Paint(v0, (p, c) => Hashing.Noise(p.X * 5f, p.Y * 5f, p.Z * 5f, s.Seed) > 0.66f && p.Z > 0f ? mark : c);
            b.Colour = s.Light;
            b.Ellipsoid(0f, 0.72f, 0.06f, 0.15f, 0.12f, 0.1f, 8, 4);
            b.Colour = Tint.Ink;
            b.Ball(0f, 0.83f, 0.09f, 0.035f, 5, 2);
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Cone(P3(0.18f, 0.44f, 0.3f), P3(0.26f, 0.42f, 0.58f), 0.11f, 6, Cap.None);
                b.Colour = Tint.Pink;
                b.Cone(P3(0.19f, 0.47f, 0.32f), P3(0.25f, 0.45f, 0.5f), 0.055f, 5, Cap.None);
                b.Colour = s.Main;
                b.Capsule(P3(0.22f, 0.24f, 0f), P3(0.34f, 0.74f, -0.08f), 0.1f, 0.09f, 6);
                b.Capsule(P3(0.24f, -0.36f, 0f), P3(0.46f, -0.5f, -0.1f), 0.11f, 0.09f, 6);
                b.Colour = s.Light;
                b.Ball(0.34f, 0.8f, -0.08f, 0.1f, 6, 3);
            });
            b.Colour = s.Main;
            b.Gradient(mark);
            b.Tube(new[] { P3(0f, -0.56f, 0.08f), P3(0.16f, -0.86f, 0.16f), P3(0.34f, -0.96f, 0.3f), P3(0.3f, -0.84f, 0.42f) }, 0.07f, 0.05f, 6, Cap.None, Cap.Round, 2);
            Eyes(b, 0.13f, 0.66f, 0.24f, 0.07f, Tint.Luma(s.Accent) < 0.3f ? Tint.Glow(0xC6FF4D, 255) : s.Eye, Tint.Dark(s.Main, 0.55f), true, false, 6);
            return new Anchor(-0.1f, 0.3f, -0.6f, 0.05f, 0.3f, false);
        }

        private static Anchor EnGargoyle(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Ellipsoid(0f, -0.1f, 0.05f, 0.34f, 0.4f, 0.3f, 10, 6);
            b.Ellipsoid(0f, 0.34f, 0.2f, 0.28f, 0.26f, 0.26f, 10, 5);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Extrude(new[] { 0.2f, 0.16f, 0.2f, -0.3f, 0.42f, -0.2f, 0.5f, -0.46f, 0.7f, -0.26f, 0.84f, -0.5f, 0.98f, 0.0f, 0.62f, 0.3f }, 0f, 0.05f, 0.08f, 0.02f);
                b.Colour = s.Main;
                b.Capsule(P3(0.2f, 0.12f, 0.06f), P3(0.66f, 0.26f, 0.08f), 0.06f, 0.04f, 5);
                b.Colour = s.Light;
                b.Tube(new[] { P3(0.14f, 0.3f, 0.4f), P3(0.26f, 0.26f, 0.58f), P3(0.24f, 0.4f, 0.68f) }, 0.06f, 0.015f, 5, Cap.None, Cap.Point, 2);
                b.Colour = s.Dark;
                b.Capsule(P3(0.2f, 0.2f, -0.06f), P3(0.3f, 0.6f, -0.14f), 0.09f, 0.08f, 5);
            });
            Eyes(b, 0.12f, 0.5f, 0.3f, 0.075f, s.Eye, s.Brow, true, false, 6);
            Teeth(b, 0.59f, 0.14f, 0.08f, 2, 0.07f, false);
            return new Anchor(-0.1f, 0.36f, -0.5f, 0.05f, 0.3f, false);
        }

        private static Anchor EnPenguin(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Ellipsoid(0f, -0.05f, 0f, 0.48f, 0.56f, 0.44f, 12, 7);
            b.Colour = Tint.White;
            b.Ellipsoid(0f, 0.2f, 0.06f, 0.36f, 0.4f, 0.36f, 10, 5);
            b.Colour = Tint.Luma(s.Accent) > 0.3f ? s.Accent : Tint.Orange;
            b.Cyl(P3(0f, 0.52f, 0.14f), P3(0f, 0.86f, 0.08f), 0.12f, 0f, 7, Cap.None, Cap.None);
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Blade(P3(0.4f, 0.1f, 0f), P3(0.9f, -0.3f, -0.04f), V3.UnitZ, 0.3f, 0.07f, 3, 6, 0.7f);
                b.Colour = Tint.Orange;
                b.Ellipsoid(0.2f, -0.56f, -0.26f, 0.14f, 0.2f, 0.06f, 6, 2);
            });
            Eyes(b, 0.17f, 0.4f, 0.34f, 0.075f, s.Eye, s.Brow, true, false, 6);
            if (s.Word("captain", "chief", "admiral", "commander"))
            {
                // A peaked captain's cap.
                b.Colour = Tint.White;
                b.LatheZ(0f, -0.14f, 12, Cap.None, Cap.Soft, 0.34f, 0.22f, 0.43f, 0.28f, 0.5f, 0.26f);
                b.Colour = Tint.Gold;
                b.Torus(0f, -0.14f, 0.38f, 0.235f, 0.035f, 12, 4);
                b.Colour = Tint.Ink;
                b.Ellipsoid(0f, 0.1f, 0.4f, 0.2f, 0.13f, 0.025f, 8, 2);
                StarShape(b, 0f, -0.14f, 0.51f, 0.1f, 0.02f, Tint.Glow(Tint.Gold, 160));
                return new Anchor(0f, 0.54f, -0.6f, 0f, 0.45f);
            }
            b.Colour = s.MetalDark;
            b.Cyl(P3(0f, -0.1f, 0.42f), P3(0f, -0.14f, 0.66f), 0.025f, 0.02f, 4, Cap.None, Cap.None);
            b.Colour = s.Eye;
            b.Ball(0f, -0.14f, 0.69f, 0.06f, 5, 3);
            return new Anchor(0f, 0.44f, -0.6f, 0f, 0.45f);
        }

        private static Anchor EnSnowman(MeshBuilder b, Style s)
        {
            uint snow = Tint.Luma(s.Main) > 0.6f ? s.Main : 0xF2F8FF;
            b.Colour = snow;
            b.Gradient(0xCFE6F7);
            b.Ellipsoid(0f, -0.1f, -0.05f, 0.62f, 0.62f, 0.52f, 12, 7);
            b.Colour = snow;
            b.Ball(0f, 0.3f, 0.34f, 0.4f, 10, 6);
            b.Colour = Tint.Orange;
            b.Cyl(P3(0f, 0.64f, 0.34f), P3(0f, 0.96f, 0.3f), 0.07f, 0f, 6, Cap.None, Cap.None);
            Eyes(b, 0.15f, 0.56f, 0.5f, 0.07f, s.Eye, Tint.Gunmetal, true, false, 6);
            b.Sym(() =>
            {
                b.Colour = Tint.WoodDark;
                b.Tube(new[] { P3(0.5f, 0f, 0.1f), P3(0.84f, 0.14f, 0.22f), P3(0.98f, 0.3f, 0.2f) }, 0.035f, 0.02f, 4, Cap.None, Cap.Round);
            });
            b.Colour = Tint.Glow(0xBFEFFF, 120);
            b.Spike(P3(-0.3f, -0.4f, 0.3f), P3(-0.5f, -0.66f, 0.6f), 0.1f, 5);
            b.Spike(P3(0.3f, -0.45f, 0.28f), P3(0.46f, -0.74f, 0.5f), 0.08f, 5);
            b.Colour = Tint.Luma(s.Main) < 0.6f ? s.Main : s.Accent;
            b.LatheZ(0f, 0.28f, 10, Cap.None, Cap.Flat, 0.66f, 0.32f, 0.7f, 0.33f, 0.7f, 0.33f, 0.72f, 0.24f, 0.92f, 0.2f);
            return new Anchor(0.28f, 0.92f, -0.7f, 0f, 0.5f, false);
        }

        private static Anchor EnCloud(MeshBuilder b, Style s)
        {
            float[] px = { 0f, 0.44f, -0.46f, 0.2f, -0.24f, 0.62f, -0.64f };
            float[] py = { 0f, 0.06f, 0.02f, -0.3f, -0.26f, -0.22f, -0.2f };
            float[] pr = { 0.48f, 0.38f, 0.38f, 0.36f, 0.36f, 0.26f, 0.26f };
            for (int i = 0; i < px.Length; i++)
            {
                b.Colour = i < 3 ? s.Main : Tint.Mix(s.Main, s.Dark, 0.35f);
                b.Ellipsoid(px[i], py[i], i < 3 ? 0.06f : 0f, pr[i], pr[i], pr[i] * 0.82f, 9, 5);
            }
            Eyes(b, 0.19f, 0.34f, 0.26f, 0.1f, s.Eye, s.Brow, true, false, 6);
            b.Colour = s.Brow;
            b.Tube(new[] { P3(-0.12f, 0.48f, 0.08f), P3(0f, 0.52f, 0.12f), P3(0.12f, 0.48f, 0.08f) }, 0.025f, 0.025f, 4, Cap.Round, Cap.Round);
            if (s.Is(Theme.Storm) || s.Word("thunder", "storm", "nimbus"))
            {
                b.Colour = Tint.Glow(0xFFE14D, 255);
                using (b.At(0.1f, -0.36f, -0.2f))
                    b.Extrude(Shape2D.Bolt(0.3f, 0.6f), -0.03f, 0.03f);
            }
            return new Anchor(0f, 0.48f, -0.5f, 0f, 0.5f, false);
        }

        // ---- crystals, eyes, gates ------------------------------------------------------------------

        private static Anchor EnGeode(MeshBuilder b, Style s)
        {
            // A cracked dark shell with a nest of bright crystals.
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = s.Main;
            b.Ellipsoid(0f, 0f, -0.1f, 0.8f, 0.76f, 0.5f, 10, 5, 'Z', -90f, 35f, Cap.Flat, Cap.Flat);
            b.Displace(v0, i0, P3(0f, 0f, -0.1f), 0.14f, 2f, s.Seed, true);
            b.Colour = Tint.Dark(s.Accent, 0.5f);
            b.Ellipsoid(0f, 0f, 0.14f, 0.6f, 0.56f, 0.1f, 9, 2);
            uint cry = Tint.Glow(s.Accent, 200);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + Rand(s.Seed, i) * 0.6f, r = i == 0 ? 0f : 0.2f + 0.24f * Rand(s.Seed, i + 20);
                float h = i == 0 ? 0.78f : 0.34f + 0.3f * Rand(s.Seed, i + 40);
                V3 root = P3(MathF.Cos(a) * r, MathF.Sin(a) * r, 0.1f);
                b.Colour = i % 2 == 0 ? cry : Tint.Glow(Tint.Light(s.Accent, 0.4f), 230);
                b.Spike(root, root + P3(MathF.Cos(a) * r * 0.9f, MathF.Sin(a) * r * 0.9f, h), 0.1f + 0.05f * Rand(s.Seed, i + 60), 5, 0.4f);
            }
            return new Anchor(0f, 0.6f, -0.7f, 0f, 0.6f, false);
        }

        private static Anchor EnLens(MeshBuilder b, Style s)
        {
            // A watchful eye in a focusing ring.
            b.Colour = s.Main;
            b.Torus(0f, 0f, 0f, 0.6f, 0.16f, 16, 6, 'Z', 0.14f);
            b.Colour = Tint.White;
            b.Ellipsoid(0f, 0f, 0.02f, 0.5f, 0.5f, 0.34f, 14, 6);
            b.Colour = Tint.Glow(s.Accent, 255);
            b.Ellipsoid(0f, 0.12f, 0.2f, 0.28f, 0.28f, 0.2f, 10, 4);
            b.Colour = Tint.Ink;
            b.Ellipsoid(0f, 0.17f, 0.3f, 0.13f, 0.13f, 0.11f, 8, 3);
            b.Colour = Tint.Glow(Tint.White, 255);
            b.Ball(0.1f, 0.22f, 0.38f, 0.045f, 5, 2);
            // A heavy lid.
            b.Colour = s.Dark;
            b.Ellipsoid(0f, -0.1f, 0.06f, 0.54f, 0.5f, 0.36f, 12, 4, 'Y', -90f, -20f, Cap.None, Cap.None);
            for (int i = 0; i < 3; i++)
            {
                using (b.Sub())
                {
                    b.RotZ(-50f + 50f * i);
                    b.Colour = s.Dark;
                    b.Cyl(P3(0f, 0.68f, 0f), P3(0f, 1f, 0f), 0.09f, 0.03f, 6, Cap.None, Cap.Round);
                    b.Colour = s.Eye;
                    b.Ball(0f, 1.02f, 0f, 0.055f, 5, 3);
                }
            }
            Thruster(b, 0f, -0.76f, 0f, 0.14f, s.Eye);
            return new Anchor(0f, 0.36f, -0.78f, 0f, 0.6f);
        }

        private static Anchor EnGate(MeshBuilder b, Style s)
        {
            // A ring gate holding a swirl of light, pinned by four clamps.
            b.Colour = s.Main;
            b.Torus(0f, 0f, 0f, 0.72f, 0.15f, 20, 6, 'Z', 0.13f);
            b.Colour = Tint.Glow(s.Accent, 230);
            b.Ellipsoid(0f, 0f, 0f, 0.6f, 0.6f, 0.07f, 14, 2);
            b.Colour = Tint.Glow(Tint.White, 255);
            List<V3> swirl = new List<V3>();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f, a = t * 9f, r = 0.5f * (1f - t * 0.9f);
                swirl.Add(P3(MathF.Cos(a) * r, MathF.Sin(a) * r, 0.08f));
            }
            b.Tube(swirl, 0.045f, 0.02f, 4, Cap.Point, Cap.Round);
            b.Radial(4, i =>
            {
                b.Colour = s.Dark;
                b.RBox(0f, 0.74f, 0f, 0.17f, 0.2f, 0.2f, 0.07f, 2, 1);
                b.Colour = s.Eye;
                b.Ball(0f, 0.76f, 0.2f, 0.07f, 5, 3);
            }, 45f);
            return new Anchor(0f, 0.2f, -0.9f, 0f, 0.7f);
        }

        private static Anchor EnRift(MeshBuilder b, Style s)
        {
            // A jagged tear in space: dark shards round a staring core.
            b.Colour = s.Main;
            float[] o = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = MathF.PI * 2f * i / 10f + 0.2f, r = (i & 1) == 0 ? 0.7f + 0.28f * Rand(s.Seed, i) : 0.3f + 0.12f * Rand(s.Seed, i + 30);
                o[i * 2] = MathF.Cos(a) * r; o[i * 2 + 1] = MathF.Sin(a) * r;
            }
            b.Extrude(o, -0.1f, 0.1f, 0.5f, 0.09f, false, true);
            b.Colour = Tint.Glow(s.Accent, 255);
            b.Ellipsoid(0f, 0f, 0.06f, 0.3f, 0.3f, 0.16f, 10, 4);
            b.Colour = Tint.Ink;
            b.Ellipsoid(0f, 0.06f, 0.17f, 0.06f, 0.16f, 0.06f, 6, 3);
            for (int i = 0; i < 4; i++)
            {
                float a = 0.8f + i * 1.57f, r = 0.94f;
                b.Colour = Tint.Light(s.Main, 0.25f);
                b.Spike(P3(MathF.Cos(a) * r, MathF.Sin(a) * r, -0.08f), P3(MathF.Cos(a) * (r + 0.04f), MathF.Sin(a) * (r + 0.04f), 0.16f), 0.08f, 4, 0.5f, 0.2f);
            }
            return new Anchor(0f, 0.2f, -0.8f, 0f, 0.5f, false);
        }

        private static Anchor EnEmitter(MeshBuilder b, Style s)
        {
            b.Colour = s.Dark;
            b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, -0.3f, 0.6f, -0.1f, 0.66f, 0.05f, 0.5f);
            b.Colour = s.Main;
            b.LatheZ(0f, 0f, 12, Cap.None, Cap.None, 0.05f, 0.5f, 0.2f, 0.3f, 0.3f, 0.5f, 0.42f, 0.74f, 0.42f, 0.74f, 0.36f, 0.6f, 0.26f, 0.2f);
            b.Colour = Tint.Glow(s.Accent, 255);
            b.Ball(0f, 0f, 0.44f, 0.2f, 8, 5);
            b.Colour = Tint.Glow(s.Accent, 140);
            b.Torus(0f, 0f, 0.46f, 0.9f, 0.03f, 18, 3, 'Z');
            b.Radial(3, i =>
            {
                b.Colour = s.Light;
                b.Capsule(P3(0f, 0.6f, -0.1f), P3(0f, 0.92f, 0.3f), 0.06f, 0.04f, 5);
                b.Colour = s.Eye;
                b.Ball(0f, 0.92f, 0.44f, 0.07f, 5, 3);
            }, 60f);
            MachineEyes(b, s, 0.2f, 0.56f, -0.04f, 0.07f);
            return new Anchor(0f, 0.66f, -0.66f, 0f, 0.5f);
        }

        private static Anchor EnMine(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Ball(0f, 0f, 0f, 0.56f, 12, 7);
            b.Colour = s.Dark;
            b.Torus(0f, 0f, 0f, 0.57f, 0.06f, 14, 4);
            for (int i = 0; i < 9; i++)
            {
                float a = i < 6 ? i * 1.047f : (i - 6) * 2.094f + 0.5f, tilt = i < 6 ? 0f : 0.9f;
                V3 d = P3(MathF.Cos(a) * MathF.Cos(tilt), MathF.Sin(a) * MathF.Cos(tilt), MathF.Sin(tilt));
                b.Colour = s.MetalDark;
                b.Cyl(d * 0.5f, d * 0.74f, 0.1f, 0.08f, 6, Cap.None, Cap.Flat);
                b.Colour = s.Eye;
                b.Ball(d.X * 0.78f, d.Y * 0.78f, d.Z * 0.78f, 0.07f, 5, 3);
            }
            MachineEyes(b, s, 0.17f, 0.36f, 0.36f, 0.08f);
            return new Anchor(0f, 0.56f, -0.74f, 0f, 0.5f);
        }

        // ---- stone and armour -----------------------------------------------------------------------

        private static Anchor EnTotem(MeshBuilder b, Style s)
        {
            // Three stacked blocks stepping back, each with a carved, glowing glare.
            for (int i = 0; i < 3; i++)
            {
                float w = 0.56f - 0.1f * i, z = -0.3f + 0.4f * i, y = 0.12f - 0.1f * i;
                b.Colour = i == 1 ? s.Light : s.Main;
                b.RBox(0f, y, z, w, w * 0.8f, 0.2f, 0.07f, 2, 1);
                b.Colour = s.Dark;
                b.RBox(0f, y + w * 0.8f, z - 0.02f, w * 0.7f, 0.04f, 0.1f, 0.03f, 1, 1);
                b.Sym(() =>
                {
                    b.Colour = s.Eye;
                    using (b.At(w * 0.42f, y + w * 0.8f + 0.02f, z + 0.05f))
                    {
                        b.RotY(14f);
                        b.RBox(0f, 0f, 0f, w * 0.2f, 0.035f, 0.05f, 0.025f, 1, 1);
                    }
                });
            }
            b.Sym(() =>
            {
                b.Colour = s.Dark;
                b.Extrude(new[] { 0.44f, 0.1f, 0.44f, -0.3f, 0.98f, -0.14f, 0.82f, 0.02f, 0.96f, 0.22f }, 0.02f, 0.16f, 0.1f, 0.04f);
            });
            b.Colour = Tint.Glow(s.Accent, 255);
            b.Spike(P3(0f, -0.08f, 0.7f), P3(0f, -0.08f, 1.06f), 0.16f, 5, 0.35f);
            return new Anchor(-0.08f, 0.9f, -0.5f, 0f, 0.36f, false);
        }

        private static Anchor EnStatue(MeshBuilder b, Style s)
        {
            // A stern stone bust on a plinth, borne aloft on blocky wings.
            b.Colour = s.Dark;
            b.RBox(0f, -0.05f, -0.3f, 0.42f, 0.36f, 0.12f, 0.05f, 2, 1);
            b.Colour = s.Main;
            b.RBox(0f, -0.05f, -0.06f, 0.34f, 0.28f, 0.2f, 0.1f, 2, 1);
            b.Ellipsoid(0f, 0.04f, 0.34f, 0.32f, 0.32f, 0.32f, 12, 6);
            b.Colour = s.Light;
            b.RBox(0f, 0.3f, 0.3f, 0.07f, 0.1f, 0.12f, 0.04f, 1, 1);
            b.Colour = s.Dark;
            b.Sym(() =>
            {
                using (b.At(0.15f, 0.24f, 0.46f))
                {
                    b.RotZ(18f);
                    b.RBox(0f, 0f, 0f, 0.13f, 0.07f, 0.04f, 0.03f, 1, 1);
                }
            });
            b.Sym(() =>
            {
                b.Colour = s.Eye;
                b.Ball(0.14f, 0.28f, 0.39f, 0.05f, 5, 3);
                for (int i = 0; i < 3; i++)
                {
                    b.Colour = i == 1 ? s.Light : s.Main;
                    b.RBox(0.5f + 0.2f * i, -0.08f - 0.14f * i, 0.04f, 0.12f, 0.3f - 0.03f * i, 0.07f, 0.05f, 1, 1);
                }
                b.Colour = s.Accent;
                b.RBox(0.62f, 0.2f, 0.06f, 0.34f, 0.06f, 0.06f, 0.03f, 1, 1);
            });
            b.Colour = s.Accent;
            b.Torus(0f, 0.04f, 0.5f, 0.28f, 0.04f, 12, 4);
            return new Anchor(0.04f, 0.68f, -0.44f, 0f, 0.32f, false);
        }

        private static Anchor EnSentinel(MeshBuilder b, Style s)
        {
            bool herald = s.Word("herald", "captain", "leader");
            // Armoured torso, great round pauldrons, a visored helm and a shield held forward.
            b.Colour = s.Main;
            b.Ellipsoid(0f, -0.1f, 0f, 0.4f, 0.4f, 0.34f, 12, 6);
            b.Colour = s.Light;
            b.Ellipsoid(0f, 0.06f, 0.34f, 0.28f, 0.3f, 0.28f, 12, 6);
            b.Colour = s.Brow;
            b.LoftY(10, Cap.None, Cap.Round, S(0f, 0.2f, 0.36f, 0.22f, 0.07f, 3f), S(0f, 0.36f, 0.34f, 0.17f, 0.06f, 3f));
            b.Colour = s.Eye;
            b.RBox(0f, 0.38f, 0.34f, 0.15f, 0.03f, 0.03f, 0.02f, 1, 1);
            // Crest.
            b.Colour = s.Accent;
            b.Wing(6, Cap.None, Cap.Round, 2f, 0f, 0.1f, 0.56f, 0.2f, 0.04f, 0f, -0.14f, 0.84f, 0.1f, 0.025f);
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Ellipsoid(0.56f, -0.08f, 0.1f, 0.26f, 0.28f, 0.22f, 10, 5);
                b.Colour = s.Accent;
                b.Torus(0.56f, -0.08f, 0.04f, 0.26f, 0.04f, 10, 4, 'Z', 0.03f);
                b.Colour = s.Dark;
                b.Capsule(P3(0.6f, 0f, 0f), P3(0.56f, 0.4f, -0.04f), 0.1f, 0.09f, 6);
            });
            // Shield.
            using (b.At(0f, 0.62f, -0.02f))
            {
                b.RotX(-62f);
                b.Colour = s.Dark;
                b.Extrude(new[] { -0.34f, 0.26f, -0.3f, -0.06f, 0f, -0.4f, 0.3f, -0.06f, 0.34f, 0.26f, 0f, 0.32f }, -0.04f, 0.04f, 0.16f, 0.03f);
                StarShape(b, 0f, 0.04f, 0.05f, 0.13f, 0.015f, s.Eye, 4);
            }
            if (herald)
            {
                // A banner on a pole.
                b.Colour = s.MetalDark;
                b.Cyl(P3(-0.5f, -0.3f, 0.1f), P3(-0.5f, -0.36f, 1f), 0.03f, 0.03f, 5, Cap.None, Cap.Round);
                b.Colour = s.Accent;
                b.Extrude(new[] { -0.48f, -0.34f, -0.48f, -0.9f, -0.3f, -0.76f, -0.12f, -0.9f, -0.12f, -0.34f }, 0.84f, 0.88f);
            }
            else
            {
                b.Colour = s.MetalDark;
                b.Cyl(P3(0.6f, -0.3f, 0f), P3(0.6f, 0.86f, 0f), 0.035f, 0.03f, 5, Cap.Round, Cap.None);
                b.Colour = s.Eye;
                b.Spike(P3(0.6f, 0.84f, 0f), P3(0.6f, 1.06f, 0f), 0.07f, 4, 0.3f);
            }
            b.Sym(() => Thruster(b, 0.2f, -0.46f, -0.05f, 0.12f, s.Eye));
            return new Anchor(0f, 0.6f, -0.5f, 0f, 0.4f);
        }

        // ---- sweets -----------------------------------------------------------------------------------

        private static Anchor EnCupcake(MeshBuilder b, Style s)
        {
            b.Colour = s.Accent;
            b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, -0.5f, 0.44f, 0.0f, 0.62f);
            b.Colour = Tint.Dark(s.Accent, 0.2f);
            b.Radial(8, i => b.Capsule(0f, 0.46f, -0.48f, 0f, 0.64f, 0f, 0.035f, 4), 22f);
            float[] zr = { 0.06f, 0.66f, 0.26f, 0.5f, 0.44f, 0.34f, 0.6f, 0.17f };
            for (int i = 0; i < 4; i++)
            {
                b.Colour = Tint.Mix(s.Main, s.Light, i / 3f);
                b.Torus(0f, 0f, zr[i * 2], zr[i * 2 + 1] * 0.74f, zr[i * 2 + 1] * 0.34f, 12, 5, 'Z', 0.14f);
            }
            b.Colour = s.Light;
            b.Ball(0f, 0f, 0.62f, 0.14f, 6, 3);
            b.Colour = Tint.Red;
            b.Ball(0f, 0f, 0.82f, 0.13f, 8, 5);
            Eyes(b, 0.19f, 0.56f, 0.2f, 0.09f, s.Eye, s.Brow, true, false, 6);
            return new Anchor(0f, 0.9f, -0.62f, 0f, 0.5f, false);
        }

        private static Anchor EnLollipop(MeshBuilder b, Style s)
        {
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.Coin(0f, 0.16f, 0f, 0.68f, 0.14f, 16, 0.2f);
            b.Paint(v0, (p, c) =>
            {
                float r = MathF.Sqrt(p.X * p.X + (p.Y - 0.16f) * (p.Y - 0.16f)), a = MathF.Atan2(p.Y - 0.16f, p.X);
                return MathF.Sin(a * 2f + r * 9f) > 0f ? c : s.Accent;
            });
            b.Colour = Tint.White;
            b.Cyl(P3(0f, -0.5f, 0f), P3(0f, -1.1f, 0f), 0.05f, 0.05f, 6, Cap.None, Cap.Round);
            Eyes(b, 0.2f, 0.34f, 0.15f, 0.1f, Tint.Glow(Tint.White, 80), s.Brow, true, true, 6);
            return new Anchor(0.16f, 0.16f, -0.5f, 0f, 0.5f, false);
        }

        private static Anchor EnDonut(MeshBuilder b, Style s)
        {
            b.Colour = 0xE2B274;
            b.Torus(0f, 0f, 0f, 0.56f, 0.28f, 18, 8, 'Z', 0.22f);
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.Torus(0f, 0f, 0.06f, 0.56f, 0.25f, 18, 6, 'Z', 0.2f);
            b.Paint(v0, (p, c) => p.Z < 0.07f ? 0xE2B274 : c);
            uint[] sprinkle = { 0xFFFFFF, 0xFFE14D, 0x6FD3FF, 0xFF6FB1, 0x9BE36B };
            for (int i = 0; i < 10; i++)
            {
                float a = i * 0.63f + Rand(s.Seed, i) * 0.3f, r = 0.46f + 0.2f * Rand(s.Seed, i + 20), t = Rand(s.Seed, i + 40) * 3f;
                float x = MathF.Cos(a) * r, y = MathF.Sin(a) * r;
                b.Colour = i == 0 ? s.Accent : sprinkle[i % sprinkle.Length];
                b.Capsule(x - MathF.Cos(t) * 0.05f, y - MathF.Sin(t) * 0.05f, 0.27f, x + MathF.Cos(t) * 0.05f, y + MathF.Sin(t) * 0.05f, 0.27f, 0.024f, 4);
            }
            Eyes(b, 0.2f, 0.62f, 0.2f, 0.09f, s.Eye, s.Brow, true, false, 6);
            return new Anchor(0f, 0.3f, -0.84f, 0f, 0.6f, false);
        }

        private static Anchor EnBean(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.Tube(new[] { P3(-0.42f, -0.1f, 0f), P3(-0.2f, 0.12f, 0.02f), P3(0.2f, 0.12f, 0.02f), P3(0.42f, -0.1f, 0f) }, new[] { 0.36f, 0.42f, 0.42f, 0.36f }, 10, Cap.Round, Cap.Round, 2);
            b.Colour = Tint.Glow(Tint.White, 170);
            b.Ellipsoid(-0.3f, 0.0f, 0.36f, 0.16f, 0.08f, 0.04f, 6, 2);
            Eyes(b, 0.17f, 0.44f, 0.2f, 0.1f, s.Eye, s.Brow, true, false, 6);
            return new Anchor(0f, 0.44f, -0.4f, 0f, 0.4f, false);
        }

        private static Anchor EnMarshmallow(MeshBuilder b, Style s)
        {
            b.Colour = Tint.Luma(s.Main) > 0.55f ? s.Main : Tint.Light(s.Main, 0.7f);
            b.Pillow(0f, 0f, 0f, 0.6f, 0.6f, 0.46f, 2.4f, 4.5f, 14, 8);
            b.Colour = Tint.Mix(b.Colour, 0xC98B4A, 0.6f);
            b.Ellipsoid(0f, -0.05f, 0.42f, 0.4f, 0.36f, 0.06f, 10, 2);
            Eyes(b, 0.2f, 0.52f, 0.14f, 0.1f, s.Eye, s.Brow, true, false, 6);
            b.Sym(() =>
            {
                b.Colour = Tint.Pink;
                b.Ellipsoid(0.36f, 0.5f, 0.02f, 0.08f, 0.04f, 0.06f, 5, 2);
                b.Colour = s.Light;
                b.Ball(0.66f, 0.1f, -0.1f, 0.15f, 6, 3);
            });
            return new Anchor(0f, 0.48f, -0.6f, 0f, 0.5f, false);
        }

        private static Anchor EnGumMachine(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, -0.5f, 0.52f, -0.4f, 0.56f, -0.1f, 0.44f, 0f, 0.5f);
            b.Colour = Tint.Glow(Tint.Glass, 50);
            b.Ball(0f, 0f, 0.36f, 0.56f, 12, 7);
            uint[] gum = { 0xFF5A5F, 0xFFE14D, 0x4FA8FF, 0x5FD36A, 0xFF8FB3, 0xB26BFF };
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.8f, r = 0.36f * Rand(s.Seed, i);
                b.Colour = Tint.Glow(gum[i % gum.Length], 60);
                b.Ball(MathF.Cos(a) * r, MathF.Sin(a) * r, 0.72f + 0.14f * Rand(s.Seed, i + 9), 0.14f, 6, 3);
            }
            b.Colour = s.Accent;
            b.Dome(0f, 0f, 0.86f, 0.24f, 0.24f, 0.14f, 8, 3);
            b.Colour = s.MetalDark;
            b.RBox(0f, 0.5f, -0.3f, 0.14f, 0.08f, 0.1f, 0.04f, 1, 1);
            MachineEyes(b, s, 0.2f, 0.47f, -0.06f, 0.07f);
            return new Anchor(0f, 1f, -0.56f, 0f, 0.5f);
        }

        // ---- ice --------------------------------------------------------------------------------------

        private static Anchor EnSnowflake(MeshBuilder b, Style s)
        {
            uint ice = Tint.Glow(Tint.Luma(s.Main) > 0.5f ? s.Main : Tint.Light(s.Main, 0.6f), 110);
            b.Radial(6, i =>
            {
                b.Colour = ice;
                b.RBox(0f, 0.5f, 0f, 0.07f, 0.48f, 0.06f, 0.04f, 1, 1);
                b.Sym(() =>
                {
                    using (b.At(0f, 0.56f, 0f, -50f)) b.RBox(0f, 0.14f, 0f, 0.05f, 0.16f, 0.05f, 0.03f, 1, 1);
                });
                b.Colour = Tint.Glow(s.Accent, 200);
                b.Spike(P3(0f, 0.9f, 0f), P3(0f, 1.04f, 0f), 0.06f, 4, 0.4f);
            });
            b.Colour = Tint.Light(s.Main, 0.3f);
            b.Ellipsoid(0f, 0f, 0.02f, 0.32f, 0.32f, 0.22f, 10, 5);
            Eyes(b, 0.12f, 0.16f, 0.18f, 0.07f, s.Eye, s.Brow, true, false, 6);
            return new Anchor(0f, 0.26f, -0.9f, 0f, 0.3f, false);
        }

        private static Anchor EnIcicle(MeshBuilder b, Style s)
        {
            uint ice = Tint.Glow(Tint.Luma(s.Main) > 0.5f ? s.Main : Tint.Light(s.Main, 0.5f), 90);
            b.Colour = ice;
            b.Spike(P3(0f, -0.6f, 0f), P3(0f, 1f, 0f), 0.34f, 6, 0.3f, 0.6f);
            b.Colour = Tint.Glow(s.Accent, 170);
            b.Sym(() =>
            {
                b.Spike(P3(0.2f, -0.5f, 0f), P3(0.5f, 0.3f, 0.02f), 0.16f, 5, 0.3f, 0.6f);
                b.Spike(P3(0.3f, -0.56f, 0f), P3(0.8f, -0.2f, 0.02f), 0.12f, 5, 0.3f, 0.6f);
            });
            Eyes(b, 0.11f, 0.0f, 0.26f, 0.07f, s.Eye, Tint.Dark(s.Main, 0.6f), true, false, 6);
            Thruster(b, 0f, -0.62f, 0f, 0.14f, s.Eye);
            return new Anchor(-0.1f, 0.3f, -0.64f, 0f, 0.3f, false);
        }

        // ---- toys (Dream Wonderland) ----------------------------------------------------------------

        private static void WindUpKey(MeshBuilder b, V3 at, float size, uint colour)
        {
            b.Colour = colour;
            b.Cyl(at, at + P3(0f, -size * 0.7f, 0f), size * 0.1f, size * 0.1f, 5, Cap.None, Cap.None);
            b.Sym(() => b.Torus(at.X + size * 0.3f, at.Y - size * 0.9f, at.Z, size * 0.24f, size * 0.08f, 8, 4, 'Y'));
        }

        private static Anchor EnClock(MeshBuilder b, Style s)
        {
            using (b.Sub())
            {
                b.RotX(-18f);
                b.Colour = s.Main;
                b.Torus(0f, 0f, 0f, 0.62f, 0.16f, 18, 6, 'Z', 0.2f);
                b.Colour = 0xFFF8E7;
                b.Coin(0f, 0f, 0.06f, 0.6f, 0.08f, 16, 0.06f);
                b.Colour = Tint.Ink;
                b.Radial(12, i => b.Box(0f, 0.5f, 0.15f, 0.02f, i % 3 == 0 ? 0.06f : 0.03f, 0.008f));
                b.Colour = s.Accent;
                b.Capsule(0f, 0f, 0.16f, 0.24f, 0.2f, 0.16f, 0.035f, 4);
                b.Capsule(0f, 0f, 0.17f, -0.12f, 0.4f, 0.17f, 0.028f, 4);
                b.Colour = s.Dark;
                b.Ball(0f, 0f, 0.17f, 0.06f, 6, 3);
                Eyes(b, 0.2f, -0.16f, 0.16f, 0.09f, s.Eye, s.Brow, true, false, 6);
            }
            b.Sym(() =>
            {
                b.Colour = Tint.Gold;
                b.Dome(0.42f, -0.5f, 0.26f, 0.2f, 0.2f, 0.16f, 8, 3);
                b.Colour = s.Dark;
                b.Capsule(0.3f, 0.5f, -0.1f, 0.4f, 0.74f, -0.3f, 0.06f, 4);
            });
            WindUpKey(b, P3(0f, -0.66f, 0f), 0.5f, Tint.Gold);
            return new Anchor(0f, 0.3f, -0.9f, 0f, 0.5f);
        }

        private static Anchor EnTeddy(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Ellipsoid(0f, -0.24f, -0.04f, 0.44f, 0.44f, 0.38f, 12, 6);
            b.Ellipsoid(0f, 0.3f, 0.2f, 0.4f, 0.38f, 0.36f, 12, 6);
            b.Colour = s.Light;
            b.Ellipsoid(0f, 0.6f, 0.1f, 0.19f, 0.14f, 0.14f, 8, 4);
            b.Ellipsoid(0f, -0.16f, 0.28f, 0.26f, 0.26f, 0.1f, 8, 3);
            b.Colour = Tint.Ink;
            b.Ball(0f, 0.72f, 0.14f, 0.05f, 5, 3);
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Ball(0.3f, 0.14f, 0.5f, 0.15f, 8, 4);
                b.Colour = s.Light;
                b.Ball(0.3f, 0.19f, 0.52f, 0.085f, 6, 3);
                b.Colour = s.Main;
                b.Capsule(P3(0.4f, -0.1f, 0f), P3(0.74f, 0.2f, -0.02f), 0.15f, 0.13f, 6);
                b.Capsule(P3(0.26f, -0.5f, -0.1f), P3(0.44f, -0.8f, -0.14f), 0.16f, 0.15f, 6);
            });
            // Button eyes that do not quite match, and a stitched frown.
            b.Colour = s.Eye;
            b.Coin(0.16f, 0.5f, 0.42f, 0.085f, 0.02f, 8);
            b.Colour = Tint.Ink;
            b.Coin(-0.16f, 0.5f, 0.42f, 0.065f, 0.02f, 8);
            b.Tube(new[] { P3(-0.1f, 0.68f, 0.03f), P3(0f, 0.72f, 0.06f), P3(0.1f, 0.68f, 0.03f) }, 0.016f, 0.016f, 4, Cap.Round, Cap.Round);
            b.Colour = s.Brow;
            b.Sym(() =>
            {
                using (b.At(0.16f, 0.42f, 0.53f))
                {
                    b.RotZ(24f);
                    b.RBox(0f, 0f, 0f, 0.11f, 0.035f, 0.03f, 0.02f, 1, 1);
                }
            });
            return new Anchor(0.2f, 0.58f, -0.66f, 0f, 0.4f, false);
        }

        private static Anchor EnJackBox(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.RBox(0f, -0.1f, -0.2f, 0.5f, 0.5f, 0.3f, 0.06f, 2, 1);
            b.Colour = s.Accent;
            b.Sym(() => b.RBox(0.5f, -0.1f, -0.2f, 0.03f, 0.36f, 0.2f, 0.02f, 1, 1));
            b.RBox(0f, 0.4f, -0.2f, 0.36f, 0.03f, 0.2f, 0.02f, 1, 1);
            // Lid flung open at the back.
            b.Colour = s.Dark;
            using (b.At(0f, -0.6f, 0.1f))
            {
                b.RotX(60f);
                b.RBox(0f, -0.5f, 0f, 0.5f, 0.5f, 0.04f, 0.03f, 1, 1);
            }
            // Spring and head.
            b.Colour = s.Metal;
            List<V3> spring = new List<V3>();
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f, a = t * 19f;
                spring.Add(P3(MathF.Cos(a) * 0.16f, 0.0f + t * 0.2f + MathF.Sin(a) * 0.16f, 0.08f + t * 0.36f));
            }
            b.Tube(spring, 0.035f, 0.035f, 4, Cap.None, Cap.None);
            b.Colour = 0xFFE9D6;
            b.Ball(0f, 0.24f, 0.62f, 0.3f, 10, 6);
            b.Colour = Tint.Red;
            b.Ball(0f, 0.53f, 0.6f, 0.08f, 6, 3);
            Eyes(b, 0.13f, 0.44f, 0.72f, 0.07f, s.Eye, Tint.Ink, true, false, 6);
            b.Sym(() =>
            {
                b.Colour = s.Accent;
                b.Tube(new[] { P3(0.14f, 0.16f, 0.84f), P3(0.4f, 0.1f, 1f), P3(0.6f, 0.14f, 0.86f) }, 0.14f, 0.04f, 6, Cap.None, Cap.Round, 2);
                b.Colour = Tint.Gold;
                b.Ball(0.62f, 0.14f, 0.82f, 0.07f, 5, 3);
            });
            return new Anchor(0.24f, 0.9f, -0.62f, 0f, 0.4f, false);
        }

        private static Anchor EnPuppet(MeshBuilder b, Style s)
        {
            // A marionette dangling from its control bar.
            b.Colour = Tint.WoodDark;
            b.Cyl(P3(-0.7f, -0.2f, 0.9f), P3(0.7f, -0.2f, 0.9f), 0.05f, 0.05f, 5, Cap.Flat, Cap.Flat);
            b.Cyl(P3(0f, -0.5f, 0.9f), P3(0f, 0.2f, 0.9f), 0.05f, 0.05f, 5, Cap.Flat, Cap.Flat);
            b.Colour = s.Main;
            b.LatheZ(0f, 0f, 10, Cap.Flat, Cap.Round, -0.5f, 0.42f, -0.1f, 0.24f, 0.1f, 0.2f);
            b.Colour = s.Accent;
            b.Ball(0f, 0.06f, 0.36f, 0.32f, 10, 6);
            Eyes(b, 0.13f, 0.3f, 0.44f, 0.075f, s.Eye, s.Brow, true, false, 6);
            b.Colour = Tint.Ink;
            b.Tube(new[] { P3(-0.1f, 0.36f, 0.26f), P3(0f, 0.38f, 0.22f), P3(0.1f, 0.36f, 0.26f) }, 0.016f, 0.016f, 4, Cap.Round, Cap.Round);
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Tube(new[] { P3(0.1f, 0f, 0.62f), P3(0.3f, -0.06f, 0.78f), P3(0.44f, 0f, 0.6f) }, 0.12f, 0.03f, 6, Cap.None, Cap.Round, 2);
                b.Colour = s.Dark;
                b.Capsule(P3(0.2f, 0.04f, 0f), P3(0.62f, 0.3f, -0.1f), 0.07f, 0.06f, 5);
                b.Colour = s.Accent;
                b.Ball(0.66f, 0.32f, -0.1f, 0.1f, 6, 3);
                b.Colour = Tint.White;
                b.Cyl(P3(0.66f, 0.32f, -0.04f), P3(0.68f, -0.2f, 0.88f), 0.008f, 0.008f, 3, Cap.None, Cap.None);
            });
            return new Anchor(0f, 0.7f, -0.5f, 0f, 0.36f, false);
        }

        private static Anchor EnPillow(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.Pillow(0f, 0f, 0f, 0.82f, 0.62f, 0.3f, 4f, 2.2f, 16, 6);
            b.Colour = s.Accent;
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? 0.74f : -0.74f, y = i < 2 ? 0.54f : -0.54f;
                b.Ball(x, y, 0f, 0.09f, 5, 3);
            }
            b.Colour = Tint.Dark(s.Main, 0.2f);
            b.Tube(new[] { P3(-0.6f, -0.3f, 0.19f), P3(0f, -0.38f, 0.27f), P3(0.6f, -0.3f, 0.19f) }, 0.014f, 0.014f, 3, Cap.None, Cap.None);
            Eyes(b, 0.26f, 0.2f, 0.22f, 0.11f, Tint.Glow(Tint.White, 70), s.Brow, true, true, 6);
            b.Colour = s.Brow;
            b.Tube(new[] { P3(-0.16f, 0.46f, 0.1f), P3(0f, 0.5f, 0.16f), P3(0.16f, 0.46f, 0.1f) }, 0.024f, 0.024f, 4, Cap.Round, Cap.Round);
            return new Anchor(0f, 0.3f, -0.62f, 0f, 0.5f, false);
        }

        private static Anchor EnSoldier(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.LatheZ(0f, 0f, 10, Cap.Flat, Cap.Round, -0.5f, 0.34f, -0.1f, 0.36f, 0.14f, 0.3f);
            b.Colour = Tint.White;
            b.Sym(() => b.Capsule(P3(0.12f, 0.3f, -0.36f), P3(0.3f, 0.2f, 0.1f), 0.03f, 0.03f, 4));
            b.Colour = 0xFFD9BF;
            b.Ball(0f, 0.04f, 0.34f, 0.26f, 10, 6);
            b.Colour = Tint.Ink;
            b.LatheZ(0f, 0f, 10, Cap.None, Cap.Flat, 0.44f, 0.3f, 0.48f, 0.27f, 0.9f, 0.25f);
            b.Colour = s.Accent;
            b.Torus(0f, 0f, 0.52f, 0.27f, 0.035f, 10, 4);
            b.Ball(0f, 0.1f, 0.98f, 0.1f, 6, 4);
            Eyes(b, 0.11f, 0.25f, 0.38f, 0.055f, s.Eye, Tint.Ink, true, false, 6);
            b.Colour = Tint.Red;
            b.Sym(() => b.Ball(0.17f, 0.2f, 0.26f, 0.05f, 5, 2));
            b.Sym(() =>
            {
                b.Colour = s.Main;
                b.Capsule(P3(0.36f, 0f, 0.06f), P3(0.46f, 0.3f, -0.1f), 0.1f, 0.09f, 6);
                b.Colour = Tint.Gold;
                b.Ball(0.36f, 0f, 0.1f, 0.13f, 6, 3);
            });
            b.Colour = Tint.WoodDark;
            b.Cyl(P3(0.48f, 0.1f, -0.1f), P3(0.48f, 0.94f, 0.0f), 0.035f, 0.03f, 5, Cap.Flat, Cap.Flat);
            WindUpKey(b, P3(0f, -0.34f, -0.1f), 0.5f, Tint.Gold);
            return new Anchor(0f, 1.02f, -0.6f, -0.1f, 0.3f);
        }

        private static Anchor EnMusicBox(MeshBuilder b, Style s)
        {
            b.Colour = s.Main;
            b.RBox(0f, 0f, -0.14f, 0.56f, 0.44f, 0.24f, 0.08f, 2, 1);
            b.Colour = s.Dark;
            using (b.At(0f, -0.44f, 0.1f))
            {
                b.RotX(70f);
                b.RBox(0f, -0.4f, 0f, 0.56f, 0.4f, 0.04f, 0.03f, 1, 1);
            }
            b.Colour = Tint.Gold;
            b.Cyl(P3(-0.36f, 0.05f, 0.16f), P3(0.36f, 0.05f, 0.16f), 0.13f, 0.13f, 10, Cap.Flat, Cap.Flat);
            b.Colour = Tint.Dark(Tint.Gold, 0.3f);
            for (int i = 0; i < 6; i++) b.Ball(-0.3f + 0.12f * i, 0.05f + 0.1f * MathF.Cos(i * 2.1f), 0.16f + 0.1f * MathF.Sin(i * 2.1f) + 0.03f, 0.03f, 4, 2);
            b.Colour = s.Metal;
            b.Tube(new[] { P3(0.56f, 0.05f, -0.1f), P3(0.74f, 0.05f, -0.1f), P3(0.74f, 0.05f, 0.14f) }, 0.035f, 0.035f, 4, Cap.None, Cap.Round);
            b.Colour = s.Accent;
            b.Ball(0.74f, 0.05f, 0.2f, 0.08f, 5, 3);
            // A glowing heart: this one mends its friends.
            b.Colour = Tint.Glow(s.Accent, 230);
            using (b.At(0f, -0.14f, 0.46f))
            {
                b.RotX(40f);
                b.Extrude(Shape2D.Heart(0.36f, 12), -0.04f, 0.04f, 0.3f, 0.03f, true, true);
            }
            MachineEyes(b, s, 0.2f, 0.46f, -0.06f, 0.075f);
            return new Anchor(0f, 0.6f, -0.7f, 0f, 0.5f);
        }

        // =========================================================================================
        //  Theme decorations
        // =========================================================================================

        private static void Decorate(MeshBuilder b, Style s, Anchor a, Plan plan, bool elite)
        {
            float r = MathF.Max(a.R, 0.25f);
            V3 top = a.Top, back = a.Back;
            if (s.Is(Theme.Fruit) && plan != Plan.Crate && plan != Plan.Glider)
            {
                b.Colour = Tint.LeafDark;
                b.Cyl(top, top + P3(0.02f, -0.02f, r * 0.34f), r * 0.07f, r * 0.05f, 5, Cap.None, Cap.Flat);
                Leaf(b, top + P3(0f, 0f, r * 0.26f), top + P3(r * 0.8f, -r * 0.3f, r * 0.5f), r * 0.5f, Tint.Leaf);
            }
            if (s.Is(Theme.Coconut))
            {
                // A coconut-shell cap with its three dark "eyes" and a tuft of fibre.
                b.Colour = 0x6E4A32;
                b.Dome(top.X, top.Y - r * 0.2f, top.Z - r * 0.2f, r * 0.84f, r * 0.84f, r * 0.42f, 10, 3, 'Z', Cap.None);
                b.Colour = 0x4A2F20;
                b.Ball(top.X, top.Y - r * 0.2f, top.Z + r * 0.22f, r * 0.09f, 4, 2);
                b.Sym(() => b.Ball(r * 0.2f, top.Y + r * 0.1f, top.Z + r * 0.18f, r * 0.09f, 4, 2));
                b.Colour = 0xC9A77A;
                for (int i = 0; i < 3; i++) b.Cone(top + P3((i - 1) * r * 0.16f, -r * 0.5f, r * 0.14f), top + P3((i - 1) * r * 0.3f, -r * 0.84f, r * 0.42f), r * 0.07f, 4, Cap.None);
            }
            if (s.Is(Theme.Leaf) && plan != Plan.Plant && plan != Plan.Creeper && plan != Plan.Flower)
            {
                uint leaf = Tint.Leaf;
                Leaf(b, top + P3(0f, -r * 0.1f, 0f), top + P3(r * 0.9f, -r * 0.5f, r * 0.34f), r * 0.55f, leaf);
                Leaf(b, top + P3(0f, -r * 0.1f, 0f), top + P3(-r * 0.8f, -r * 0.6f, r * 0.3f), r * 0.5f, Tint.LeafDark);
                if (s.Word("palm"))
                {
                    b.Colour = Tint.Leaf;
                    using (b.At(0f, 0f, -0.12f))
                        b.Radial(7, i => b.Blade(P3(0f, 0.5f, 0f), P3(0f, 1.04f, -0.08f), V3.UnitZ, 0.26f, 0.03f, 3, 5, 0.6f, 0.1f), 26f);
                }
            }
            if (s.Is(Theme.Fire) && plan != Plan.Droplet)
            {
                Flame(b, back + P3(0f, r * 0.1f, r * 0.2f), back + P3(0f, -r * 1.1f, r * 0.5f), r * 0.6f, 0xFF6A1A, 0xFFE066, V3.UnitZ);
                b.Sym(() => Flame(b, back + P3(r * 0.4f, r * 0.2f, r * 0.1f), back + P3(r * 0.8f, -r * 0.8f, r * 0.3f), r * 0.42f, 0xFF4A1A, 0xFFC84D, V3.UnitZ));
            }
            if (s.Is(Theme.Ice) && plan != Plan.Icicle && plan != Plan.Snowflake && plan != Plan.Snowman)
            {
                b.Colour = Tint.Glow(0xCFF4FF, 120);
                b.Spike(top + P3(0f, -r * 0.5f, -r * 0.3f), top + P3(0f, -r * 1.2f, r * 0.7f), r * 0.3f, 5);
                b.Sym(() => b.Spike(top + P3(r * 0.5f, -r * 0.4f, -r * 0.3f), top + P3(r * 1.1f, -r * 0.9f, r * 0.4f), r * 0.24f, 5));
            }
            if (s.Is(Theme.Neon))
            {
                b.Colour = Tint.Glow(s.Accent, 255);
                b.Sym(() =>
                {
                    b.Wing(5, Cap.Round, Cap.Round, 2f, r * 1.0f, back.Y * 0.4f, top.Z * 0.3f, r * 0.5f, r * 0.03f, r * 1.5f, back.Y * 0.7f, top.Z * 0.5f, r * 0.16f, r * 0.02f);
                });
                b.Colour = s.MetalDark;
                b.Cyl(top, top + P3(0f, -r * 0.2f, r * 0.7f), r * 0.04f, r * 0.03f, 4, Cap.None, Cap.None);
                b.Colour = Tint.Glow(s.Accent, 255);
                b.Box(top.X, top.Y - r * 0.2f, top.Z + r * 0.78f, r * 0.1f, r * 0.1f, r * 0.1f);
            }
            if (s.Is(Theme.Rock) && plan != Plan.Rock && plan != Plan.Geode)
            {
                for (int i = 0; i < 3; i++)
                {
                    float ang = 2.4f + i * 1.1f;
                    V3 c = P3(MathF.Cos(ang) * r * 1.5f, back.Y * 0.5f + MathF.Sin(ang) * r * 0.7f, top.Z * 0.4f);
                    int v0 = b.VertexCount, i0 = b.IndexCount;
                    b.Colour = i == 1 ? Tint.Stone : Tint.Dark(Tint.Stone, 0.3f);
                    b.Ellipsoid(c.X, c.Y, c.Z, r * 0.4f, r * 0.34f, r * 0.3f, 6, 3);
                    b.Displace(v0, i0, c, 0.22f, 2f, s.Seed + (uint)i, true);
                }
            }
            if (s.Is(Theme.Sweet) && plan != Plan.Cupcake && plan != Plan.Donut)
            {
                b.Colour = Tint.Red;
                b.Ball(top.X, top.Y, top.Z + r * 0.2f, r * 0.26f, 7, 4);
                b.Colour = Tint.LeafDark;
                b.Tube(new[] { top + P3(0f, 0f, r * 0.42f), top + P3(r * 0.14f, 0f, r * 0.74f), top + P3(r * 0.36f, 0f, r * 0.8f) }, r * 0.03f, r * 0.025f, 4, Cap.None, Cap.Round);
                uint[] sprinkle = { 0xFFFFFF, 0xFFE14D, 0x6FD3FF, 0xFF6FB1 };
                for (int i = 0; i < 5; i++)
                {
                    float ang = i * 1.3f, d = r * 0.6f;
                    b.Colour = sprinkle[i % sprinkle.Length];
                    b.Capsule(top.X + MathF.Cos(ang) * d, top.Y + MathF.Sin(ang) * d, top.Z - r * 0.12f, top.X + MathF.Cos(ang + 0.3f) * d * 1.15f, top.Y + MathF.Sin(ang + 0.3f) * d * 1.15f, top.Z - r * 0.16f, r * 0.05f, 4);
                }
            }
            if (s.Is(Theme.Gear) && plan != Plan.Soldier && plan != Plan.Clock)
            {
                WindUpKey(b, back + P3(0f, 0f, r * 0.2f), r * 1.1f, Tint.Gold);
                b.Colour = Tint.Dark(Tint.Gold, 0.15f);
                using (b.At(top.X + r * 0.7f, top.Y - r * 0.4f, top.Z - r * 0.1f))
                    b.Extrude(Shape2D.Gear(8, r * 0.36f, r * 0.26f), -r * 0.05f, r * 0.05f);
            }
            if (s.Is(Theme.Wing) && plan != Plan.Bird && plan != Plan.Statue && plan != Plan.Glider && plan != Plan.Moth && plan != Plan.Islet)
            {
                uint feather = s.Is(Theme.Gold) ? 0xFFF3C4 : Tint.White;
                b.Sym(() =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = (10f - 26f * i) * MathX.Deg2Rad, len = r * (1.5f - 0.24f * i);
                        V3 root = P3(r * 0.7f, back.Y * 0.4f, top.Z * 0.5f);
                        b.Colour = i == 0 ? feather : Tint.Dark(feather, 0.08f * i);
                        b.Blade(root, root + P3(MathF.Cos(ang) * len, MathF.Sin(ang) * len, r * 0.2f), V3.UnitZ, r * 0.5f, r * 0.08f, 3, 5, 0.6f, 0.06f);
                    }
                });
            }
            if (s.Is(Theme.Gold) && plan != Plan.Islet)
            {
                b.Colour = Tint.Glow(0xFFE89A, 220);
                b.Torus(top.X, top.Y - r * 0.1f, top.Z + r * 0.5f, r * 0.6f, r * 0.05f, 14, 4, 'Z', r * 0.04f);
            }
            if (s.Is(Theme.Void) && plan != Plan.Gate && plan != Plan.Rift)
            {
                using (b.At(0f, (top.Y + back.Y) * 0.3f, top.Z * 0.4f))
                {
                    b.RotX(16f);
                    b.RotY(14f);
                    b.Colour = Tint.Glow(s.Accent, 170);
                    float rr = MathF.Max(1.02f, r * 1.9f);
                    b.Torus(0f, 0f, 0f, rr, 0.03f, 20, 3, 'Z', 0.02f);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ball(rr, 0f, 0f, 0.06f, 5, 3);
                    b.Ball(-rr * 0.7f, rr * 0.7f, 0f, 0.045f, 5, 3);
                }
            }
            if (s.Is(Theme.Dream) && plan != Plan.Moth)
            {
                b.Colour = s.MetalDark;
                b.Tube(new[] { top, top + P3(r * 0.1f, -r * 0.1f, r * 0.5f), top + P3(r * 0.4f, -r * 0.2f, r * 0.8f) }, r * 0.03f, r * 0.03f, 4, Cap.None, Cap.None, 2);
                StarShape(b, top.X + r * 0.44f, top.Y - r * 0.22f, top.Z + r * 0.86f, r * 0.34f, r * 0.06f, Tint.Glow(0xFFF3A0, 255));
            }
            if (s.Is(Theme.Night) && plan != Plan.Gargoyle)
            {
                b.Sym(() =>
                {
                    b.Colour = Tint.Mix(s.Dark, 0x2B1B3D, 0.6f);
                    b.Tube(new[] { top + P3(r * 0.4f, 0f, -r * 0.1f), top + P3(r * 0.7f, -r * 0.1f, r * 0.4f), top + P3(r * 0.56f, r * 0.2f, r * 0.74f) }, r * 0.16f, r * 0.03f, 5, Cap.None, Cap.Point, 2);
                });
            }
            if (s.Is(Theme.Water) && plan != Plan.Jelly && plan != Plan.Fish)
            {
                b.Colour = Tint.Glow(0xC8F4FF, 90);
                b.Ball(back.X + r * 0.6f, back.Y - r * 0.2f, top.Z * 0.6f, r * 0.26f, 7, 4);
                b.Ball(back.X - r * 0.4f, back.Y - r * 0.5f, top.Z * 0.8f, r * 0.18f, 6, 3);
                b.Ball(back.X + r * 0.1f, back.Y - r * 0.8f, top.Z * 0.5f, r * 0.12f, 5, 3);
            }
            if (s.Is(Theme.Storm) && plan != Plan.Cloud)
            {
                b.Colour = Tint.Glow(0xFFE14D, 255);
                b.Sym(() =>
                {
                    using (b.At(r * 0.6f, top.Y - r * 0.2f, top.Z + r * 0.36f, 160f))
                        b.Extrude(Shape2D.Bolt(r * 0.44f, r * 0.9f), -r * 0.04f, r * 0.04f);
                });
            }
            if (elite)
            {
                // Elites wear a small crown of the accent colour.
                b.Colour = Tint.Glow(Tint.Gold, 120);
                using (b.At(top.X, top.Y, top.Z))
                    b.Radial(5, i => b.Cone(P3(0f, r * 0.26f, 0f), P3(0f, r * 0.34f, r * 0.4f), r * 0.1f, 4, Cap.None));
            }
        }
    }
}
