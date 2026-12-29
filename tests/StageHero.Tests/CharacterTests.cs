using StageHero.Careers;
using StageHero.Characters;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class CastingTests
{
    private static readonly IntPtr Player = new(1), Boss = new(2);

    private readonly Casting _casting = new();

    public CastingTests() => _casting.Begin(Player);

    [Fact]
    public void Only_the_player_becomes_the_character_they_picked()
    {
        Assert.Equal(Role.Picked, _casting.RoleOf(Player, "Usual", "Pick"));
        Assert.Equal(Role.AsAlways, _casting.RoleOf(Boss, "A", "Pick"));
        Assert.Equal(Role.AsAlways, _casting.RoleOf(null, "B", "Pick"));
    }

    [Fact]
    public void The_player_can_come_after_the_boss()
    {
        Assert.Equal(Role.AsAlways, _casting.RoleOf(Boss, "A", "Pick"));
        Assert.Equal(Role.Picked, _casting.RoleOf(Player, "A", "Pick"));
    }

    [Fact]
    public void Someone_who_would_be_the_same_person_as_the_player_makes_way_for_the_usual_character()
    {
        Assert.Equal(Role.StandIn, _casting.RoleOf(null, "Pick", "Pick"));
        Assert.Equal(0, _casting.StandIn(new[] { "Usual", "A", "B" }, "Pick", 0.9));
        Assert.Equal(Role.StandIn, _casting.RoleOf(null, "Usual", "Pick")); // now they are taken too
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(0.99, 4)]
    [InlineData(1, 4)]
    public void Someone_else_comes_if_the_usual_character_is_taken(double chance, int expected)
    {
        _casting.RoleOf(null, "A", "Pick");
        Assert.Equal(expected, _casting.StandIn(new[] { "Pick", "Pick", "A", "B", "C" }, "Pick", chance)); // the player picked another look of their usual character
    }

    [Fact]
    public void Nobody_comes_if_nobody_is_free()
    {
        _casting.RoleOf(null, "A", "Pick");
        Assert.Null(_casting.StandIn(new[] { "Pick", "A" }, "Pick", 0));
    }

    [Fact]
    public void Each_song_begins_with_an_empty_stage()
    {
        _casting.RoleOf(null, "A", "Pick");
        _casting.Begin(Player);
        Assert.Equal(Role.AsAlways, _casting.RoleOf(null, "A", "Pick"));
    }
}

public class CharacterPageTests
{
    private static readonly IReadOnlyList<OwnedGuitar> Guitars = new[] { G("Red V", "V"), G("Blue V", "V"), G("Red Star", "Star") };

    private static readonly Closet Closet = new(
        new[] { P("Zed", 1), P("Émile", 3), P("Ada", 2), P("Eve", 1) }, Guitars, "Ada - Look 2", "Plain V");

    [Fact]
    public void It_starts_with_the_players_own_character_and_then_everyone_by_name()
    {
        var page = Open(null);
        Assert.True(page.IsFirstTime);
        Assert.Equal(new[] { null, "Ada", "Émile", "Eve", "Zed" }, Enumerable.Range(0, page.Count).Select(row => page.PersonAt(row)?.Name));
        Assert.Equal((0, 0), (page.Selected, page.Current));
        Assert.Equal(new Pick(null, null), page.Pick);
        Assert.Equal(("Ada - Look 2", "Plain V"), page.Names);
    }

    [Fact]
    public void It_opens_on_who_plays_now()
    {
        var page = Open(new Pick("Émile2", "Blue V"));
        Assert.False(page.IsFirstTime);
        Assert.Equal((2, 2), (page.Selected, page.Current));
        Assert.Equal((2, "Blue V"), (page.LookNumber, page.Guitar!.Id));
        Assert.Equal(new Pick("Émile2", "Blue V"), page.Pick);
    }

    [Fact]
    public void A_character_that_is_gone_is_not_the_one_who_plays()
    {
        var page = Open(new Pick("Gone1", "Blue V"));
        Assert.False(page.IsFirstTime);
        Assert.Equal((0, 0), (page.Selected, page.Current));
        Assert.Equal(new Pick(null, null), page.Pick);
    }

