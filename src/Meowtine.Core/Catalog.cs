namespace Meowtine.Core;

public record Breed(string Id, string Name, string Trait, string Hello, string Yay, string AllDone, string Nudge, bool Locked = false)
{
    // How this cat says it, such as "ok so: drink water!!"
    // Calico starts a new sentence with the habit, so it keeps its capital letter.
    public string Remind(string habit) => Nudge.Replace("{h}",
        habit == "" || Id == "calico" ? habit : char.ToLower(habit[0]) + habit[1..]);
}
public record Item(string Id, string Name, string Slot, int Price);
public record FishPack(string Id, int Fish, int Cents)
{
    public string PriceText => FormattableString.Invariant($"US${Cents / 100m:0.00}");
}
public record Slot(string Id, string Title);

// Everything you can choose from: cats, things to wear and things for the room.
public static class Catalog
{
    public static readonly List<Breed> Breeds =
    [
        new("tuxedo", "Tuxedo",
            "A formal butler. Always on time.", "Good day. Shall we begin?",
            "Splendidly done.", "A flawless day. I shall polish the silver.",
            "If I may: {h}."),
        new("orange", "Orange",
            "Pure chaos. One brain cell.", "hi!! what are we doing",
            "we did it!! what did we do", "ALL of them?? we are geniuses",
            "ok so: {h}!!"),
        new("tabby", "Tabby",
            "Your dependable best friend.", "Hey you. Ready when you are.",
            "Knew you could.", "Whole list done. Same time tomorrow?",
            "Hey, it is time: {h}."),
        new("ragdoll", "Ragdoll",
            "Sleepy, soft and very gentle.", "Oh, hello. No rush.",
            "Lovely. Now a small nap.", "All done. Come lie down.",
            "Whenever you are ready: {h}."),
        new("black", "Black",
            "A mysterious goth. Secretly sweet.", "I sensed you coming.",
            "The stars foresaw this.", "The prophecy is complete.",
            "The moon whispers: {h}."),
        new("calico", "Calico",
            "A sassy diva with high standards.", "Finally. I was waiting.",
            "Okay, I am impressed.", "Iconic. Take a bow.",
            "Ahem. {h}. I am waiting."),
        new("siamese", "Siamese",
            "Dramatic. Knows all the gossip.", "You will NOT believe today.",
            "I am telling EVERYONE.", "I am weeping. Bravo!",
            "BREAKING NEWS: {h}!"),
        new("glitch", "Glitch",
            "Fell out of an old CD-ROM.", "me0w.exe is ready",
            "+1 +1 +1", "100% complete",
            "reminder.exe: {h}", Locked: true),
    ];

    // Things your cat wears or plays with.
    public static readonly List<Item> Clothes =
    [
        new("bell", "Bell collar", "neck", 0),
        new("tag", "Heart tag collar", "neck", 10),
        new("bowtie", "Bow tie", "neck", 10),
        new("bandana", "Bandana", "neck", 15),
        new("studs", "Studded collar", "neck", 15),
        new("ribbon", "Ribbon bow", "neck", 20),
        new("scarf", "Knitted scarf", "neck", 25),
        new("yarn", "Yarn ball", "side", 0),
        new("mouse", "Toy mouse", "side", 10),
        new("wand", "Feather wand", "side", 15),
        new("kicker", "Fish toy", "side", 15),
        new("daisyclip", "Daisy clip", "head", 10),
        new("earbow", "Ear bow", "head", 10),
        new("party", "Party hat", "head", 15),
        new("beanie", "Bobble hat", "head", 20),
        new("glasses", "Round glasses", "face", 15),
    ];

    // Things for the room.
    public static readonly List<Item> Decor =
    [
        new("post", "Scratching post", "left", 15),
        new("box", "Cardboard box", "left", 10),
        new("bed", "Cat bed", "left", 20),
        new("tunnel", "Play tunnel", "left", 25),
        new("carrier", "Cat carrier", "left", 25),
        new("tent", "Cat tent", "left", 35),
        new("chair", "Armchair", "left", 45),
        new("bowl", "Fish bowl", "right", 20),
        new("grass", "Cat grass", "right", 15),
        new("jar", "Treat jar", "right", 20),
        new("basket", "Toy basket", "right", 25),
        new("lamp", "Lamp", "right", 30),
        new("fountain", "Water fountain", "right", 40),
        new("picture", "Fish picture", "hang", 15),
        new("clock", "Cat clock", "hang", 20),
        new("shelf", "Wall shelf", "hang", 25),
        new("window", "Window", "hang", 35),
        new("jingle", "Jingle ball", "toy", 5),
        new("dish", "Food bowl", "toy", 10),
        new("plush", "Plush fish", "toy", 15),
        new("slippers", "Fuzzy slippers", "toy", 20),
        new("track", "Ball track", "toy", 25),
        new("dots", "Polka dots", "wall", 0),
        new("clouds", "Cloud sky", "wall", 20),
        new("checker", "Lilac check", "wall", 30),
        new("lime", "Lime rug", "rug", 10),
        new("daisy", "Daisy rug", "rug", 15),
        new("star", "Star rug", "rug", 25),
    ];

    public static readonly List<Item> Items = [.. Clothes, .. Decor];

    // Fish you can pay for. The server uses this list too, so prices can't be changed by a device.
    public static readonly List<FishPack> FishPacks =
    [
        new("small", 50, 99), new("medium", 200, 299), new("large", 500, 599),
    ];

    public static readonly List<Slot> CatSlots =
    [
        new("neck", "Neck"), new("side", "Beside your cat"), new("head", "Head"), new("face", "Eyes"),
    ];

    public static readonly List<Slot> RoomSlots =
    [
        new("left", "Left side"), new("right", "Right side"), new("hang", "On the wall"),
        new("toy", "On the floor"), new("wall", "Wallpaper"), new("rug", "Rugs"),
    ];

    // What the room looks like before anyone changes it: wallpaper and a bare floor.
    public static readonly Dictionary<string, string> StartingRoom = new()
    {
        ["wall"] = "dots",
    };

    public static Breed BreedById(string id) => Breeds.First(b => b.Id == id);
}
