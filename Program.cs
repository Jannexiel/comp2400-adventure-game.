using System.Text;

Console.OutputEncoding = Encoding.UTF8;
new Game().Run();

interface ICommand { bool HasValidArguments(string[] args); void Execute(Game game, string[] args); }

sealed class Room(string name, string description, bool isDark = false)
{
    public string Name { get; } = name;
    public string Description { get; } = description;
    public bool IsDark { get; } = isDark;
    public Dictionary<string, Room> Exits { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Door> Doors { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<Item> Items { get; } = [];
    public List<Creature> Creatures { get; } = [];
    public void Connect(string direction, Room other) => Exits[direction] = other;
    public void AttachDoor(string direction, Door door) => Doors[direction] = door;
    public Door? GetDoor(string direction) => Doors.GetValueOrDefault(direction);
    public bool HasLight => !IsDark || Items.OfType<Lamp>().Any(x => x.IsOn) || Game.CurrentPlayer?.Inventory.OfType<Lamp>().Any(x => x.IsOn) == true;
}

abstract class Item(string name, string description)
{
    public string Name { get; } = name;
    public string Description { get; } = description;
    public virtual bool Use(Game game) { Console.WriteLine($"The {Name} has no effect right now."); return false; }
}
sealed class Lamp() : Item("Lamp", "A brass lamp, old but serviceable.")
{
    public bool IsOn { get; private set; }
    public override bool Use(Game game) { IsOn = !IsOn; Console.WriteLine(IsOn ? "You switch on the Lamp. Its warm glow fills this room." : "You switch off the Lamp."); return true; }
}
sealed class Potion() : Item("Potion", "A small bottle of restorative red liquid.")
{
    public override bool Use(Game game) { if (!game.Player.IsWounded) { Console.WriteLine("You are already healthy; you save the Potion."); return false; } game.Player.IsWounded = false; game.Player.Inventory.Remove(this); Console.WriteLine("The Potion restores you to health and is consumed."); return true; }
}
sealed class Weapon() : Item("Weapon", "A sturdy iron sword.")
{
    public override bool Use(Game game) { var goblin = game.Player.CurrentRoom.Creatures.OfType<Goblin>().FirstOrDefault(x => x.IsActive); if (goblin is null) { Console.WriteLine("You swing at empty air. Nothing happens."); return false; } goblin.IsActive = false; Console.WriteLine("You drive the Goblin away. The guarded passage is clear."); return true; }
}
sealed class KeyItem(string name) : Item(name, "A key cut to fit a particular lock.");
sealed class Treasure() : Item("Treasure", "A glittering cache of jewels.");

sealed class Door(string name, Item? requiredKey = null, bool locked = false)
{
    public string Name { get; } = name;
    public bool IsLocked { get; private set; } = locked;
    public bool IsOpen { get; private set; }
    public bool TryOpen(Player player)
    {
        if (IsOpen) { Console.WriteLine($"The {Name} is already open."); return false; }
        if (IsLocked)
        {
            if (requiredKey is null || !player.Inventory.Any(x => ReferenceEquals(x, requiredKey))) { Console.WriteLine($"The {Name} is locked. You do not have its key."); return false; }
            IsLocked = false;
        }
        IsOpen = true; Console.WriteLine($"You open the {Name}."); return true;
    }
}
abstract class Creature(string name) { public string Name { get; } = name; }
sealed class Goblin() : Creature("Goblin") { public bool IsActive { get; set; } = true; }

sealed class Player(Room start)
{
    public Room CurrentRoom { get; set; } = start;
    public string? ReturnDirection { get; set; }
    public List<Item> Inventory { get; } = [];
    public bool IsWounded { get; set; }
    public bool IsDead { get; set; }
    public bool HasTreasure { get; set; }
    public bool TryMove(string direction)
    {
        direction = direction.ToUpperInvariant();
        if (!new[] { "NORTH", "SOUTH", "EAST", "WEST" }.Contains(direction)) { Console.WriteLine("That direction is not supported."); return false; }
        if (!CurrentRoom.Exits.TryGetValue(direction, out var destination)) { Console.WriteLine("There is no exit in that direction."); return false; }
        var door = CurrentRoom.GetDoor(direction);
        if (door is not null && !door.IsOpen) { Console.WriteLine($"The {door.Name} is closed."); return false; }
        var goblin = CurrentRoom.Creatures.OfType<Goblin>().FirstOrDefault(x => x.IsActive);
        if (goblin is not null && direction == "EAST")
        {
            if (IsWounded) { IsDead = true; Console.WriteLine("The Goblin strikes again. You have been defeated."); return false; }
            IsWounded = true; Console.WriteLine("The Goblin blocks the way and wounds you. You retreat."); return false;
        }
        ReturnDirection = Opposite(direction); CurrentRoom = destination; return true;
    }
    public static string Opposite(string d) => d.ToUpperInvariant() switch { "NORTH" => "SOUTH", "SOUTH" => "NORTH", "EAST" => "WEST", _ => "EAST" };
}

sealed class Game
{
    static readonly HashSet<string> Directions = new(["NORTH", "SOUTH", "EAST", "WEST"], StringComparer.OrdinalIgnoreCase);
    public static Player? CurrentPlayer { get; private set; }
    public Player Player { get; }
    readonly Dictionary<string, ICommand> commands = new(StringComparer.OrdinalIgnoreCase);
    readonly Room entrance, gallery, archive, storage, armory, den, vault;
    readonly Door ironDoor, chestDoor;
    readonly Item ironKey, chestKey;
    bool leverPulled;
    bool running = true;

    public Game()
    {
        entrance = new("Entrance", "A broad stone entry hall. A passage leads east.");
        gallery = new("Gallery", "Dusty portraits line the walls. Dark passages lead north and east; the entrance is west.");
        archive = new("Archive", "Shelves of brittle books surround you.", true);
        storage = new("Storage", "A low, lamp-lit storeroom lies beyond an iron doorway.");
        armory = new("Armory", "Rusty weapons hang beside an old supply chest.");
        den = new("Goblin Den", "A foul-smelling den. A narrow guarded passage leads east.");
        vault = new("Treasure Vault", "A sealed chamber holds an ancient chest.");
        Connect(entrance, "EAST", gallery); Connect(gallery, "WEST", entrance);
        Connect(gallery, "NORTH", archive); Connect(archive, "SOUTH", gallery);
        Connect(gallery, "EAST", storage); Connect(storage, "WEST", gallery);
        Connect(storage, "EAST", armory); Connect(armory, "WEST", storage);
        Connect(armory, "NORTH", den); Connect(den, "SOUTH", armory);
        // Lever-controlled access is enabled by connecting the vault passage.
        Connect(den, "EAST", vault); Connect(vault, "WEST", den);
        ironKey = new KeyItem("Iron Key"); chestKey = new KeyItem("Gold Key");
        ironDoor = new Door("Iron Door", ironKey, true); chestDoor = new Door("Treasure Chest", chestKey, true);
        gallery.AttachDoor("EAST", ironDoor); storage.AttachDoor("WEST", ironDoor);
        vault.AttachDoor("NORTH", chestDoor);
        gallery.Items.Add(new Lamp()); archive.Items.Add(ironKey);
        armory.Items.Add(new Weapon()); armory.Items.Add(new Potion()); den.Creatures.Add(new Goblin());
        vault.Items.Add(chestKey);
        var start = new Room("Start", ""); Player = new Player(entrance); CurrentPlayer = Player;
        commands["GO"] = new GoCommand(); commands["LOOK"] = new LookCommand(); commands["TAKE"] = new TakeCommand(); commands["DROP"] = new DropCommand(); commands["USE"] = new UseCommand(); commands["OPEN"] = new OpenCommand(); commands["INTERACT"] = new InteractCommand(); commands["INVENTORY"] = new InventoryCommand();
    }
    static void Connect(Room a, string d, Room b) => a.Connect(d, b);
    public void Run()
    {
        Console.WriteLine("=== THE LAST LANTERN ===\nFind the treasure. Type HELP for commands, QUIT to leave."); ShowRoom();
        while (running && !Player.IsDead && !Player.HasTreasure)
        {
            Console.Write("\n> "); var input = Console.ReadLine(); if (input is null) break;
            var parts = input.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries); if (parts.Length == 0) continue;
            var verb = parts[0].ToUpperInvariant(); var arg = parts.Length > 1 ? parts[1].Trim() : "";
            if (verb == "QUIT")
            {
                if (arg.Length > 0) { Console.WriteLine("QUIT takes no arguments."); continue; }
                running = false; Console.WriteLine("You leave the dungeon."); break;
            }
            if (verb == "HELP") { Help(); continue; }
            if (!commands.TryGetValue(verb, out var command)) { Console.WriteLine("Unknown command. Type HELP for the command list."); continue; }
            var args = arg.Length == 0 ? Array.Empty<string>() : new[] { arg };
            if (!command.HasValidArguments(args)) { Console.WriteLine("That command needs an argument (or does not accept one)."); continue; }
            if (InUnlitDarkness() && !IsDarknessSafe(verb, arg)) { GrueDefeat(verb, arg); break; }
            command.Execute(this, args);
        }
        if (Player.HasTreasure) Console.WriteLine("\nYou claim the treasure. You win!");
        else if (Player.IsDead) Console.WriteLine("\nGAME OVER");
    }
    bool InUnlitDarkness() => Player.CurrentRoom.IsDark && !Player.CurrentRoom.HasLight;
    bool IsDarknessSafe(string verb, string arg) => verb.Equals("USE", StringComparison.OrdinalIgnoreCase) && arg.Equals("LAMP", StringComparison.OrdinalIgnoreCase) && Player.Inventory.OfType<Lamp>().Any(x => !x.IsOn)
        || verb.Equals("GO", StringComparison.OrdinalIgnoreCase) && Directions.Contains(arg) && arg.Equals(Player.ReturnDirection, StringComparison.OrdinalIgnoreCase);
    void GrueDefeat(string verb, string arg)
    {
        var line = verb switch { "GO" => Directions.Contains(arg) ? "You stride into the dark, away from the passage you entered. Something hungry moves." : "You lurch into unseen stone. Claws answer from the dark.", "INVENTORY" => "You focus on your belongings. In the darkness, something finds you first.", "DROP" => "You fumble blindly with your pack. A wet breath brushes your neck.", "TAKE" => "You reach into the dark. A cold hand closes around yours.", "LOOK" => "You peer into blackness. Two eyes peer back.", "OPEN" => "You feel for the object in the dark; the Grue reaches you first.", _ => "The darkness stirs. The Grue strikes before you can act." };
        Console.WriteLine(line + " The Grue defeats you."); Player.IsDead = true;
    }
    public void ShowRoom()
    {
        var r = Player.CurrentRoom;
        if (!r.HasLight) { Console.WriteLine("It is pitch dark here. You cannot make out the room."); return; }
        Console.WriteLine($"\n{r.Name}\n{r.Description}");
        Console.WriteLine("Exits: " + (r.Exits.Count == 0 ? "none" : string.Join(", ", r.Exits.Keys)));
        Console.WriteLine("Items: " + (r.Items.Count == 0 ? "(none)" : string.Join(", ", r.Items.Select(i => i.Name))));
        foreach (var pair in r.Doors) Console.WriteLine($"{pair.Key}: {pair.Value.Name} ({(pair.Value.IsLocked ? "locked" : pair.Value.IsOpen ? "open" : "closed")})");
        foreach (var c in r.Creatures.OfType<Goblin>().Where(x => x.IsActive)) Console.WriteLine($"Creature: {c.Name} (dangerous)");
        if (Player.IsWounded) Console.WriteLine("You are wounded.");
    }
    public bool Take(string name)
    {
        var item = Player.CurrentRoom.Items.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (item is null) { Console.WriteLine($"There is no {name} here."); return false; }
        Player.CurrentRoom.Items.Remove(item); Player.Inventory.Add(item); Console.WriteLine($"Taken: {item.Name}."); if (item is Treasure) Player.HasTreasure = true; return true;
    }
    public void Drop(string name)
    {
        var item = Player.Inventory.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (item is null) { Console.WriteLine($"You are not carrying {name}."); return; }
        Player.Inventory.Remove(item); Player.CurrentRoom.Items.Add(item); Console.WriteLine($"Dropped: {item.Name}.");
    }
    public void Use(string name)
    {
        var item = Player.Inventory.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (item is null) { Console.WriteLine($"You are not carrying {name}."); return; }
        item.Use(this);
    }
    public void Open(string name)
    {
        var door = Player.CurrentRoom.Doors.Values.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (door is null) { Console.WriteLine($"There is no openable {name} here."); return; }
        door.TryOpen(Player);
        if (ReferenceEquals(door, chestDoor) && door.IsOpen && !vault.Items.Any(x => x is Treasure)) vault.Items.Add(new Treasure());
    }
    public void Interact(string name)
    {
        if (!name.Equals("LEVER", StringComparison.OrdinalIgnoreCase) || Player.CurrentRoom != armory) { Console.WriteLine($"There is nothing named {name} to interact with here."); return; }
        if (leverPulled) { Console.WriteLine("The Lever is already pulled; the passage is open."); return; }
        leverPulled = true; // turn a previously unavailable route into an exit
        armory.Connect("EAST", den); den.Connect("WEST", armory);
        Console.WriteLine("You pull the Lever. A hidden passage opens to the east.");
    }
    public void ShowInventory() => Console.WriteLine("Inventory: " + (Player.Inventory.Count == 0 ? "(empty)" : string.Join(", ", Player.Inventory.Select(x => x.Name))));
    static void Help() => Console.WriteLine("GO <direction> | LOOK | TAKE <object> | DROP <object> | USE <object> | OPEN <object> | INTERACT <object> | INVENTORY | QUIT");
}

sealed class GoCommand : ICommand
{
    public bool HasValidArguments(string[] a) => a.Length == 1 && a[0].Length > 0;
    public void Execute(Game g, string[] a) { if (g.Player.TryMove(a[0])) g.ShowRoom(); }
}
sealed class LookCommand : ICommand { public bool HasValidArguments(string[] a) => a.Length == 0; public void Execute(Game g, string[] a) => g.ShowRoom(); }
sealed class TakeCommand : ICommand { public bool HasValidArguments(string[] a) => a.Length == 1 && a[0].Length > 0; public void Execute(Game g, string[] a) => g.Take(a[0]); }
sealed class DropCommand : ICommand { public bool HasValidArguments(string[] a) => a.Length == 1 && a[0].Length > 0; public void Execute(Game g, string[] a) => g.Drop(a[0]); }
sealed class UseCommand : ICommand { public bool HasValidArguments(string[] a) => a.Length == 1 && a[0].Length > 0; public void Execute(Game g, string[] a) => g.Use(a[0]); }
sealed class OpenCommand : ICommand { public bool HasValidArguments(string[] a) => a.Length == 1 && a[0].Length > 0; public void Execute(Game g, string[] a) => g.Open(a[0]); }
sealed class InteractCommand : ICommand { public bool HasValidArguments(string[] a) => a.Length == 1 && a[0].Length > 0; public void Execute(Game g, string[] a) => g.Interact(a[0]); }
sealed class InventoryCommand : ICommand { public bool HasValidArguments(string[] a) => a.Length == 0; public void Execute(Game g, string[] a) => g.ShowInventory(); }