    [Fact]
    public void Without_a_guitar_that_is_gone_the_player_has_their_own() => Assert.Equal(new Pick("Eve1", null), Open(new Pick("Eve1", "Gone")).Pick);

    [Fact]
    public void Blue_goes_round_the_looks_of_one_person_and_each_keeps_theirs()
    {
        var page = Open(null);
        Assert.False(Press(page, MenuButton.Blue)); // the usual character has the look from Stage Tour
        Press(page, MenuButton.Down);
        Assert.True(Press(page, MenuButton.Blue));
        Assert.Equal(("Ada2", 2), (page.Pick.Character, page.LookNumber));
        Press(page, MenuButton.Down);
        Assert.Equal("Émile1", page.Pick.Character);
        Press(page, MenuButton.Up);
        Assert.Equal("Ada2", page.Pick.Character);
        Press(page, MenuButton.Blue);
        Assert.Equal("Ada1", page.Pick.Character);
    }

    [Fact]
    public void Yellow_goes_round_the_guitars_from_the_players_own()
    {
        var page = Open(null);
        Assert.False(Press(page, MenuButton.Yellow));
        Press(page, MenuButton.Down);
        var seen = new List<string?>();
        for (var i = 0; i < 4; i++)
        {
            Assert.True(Press(page, MenuButton.Yellow));
            seen.Add(page.Pick.Guitar);
        }

        Assert.Equal(new[] { "Red Star", "Blue V", "Red V", null }, seen); // by kind, and then by name
    }

    [Fact]
    public void Orange_and_yellow_go_to_the_next_kind_of_guitar()
    {
        var page = Open(new Pick("Ada1", null));
        page.Press(MenuButton.Orange, MenuPhase.Press);
        var seen = new List<string?>();
        for (var i = 0; i < 3; i++)
        {
            Press(page, MenuButton.Yellow);
            seen.Add(page.Pick.Guitar);
        }

        Assert.Equal(new[] { "Red Star", "Blue V", null }, seen);
    }

    [Fact]
    public void Someone_who_was_picked_keeps_the_guitar_while_the_player_looks_around()
    {
        var page = Open(new Pick("Ada1", "Red V"));
        Press(page, MenuButton.Up);
        Assert.Null(page.Pick.Guitar);
        Press(page, MenuButton.Down);
        Assert.Equal("Red V", page.Pick.Guitar);
    }

    [Fact]
    public void A_strum_goes_round_and_with_orange_to_the_next_letter()
    {
        var page = Open(null);
        Press(page, MenuButton.Up);
        Assert.Equal("Zed", page.Person!.Name);
        Press(page, MenuButton.Down);
        Assert.Null(page.Person);
        Assert.False(page.Press(MenuButton.Up, MenuPhase.Repeat)); // holding the strum bar stops at the end

        page.Press(MenuButton.Orange, MenuPhase.Press);
        Assert.Equal(new[] { "Ada", "Émile", "Zed", "Zed" }, Go(MenuButton.Down, 4)); // É is an E
        Assert.Equal(new[] { "Émile", "Ada", null, null }, Go(MenuButton.Up, 4));

        page.Press(MenuButton.Orange, MenuPhase.Press);
        page.ForgetHeldButtons();
        Assert.Equal(new[] { "Ada", "Émile", "Eve" }, Go(MenuButton.Down, 3));

        IEnumerable<string?> Go(MenuButton button, int times) => Enumerable.Range(0, times).Select(_ =>
        {
            Press(page, button);
            return page.Person?.Name;
        }).ToList();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Every_button_works_with_hardly_anyone_to_pick_from(int people)
    {
        var page = new CharacterPage(Campaign.TheLastSignal, new Closet(Closet.People.Take(people).ToList(), Array.Empty<OwnedGuitar>(), "Me", "Mine"), null);
        for (var row = 0; row <= people; row++)
        {
            foreach (var button in Enum.GetValues<MenuButton>())
            foreach (var phase in Enum.GetValues<MenuPhase>())
            {
                page.Press(button, phase);
                Assert.InRange(page.Selected, 0, people);
                Assert.Null(page.Pick.Guitar);
            }

            page.Press(MenuButton.JumpEnd, MenuPhase.Press);
        }
    }

    private static CharacterPage Open(Pick? now) => new(Campaign.TheLastSignal, Closet, now);

    private static bool Press(CharacterPage page, MenuButton button) => page.Press(button, MenuPhase.Press);

    private static Person P(string name, int looks) => new(name, "", Enumerable.Range(1, looks).Select(i => new Outfit($"{name}{i}", $"Look {i}")).ToList());

    private static OwnedGuitar G(string name, string kind) => new(name, name, kind);
}

public class CharacterTextsTests
{
    private const int MostLetters = 132; // what fits in the line below the pages

    private static readonly Closet Closet = new(
        new[]
        {
            new Person("Fraser Strathmore", "About Fraser.", new[] { new Outfit("f1", "Original look"), new Outfit("f2", "Rustbelt Drifter") }), new Person("Eve", "", new[] { new Outfit("e", "Original look") }),
        },
        new[] { new OwnedGuitar("g", "Red V", "V") }, "Ada", "Plain V");

    [Theory]
    [InlineData("Amara Cruz - Neon Valkyrie", "Neon Valkyrie")]
    [InlineData("Amara Cruz, Neon Valkyrie", "Neon Valkyrie")]
    [InlineData("Neon Valkyrie", "Neon Valkyrie")]
    [InlineData("Amara Cruz", "Original look")]
    public void A_look_is_named_without_the_person(string name, string expected) => Assert.Equal(expected, CharacterTexts.LookName("Amara Cruz", name));

    [Fact]
    public void The_first_page_says_who_is_on_stage()
    {
        Assert.Equal("On stage in The Last Signal: your usual character.", OnStage(null));
        Assert.Equal("On stage in The Last Signal: your usual character.", OnStage(new Pick(null, null)));
        Assert.Equal("On stage in The Last Signal: Fraser Strathmore, Rustbelt Drifter.", OnStage(new Pick("f2", "g")));
        Assert.Equal("On stage in The Last Signal: Eve.", OnStage(new Pick("e", null)));
        Assert.Equal("On stage in The Last Signal: Eve, with your usual guitar, because your pick is not unlocked now.", OnStage(new Pick("e", "gone")));
        Assert.Equal("On stage in The Last Signal: your usual character, because Zed - Night Owl is not unlocked now.", OnStage(new Pick("z", "g")));
        Assert.Equal("On stage in The Last Signal: your usual character, because your pick is not unlocked now.", OnStage(new Pick("unknown", "g")));
    }

    [Fact]
    public void The_player_hears_why_their_pick_does_not_play()
    {
        Assert.Null(Missing(null));
        Assert.Null(Missing(new Pick(null, null)));
        Assert.Null(Missing(new Pick("f2", "g")));
        Assert.StartsWith("Zed - Night Owl is not unlocked now, so your usual character plays.", Missing(new Pick("z", null)));
        Assert.StartsWith("The character you picked is not unlocked now", Missing(new Pick("unknown", null)));
        Assert.StartsWith("The guitar you picked is not unlocked now, so you play your usual one.", Missing(new Pick("e", "gone")));
    }

    [Fact]
    public void Everything_fits_in_its_line()
    {
        static string LongestName(string id) => "Fraser Strathmore - Rustbelt Drifter";
        var picks = new[] { new Pick("f2", "gone"), new Pick("gone", null) };
        Assert.All(picks, pick => Assert.InRange(CharacterTexts.OnStage(Campaign.TheLastSignal, pick, Closet, LongestName).Length, 1, MostLetters));
        Assert.All(picks, pick => Assert.InRange(CharacterTexts.Missing(pick, Closet, LongestName)!.Length, 1, MostLetters));
    }

    [Fact]
    public void The_page_says_what_matters_most()
    {
        var first = new CharacterPage(Campaign.TheLastSignal, Closet, null);
        Assert.Contains("change this at any time", CharacterTexts.Hint(first, venuesAreOff: false));
        Assert.Contains("Venues are off", CharacterTexts.Hint(first, venuesAreOff: true));
        Assert.Contains("If you change them in Stage Tour", CharacterTexts.About(first));

        var later = new CharacterPage(Campaign.TheLastSignal, Closet, new Pick("f1", null));
        Assert.Contains("next kind of guitar", CharacterTexts.Hint(later, venuesAreOff: false));
        Assert.Equal("About Fraser.", CharacterTexts.About(later));
        Assert.Equal("This is who plays in every stage of The Last Signal, on every difficulty.", CharacterTexts.Follows(later));

        var alone = new CharacterPage(Campaign.TheLastSignal, Closet with { People = Array.Empty<Person>() }, null);
        Assert.Contains("no other characters", CharacterTexts.Hint(alone, venuesAreOff: false));
    }

    private static string OnStage(Pick? pick) => CharacterTexts.OnStage(Campaign.TheLastSignal, pick, Closet, NameOf);

    private static string? Missing(Pick? pick) => CharacterTexts.Missing(pick, Closet, NameOf);

    private static string? NameOf(string id) => id == "z" ? "Zed - Night Owl" : null;
}

public sealed class PickBookTests : IDisposable
{
    private static readonly Campaign Another = Campaign.TheLastSignal with { FileName = "guitar-hero-3.json" };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly List<string> _errors = new();

    private string File => Path.Combine(_folder, "band.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Each_campaign_keeps_its_own_pick_after_a_restart()
    {
        var book = Open();
        Assert.Null(book[Campaign.TheLastSignal]);
        book.Set(Campaign.TheLastSignal, new Pick("a", "g"));
        book.Set(Another, new Pick(null, null));

        var again = Open();
        Assert.Equal(new Pick("a", "g"), again[Campaign.TheLastSignal]);
        Assert.Equal(new Pick(null, null), again[Another]); // they were asked, and want no one else
        Assert.Null(again.Problem);
        Assert.Empty(_errors);
    }

    [Fact]
    public void A_campaign_with_another_name_keeps_its_pick()
    {
        Open().Set(Campaign.TheLastSignal, new Pick("a", null));
        Assert.NotNull(Open()[Campaign.TheLastSignal with { Name = "Something else" }]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"Version\": 1 }")]
    [InlineData("{ \"Version\": 1, \"Picks\": { \"career\": null } }")]
    [InlineData("{ \"Version\": 1, \"Picks\": { \"career\": { \"Charac")]
    public void The_backup_is_used_when_the_file_is_damaged(string contents)
    {
        var book = Open();
        book.Set(Campaign.TheLastSignal, new Pick("a", null));
        book.Set(Campaign.TheLastSignal, new Pick("b", null));
        System.IO.File.WriteAllText(File, contents);

        var again = Open();
        Assert.Equal("a", again[Campaign.TheLastSignal]!.Character);
        Assert.Contains("backup", again.Problem);
        Assert.Contains("damaged", _errors.Single());

        again.Set(Campaign.TheLastSignal, new Pick("c", null));
        Assert.Null(again.Problem);
        Assert.Equal("c", Open()[Campaign.TheLastSignal]!.Character);
    }

    [Fact]
    public void A_file_that_cannot_be_read_is_never_written_over()
    {
        const string newer = "{ \"Version\": 2 }";
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, newer);

        var book = Open();
        Assert.Contains("not saved now", book.Problem);
        book.Set(Campaign.TheLastSignal, new Pick("a", null));
        Assert.Equal("a", book[Campaign.TheLastSignal]!.Character); // it still counts until the game closes
        Assert.Contains("not saved now", book.Problem);
        Assert.Equal(newer, System.IO.File.ReadAllText(File));
    }

    [Fact]
    public void The_player_hears_that_nothing_is_saved()
    {
        System.IO.File.WriteAllText(_folder, "a file where the folder should be");
        try
        {
            var book = Open();
            book.Set(Campaign.TheLastSignal, new Pick("a", null));
            Assert.Contains("not being saved", book.Problem);
            Assert.Equal("a", book[Campaign.TheLastSignal]!.Character);
            Assert.Single(_errors);
        }
        finally { System.IO.File.Delete(_folder); }
    }

    private PickBook Open() => new(_folder, _errors.Add);
}
