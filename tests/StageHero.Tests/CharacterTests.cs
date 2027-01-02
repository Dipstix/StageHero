using StageHero.Careers;
using StageHero.Characters;
using StageHero.Play;
using StageHero.Songs;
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
        Assert.Equal(expected, _casting.StandIn(new[] { "Pick", "Pick", "A", "B", "C" }, "Pick", chance)); // the player picked another outfit of their usual character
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
        new[] { P("Zed", 1), P("Émile", 3), P("Ada", 2), P("Eve", 1) }, Guitars, "Ada - Outfit 2", "Plain V");

    [Fact]
    public void It_starts_with_the_players_own_character_and_then_everyone_by_name()
    {
        var page = Open(null);
        Assert.Equal(new[] { null, "Ada", "Émile", "Eve", "Zed" }, Enumerable.Range(0, page.Count).Select(row => page.PersonAt(row)?.Name));
        Assert.Equal((0, true), (page.Selected, page.IsFirstTime));
        Assert.Equal(new Pick(null, null), page.Pick);
        Assert.Equal(("Ada - Outfit 2", "Plain V"), page.Names);
    }

    [Fact]
    public void It_opens_on_who_plays_now()
    {
        var page = Open(new Pick("Émile2", "Blue V"));
        Assert.Equal((2, false), (page.Selected, page.IsFirstTime));
        Assert.Equal((2, "Blue V"), (page.OutfitNumber, page.Guitar!.Id));
        Assert.Equal(new Pick("Émile2", "Blue V"), page.Pick);
    }

    [Fact]
    public void A_character_that_is_gone_does_not_play_and_green_picks_the_usual_one()
    {
        var page = Open(new Pick("Gone1", "Blue V"));
        Assert.Equal((0, new Pick(null, null)), (page.Selected, page.Pick));
        Assert.Equal((false, true), (page.IsOnStageNow, page.IsOnStage(0))); // the usual one plays, but was not picked

        Press(page, MenuButton.Down);
        Assert.Equal(new Pick("Ada1", null), page.Pick);
    }

    [Fact]
    public void A_guitar_that_is_gone_does_not_play_and_green_picks_the_usual_one()
    {
        var page = Open(new Pick("Ada1", "Gone"));
        Assert.Equal((new Pick("Ada1", null), "Plain V"), (page.Pick, page.Names.Guitar));
        Assert.Equal((false, true), (page.IsOnStageNow, page.IsOnStage(1)));
    }

    [Fact]
    public void The_page_says_on_stage_now_only_for_exactly_what_was_picked()
    {
        var page = Open(new Pick("Ada1", null));
        Assert.True(page.IsOnStageNow);

        Press(page, MenuButton.Blue);
        Assert.Equal((false, true), (page.IsOnStageNow, page.IsOnStage(1)));
        Press(page, MenuButton.Blue);
        Assert.True(page.IsOnStageNow);

        Press(page, MenuButton.Yellow);
        Assert.False(page.IsOnStageNow);
        for (var i = 0; i < Guitars.Count; i++) Press(page, MenuButton.Yellow);
        Assert.True(page.IsOnStageNow);
    }

    [Fact]
    public void Whoever_plays_now_keeps_the_tick_while_the_player_looks_around()
    {
        var page = Open(new Pick("Ada1", "Red V"));
        Press(page, MenuButton.Down);
        Press(page, MenuButton.Down);
        Assert.Equal("Eve", page.Person!.Name);
        Press(page, MenuButton.Yellow);
        Assert.Equal(new[] { 1 }, Enumerable.Range(0, page.Count).Where(page.IsOnStage));
        Assert.False(page.IsOnStageNow);
    }

    [Fact]
    public void Nothing_is_on_stage_now_before_the_first_pick()
    {
        var page = Open(null);
        Assert.DoesNotContain(Enumerable.Range(0, page.Count), page.IsOnStage);
        Assert.True(Open(new Pick(null, null)).IsOnStageNow);
    }

    [Fact]
    public void Blue_goes_round_the_outfits_of_one_person_and_each_keeps_theirs()
    {
        var page = Open(null);
        Assert.False(Press(page, MenuButton.Blue)); // the usual character has the outfit from Stage Tour
        Press(page, MenuButton.Down);
        Assert.True(Press(page, MenuButton.Blue));
        Assert.Equal(("Ada2", 2), (page.Pick.Character, page.OutfitNumber));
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

    [Theory]
    [InlineData(MenuButton.Blue)]
    [InlineData(MenuButton.Yellow)]
    public void Holding_a_button_does_not_race_through_the_outfits_and_the_guitars(MenuButton button)
    {
        var page = Open(new Pick("Émile1", null));
        Assert.True(Press(page, button));
        var pick = page.Pick;
        foreach (var phase in new[] { MenuPhase.Hold, MenuPhase.Repeat, MenuPhase.Repeat, MenuPhase.Release }) Assert.False(page.Press(button, phase));
        Assert.Equal(pick, page.Pick);
    }

    [Fact]
    public void The_jump_buttons_go_to_the_ends_of_the_list()
    {
        var page = Open(new Pick("Émile1", null));
        Assert.True(Press(page, MenuButton.JumpEnd));
        Assert.Equal("Zed", page.Person!.Name);
        Assert.True(Press(page, MenuButton.JumpStart));
        Assert.Equal(0, page.Selected);
        Assert.False(Press(page, MenuButton.JumpStart));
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

    [Fact]
    public void The_bosses_come_after_the_people_as_a_group_of_their_own()
    {
        var page = OpenWithBosses(null);
        Assert.Equal(new[] { null, null, null, null, null, "Keith", "Goldie" }, Enumerable.Range(0, page.Count).Select(row => page.BossAt(row)?.Name));
        Assert.Null(page.PersonAt(5));

        Press(page, MenuButton.Up);
        Assert.Equal("Goldie", page.Boss!.Name);
        page.Press(MenuButton.Orange, MenuPhase.Press);
        Press(page, MenuButton.Up);
        Assert.Equal("Keith", page.Boss!.Name);
        Press(page, MenuButton.Up);
        Assert.Equal("Zed", page.Person!.Name);
        Press(page, MenuButton.Down);
        Assert.Equal("Keith", page.Boss!.Name);
    }

    [Fact]
    public void A_beaten_boss_can_be_picked_and_brings_everything_themselves()
    {
        var page = OpenWithBosses(new Pick("Ada1", "Red V"));
        for (var i = 0; i < 4; i++) Press(page, MenuButton.Down);
        Assert.False(page.IsLocked);
        Assert.Equal((false, false), (page.CanChangeOutfit, page.CanChangeGuitar));
        Assert.Equal(new Pick(null, null, "keith"), page.Pick);
        Assert.Equal(page.Pick, page.Look);
        Assert.False(Press(page, MenuButton.Blue));
        Assert.False(Press(page, MenuButton.Yellow));
        Press(page, MenuButton.Up);
        Press(page, MenuButton.Up);
        Press(page, MenuButton.Up);
        Press(page, MenuButton.Up);
        Assert.Equal(new Pick("Ada1", "Red V"), page.Pick); // the guitar is still there for the others
        Assert.Equal((true, true), (page.CanChangeOutfit, page.CanChangeGuitar));
        Press(page, MenuButton.JumpEnd);
        for (var i = 0; i < 2; i++) Press(page, MenuButton.Up);
        Assert.Equal(("Zed", false, true), (page.Person!.Name, page.CanChangeOutfit, page.CanChangeGuitar)); // with one outfit
    }

    [Fact]
    public void A_boss_who_is_not_beaten_is_locked_and_cannot_be_seen()
    {
        var page = OpenWithBosses(null);
        Press(page, MenuButton.Up);
        Assert.True(page.IsLocked);
        Assert.Null(page.Look);
    }

    [Fact]
    public void The_page_opens_on_the_boss_who_plays_now()
    {
        var page = OpenWithBosses(new Pick(null, null, "keith"));
        Assert.Equal((5, true, true), (page.Selected, page.IsOnStageNow, page.IsOnStage(5)));

        var locked = OpenWithBosses(new Pick(null, null, "goldie"));
        Assert.Equal((0, false, true), (locked.Selected, locked.IsOnStageNow, locked.IsOnStage(0)));
    }

    private static CharacterPage OpenWithBosses(Pick? now) => new(Campaign.TheLastSignal, Closet with { Bosses = new[] { new StageBoss("keith", "Keith", "", "The Last Signal", true), new StageBoss("goldie", "Goldie", "", "The Last Signal", false) } }, now);

    private static CharacterPage Open(Pick? now) => new(Campaign.TheLastSignal, Closet, now);

    private static bool Press(CharacterPage page, MenuButton button) => page.Press(button, MenuPhase.Press);

    private static Person P(string name, int outfits) => new(name, Enumerable.Range(1, outfits).Select(i => new Outfit($"{name}{i}", $"Outfit {i}", "")).ToList());

    private static OwnedGuitar G(string name, string kind) => new(name, name, kind);
}

public class CharacterTextsTests
{
    private const int MostLetters = 132; // what fits in the line below the pages

    private static readonly Closet Closet = new(
        new[]
        {
            new Person("Fraser Strathmore", new[] { new Outfit("f1", "Original outfit", "About Fraser."), new Outfit("f2", "Rustbelt Drifter", "About drifting.") }), new Person("Eve", new[] { new Outfit("e", "Original outfit", "") }),
        },
        new[] { new OwnedGuitar("g", "Red V", "V") }, "Ada", "Plain V");

    [Theory]
    [InlineData("Amara Cruz - Neon Valkyrie", "Neon Valkyrie")]
    [InlineData("Amara Cruz, Neon Valkyrie", "Neon Valkyrie")]
    [InlineData("Neon Valkyrie", "Neon Valkyrie")]
    [InlineData("Amara Cruz", "Original outfit")]
    public void An_outfit_is_named_without_the_person(string name, string expected) => Assert.Equal(expected, CharacterTexts.OutfitName("Amara Cruz", name));

    [Fact]
    public void The_first_page_says_who_is_on_stage()
    {
        Assert.Equal("On stage in The Last Signal: your usual character.", OnStage(null));
        Assert.Equal("On stage in The Last Signal: your usual character.", OnStage(new Pick(null, null)));
        Assert.Equal("On stage in The Last Signal: Fraser Strathmore, Rustbelt Drifter.", OnStage(new Pick("f2", "g")));
        Assert.Equal("On stage in The Last Signal: Eve.", OnStage(new Pick("e", null)));
        Assert.Equal("On stage in The Last Signal: Eve, with your usual guitar, because your pick is locked.", OnStage(new Pick("e", "gone")));
        Assert.Equal("On stage in The Last Signal: your usual character, because Zed - Night Owl is locked.", OnStage(new Pick("z", "g")));
        Assert.Equal("On stage in The Last Signal: your usual character, because your pick is locked.", OnStage(new Pick("unknown", "g")));
    }

    /// <summary>It goes before the one that they picked, so it does not matter whether they still have that. A boss plays only their own.</summary>
    [Fact]
    public void The_guitar_from_the_shop_is_named_too()
    {
        Assert.Equal("On stage in The Last Signal: your usual character. Guitar: The shovel.", OnStage(null, "The shovel"));
        Assert.Equal("On stage in The Last Signal: Eve. Guitar: The shovel.", OnStage(new Pick("e", "gone"), "The shovel"));
        Assert.Equal("On stage in The Last Signal: your usual character, because Zed - Night Owl is locked. Guitar: The shovel.", OnStage(new Pick("z", "g"), "The shovel"));
        Assert.Equal("On stage in The Last Signal: your usual character, because the boss you picked is not available now. Guitar: The shovel.", OnStage(new Pick(null, null, "gone"), "The shovel"));
        Assert.Null(CharacterTexts.Missing(new Pick("e", "gone"), Closet, NameOf, "The shovel"));
        Assert.NotNull(CharacterTexts.Missing(new Pick("z", "gone"), Closet, NameOf, "The shovel"));

        var closet = Closet with { Bosses = new[] { new StageBoss("keith", "Keith", "", "Tour", IsBeaten: true) } };
        var keith = new Pick(null, null, "keith");
        Assert.Equal("On stage in The Last Signal: Keith.", CharacterTexts.OnStage(Campaign.TheLastSignal, keith, closet, NameOf, "The shovel"));
        var page = new CharacterPage(Campaign.TheLastSignal, closet, keith);
        Assert.DoesNotContain("The shovel", CharacterTexts.Hint(page, null, venuesAreOff: false, "The shovel"));
        Assert.Equal((CharacterTexts.OwnGuitar, CharacterTexts.OnlyThis, null), CharacterTexts.Guitar(page, "The shovel"));
    }

    [Fact]
    public void The_page_shows_the_guitar_that_is_played_and_the_pick_under_it()
    {
        var (first, person, usual) = (Page(new Pick(null, null), 2), Page(new Pick("f1", null), 2), Page(null, 2).Names.Guitar);
        Assert.Equal((usual, "From Stage Tour", null), CharacterTexts.Guitar(first, null));
        Assert.Equal(("The shovel", "From the shop", null), CharacterTexts.Guitar(first, "The shovel"));
        Assert.Equal((usual, "Your usual one", null), CharacterTexts.Guitar(person, null));
        Assert.Equal(("The shovel", "From the shop", $"Your pick: {usual}"), CharacterTexts.Guitar(person, "The shovel"));
        person.Press(MenuButton.Yellow, MenuPhase.Press);
        Assert.Equal((person.Names.Guitar, $"2 of {person.GuitarCount}", null), CharacterTexts.Guitar(person, null));
        Assert.Equal($"Your pick: {person.Names.Guitar}", CharacterTexts.Guitar(person, "The shovel").Pick);

        Assert.Contains("not the guitar you pick here", CharacterTexts.Hint(person, null, false, "The shovel"));
        Assert.Equal("You play \"The shovel\" from the shop. To change that, take it off in the shop.", CharacterTexts.Hint(first, null, false, "The shovel"));
    }

    [Fact]
    public void The_player_hears_why_their_pick_does_not_play()
    {
        Assert.Null(Missing(null));
        Assert.Null(Missing(new Pick(null, null)));
        Assert.Null(Missing(new Pick("f2", "g")));
        Assert.StartsWith("Zed - Night Owl is no longer unlocked, so you have your usual character.", Missing(new Pick("z", null)));
        Assert.StartsWith("The character you picked is no longer unlocked", Missing(new Pick("unknown", null)));
        Assert.StartsWith("The guitar you picked is no longer unlocked, so you have your usual guitar.", Missing(new Pick("e", "gone")));
    }

    [Fact]
    public void Everything_fits_in_its_line()
    {
        static string LongestName(string id) => "Fraser Strathmore - Rustbelt Drifter";
        const string LongestGuitar = "Six-string deck";
        var picks = new[] { new Pick("f2", "gone"), new Pick("gone", null), new Pick(null, null, "gone") };
        Assert.All(picks, pick => Assert.InRange(CharacterTexts.OnStage(Campaign.TheLastSignal, pick, Closet, LongestName).Length, 1, MostLetters));
        Assert.All(picks, pick => Assert.InRange(CharacterTexts.OnStage(Campaign.TheLastSignal, pick, Closet, LongestName, LongestGuitar).Length, 1, MostLetters));
        Assert.InRange(CharacterTexts.Hint(Page(new Pick("f1", null), 1), null, false, LongestGuitar).Length, 1, MostLetters);
        Assert.All(picks, pick => Assert.InRange(CharacterTexts.Missing(pick, Closet, LongestName)!.Length, 1, MostLetters));
        Assert.All(picks, pick => Assert.InRange(CharacterTexts.Kept(pick, Closet, LongestName)!.Length, 1, MostLetters));
    }

    [Fact]
    public void The_page_says_what_matters_most()
    {
        const string kept = "Zed - Night Owl is no longer unlocked. Press red to keep your pick for later, or choose another.";
        Assert.Equal(kept, CharacterTexts.Kept(new Pick("z", null), Closet, NameOf));
        Assert.StartsWith("The guitar you picked is no longer unlocked.", CharacterTexts.Kept(new Pick("e", "gone"), Closet, NameOf));
        Assert.Null(CharacterTexts.Kept(new Pick("e", "g"), Closet, NameOf));

        var first = Page(null, guitars: 13);
        Assert.Equal(kept, CharacterTexts.Hint(first, kept, venuesAreOff: true));
        Assert.Contains("Venues are off", CharacterTexts.Hint(first, null, venuesAreOff: true));
        Assert.Contains("change this at any time", CharacterTexts.Hint(first, null, venuesAreOff: false));
        Assert.Contains("next kind of guitar", CharacterTexts.Hint(Page(new Pick("f1", null), guitars: 13), null, venuesAreOff: false));
        Assert.Contains("\"The shovel\" from the shop", CharacterTexts.Hint(Page(new Pick("f1", null), guitars: 13), null, venuesAreOff: false, "The shovel"));
        Assert.Equal("", CharacterTexts.Hint(Page(new Pick("f1", null), guitars: 12), null, venuesAreOff: false));
        Assert.Equal("", CharacterTexts.Hint(Page(new Pick(null, null), guitars: 13), null, venuesAreOff: false)); // yellow does nothing on the first row
    }

    [Fact]
    public void The_page_tells_about_the_selected_outfit()
    {
        Assert.Contains("If you change them in Stage Tour", CharacterTexts.About(Page(null, guitars: 1)));
        Assert.Equal("About Fraser.", CharacterTexts.About(Page(new Pick("f1", null), guitars: 1)));
        Assert.Equal("About drifting.", CharacterTexts.About(Page(new Pick("f2", null), guitars: 1)));
        Assert.Equal("This is who plays in every stage of The Last Signal, on every difficulty.", CharacterTexts.Follows(Page(null, guitars: 1)));
    }

    [Fact]
    public void A_boss_is_named_and_says_how_to_unlock_them()
    {
        var closet = Closet with { Bosses = new[] { new StageBoss("keith", "Keith", "About Keith.", "The Last Signal", true), new StageBoss("goldie", "Goldie", "About Goldie.", "Another", false) } };
        Assert.Equal("On stage in The Last Signal: Keith.", CharacterTexts.OnStage(Campaign.TheLastSignal, new Pick(null, null, "keith"), closet, NameOf));
        Assert.Equal("On stage in The Last Signal: your usual character, because Goldie is locked.", CharacterTexts.OnStage(Campaign.TheLastSignal, new Pick(null, null, "goldie"), closet, NameOf));
        Assert.Null(CharacterTexts.Missing(new Pick(null, null, "keith"), closet, NameOf));
        Assert.StartsWith("Goldie is no longer unlocked, so you have your usual character.", CharacterTexts.Missing(new Pick(null, null, "goldie"), closet, NameOf));

        // Of a career that is not there, because the other version of the mod is installed now.
        Assert.Equal("On stage in The Last Signal: your usual character, because the boss you picked is not available now.", CharacterTexts.OnStage(Campaign.TheLastSignal, new Pick(null, null, "gone"), closet, NameOf));
        Assert.StartsWith("The boss you picked is not available now, so you have your usual character.", CharacterTexts.Missing(new Pick(null, null, "gone"), closet, NameOf));
        Assert.StartsWith("The boss you picked is not available now. Press red to keep your pick", CharacterTexts.Kept(new Pick(null, null, "gone"), closet, NameOf));

        var page = new CharacterPage(Campaign.TheLastSignal, closet, new Pick(null, null, "keith"));
        Assert.Equal("About Keith.", CharacterTexts.About(page));
        Assert.StartsWith("This is who plays", CharacterTexts.Follows(page));
        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal("Beat them in Another, on any difficulty. Then they can play for you in every career.", CharacterTexts.Follows(page));
        Assert.Equal("Beat Goldie to play as them.", CharacterTexts.Hint(page, "kept", venuesAreOff: true));
    }

    /// <summary>There is room for two lines of 50 letters.</summary>
    [Fact]
    public void Where_a_pick_counts_and_how_to_unlock_a_boss_fits_in_its_box()
    {
        foreach (var campaign in GhCareer.All.Select(career => career.With(Array.Empty<StageSongs>())).Prepend(Campaign.TheLastSignal))
        {
            var page = new CharacterPage(campaign, Closet with { People = Array.Empty<Person>(), Bosses = new[] { new StageBoss("keith", "Keith", "", campaign.Name, false) } }, null);
            Assert.InRange(LinesOf(CharacterTexts.Follows(page)), 1, 2);
            if (GhCareer.All.Skip(3).Any(career => career.Name == campaign.Name)) continue; // those that are only a file have no bosses
            page.Press(MenuButton.Down, MenuPhase.Press);
            Assert.StartsWith("Beat them in", CharacterTexts.Follows(page));
            Assert.InRange(LinesOf(CharacterTexts.Follows(page)), 1, 2);
        }

        static int LinesOf(string text)
        {
            var (lines, letters) = (1, 0);
            foreach (var word in text.Split(' '))
            {
                if (letters + word.Length > 50) (lines, letters) = (lines + 1, 0);
                letters += word.Length + 1;
            }

            return lines;
        }
    }

    [Fact]
    public void The_news_of_a_new_boss_fits_in_its_line_too()
    {
        var career = new Career(Campaign.TheLastSignal, TestSongs.Make(100), Level.Expert);
        foreach (var stage in career.Stages)
        {
            CareerNews? news = null;
            foreach (var slot in stage.Slots.Where(slot => slot.Kind != SlotKind.Secret).OrderBy(slot => slot.Kind == SlotKind.Boss)) news = career.Pass(slot.Song, 3);
            var text = CharacterTexts.WithNewBoss(news!.Text, stage.BossName!);
            Assert.InRange("Your progress is not being saved! ".Length + text.Length, 1, MostLetters);
            Assert.EndsWith(stage.Number < career.Stages.Count ? $"{career.Stages[stage.Number].Title}. This boss can play for you now." : $"There is nothing harder. We looked. You can play as {stage.BossName} now.", text);
        }
    }

    [Theory]
    [InlineData("You beat Keith! The crowd wants an encore!", "You beat Keith! The crowd wants an encore! This boss can play for you now.")]
    [InlineData("You beat Keith! Stage 2 is open: Dropping In", "You beat Keith! Stage 2 is open: Dropping In. This boss can play for you now.")]
    [InlineData("You beat Keith! Stage 2 is open: Who's There?", "You beat Keith! Stage 2 is open: Who's There? This boss can play for you now.")]
    [InlineData("Career complete on Hard! Ready for Expert?", "Career complete on Hard! Ready for Expert? You can play as Keith now.")]
    public void The_news_of_a_new_boss_has_one_full_stop_and_says_who(string news, string expected) => Assert.Equal(expected, CharacterTexts.WithNewBoss(news, "Keith"));

    private static CharacterPage Page(Pick? old, int guitars) =>
        new(Campaign.TheLastSignal, Closet with { Guitars = Enumerable.Range(1, guitars).Select(i => new OwnedGuitar($"{i}", $"{i}", "V")).ToList() }, old);

    private static string OnStage(Pick? pick, string? fromShop = null) => CharacterTexts.OnStage(Campaign.TheLastSignal, pick, Closet, NameOf, fromShop);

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
    public void A_boss_is_kept_too_and_the_others_are_saved_as_before()
    {
        var book = Open();
        book.Set(Campaign.TheLastSignal, new Pick("a", "g"));
        Assert.DoesNotContain("Boss", System.IO.File.ReadAllText(File));
        book.Set(Another, new Pick(null, null, "keith"));
        Assert.Equal(new Pick(null, null, "keith"), Open()[Another]);
        Assert.Equal(new Pick("a", "g"), Open()[Campaign.TheLastSignal]);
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

public sealed class CharacterPickerTests : IDisposable
{
    private static readonly Campaign Career = Campaign.TheLastSignal, Another = Career with { FileName = "guitar-hero-3.json" };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly Messages _messages = new();
    private readonly List<string> _log = new(), _errors = new();
    private readonly CharacterPicker _picker;
    private Closet _closet = new(new[] { new Person("Ada", new[] { new Outfit("ada", "Original outfit", ""), new Outfit("ada2", "Night Owl", "") }) }, new[] { new OwnedGuitar("v", "Red V", "V") }, "Me", "Mine");

    public CharacterPickerTests()
    {
        _picker = Start();
        _picker.Refresh();
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Green_picks_and_goes_on_to_the_campaign_and_the_question_never_comes_again()
    {
        Assert.Equal(ModPage.Characters, _picker.Enter(Career));
        Press(MenuButton.Down);
        Press(MenuButton.Yellow);
        Assert.Equal(ModPage.Campaign, _picker.Take());
        Assert.Null(_picker.Page);
        Assert.Equal(new Cast("The Last Signal", new Pick("ada", "v")), _picker.CastFor(Career));
        Assert.Equal("On stage in The Last Signal from now on: 'ada', with 'v'.", _log.Single());

        Assert.Equal(ModPage.Campaign, _picker.Enter(Career));
        Assert.Equal(ModPage.Characters, _picker.Enter(Another)); // each campaign asks for itself
        Assert.Equal(ModPage.Campaign, Restarted().Enter(Career));
    }

    [Fact]
    public void Green_on_the_first_row_keeps_the_usual_character_and_is_an_answer_too()
    {
        _picker.Enter(Career);
        Assert.Equal(ModPage.Campaign, _picker.Take());
        Assert.Equal(new Pick(null, null), _picker.CastFor(Career)!.Pick);
        Assert.Equal("On stage in The Last Signal from now on: the usual character.", _log.Single());
        Assert.Equal(ModPage.Campaign, Restarted().Enter(Career));
    }

    [Fact]
    public void Green_goes_back_to_the_first_page_if_the_player_came_to_change_it()
    {
        Pick("ada");
        Assert.Equal(ModPage.Characters, _picker.Change(Career, ModPage.Start));
        Press(MenuButton.Blue);
        Assert.Equal(ModPage.Start, _picker.Take());
        Assert.Equal("On stage in The Last Signal: Ada, Night Owl.", _picker.OnStage(Career));
        Assert.Equal("ada2", Restarted().CastFor(Career)!.Pick.Character);
    }

    [Fact]
    public void On_the_career_page_green_and_red_both_go_back_to_it()
    {
        Pick("ada");
        Assert.Equal(ModPage.Characters, _picker.Change(Career, ModPage.Campaign));
        Press(MenuButton.Blue);
        Assert.Equal(ModPage.Campaign, _picker.Take());
        Assert.Equal("Ada, Night Owl", _picker.Who(Career));

        Assert.Equal(ModPage.Characters, _picker.Change(Career, ModPage.Campaign));
        Press(MenuButton.Down);
        Assert.Equal(ModPage.Campaign, _picker.Close());
        Assert.Equal("Ada, Night Owl", _picker.Who(Career));
        Assert.Equal(ModPage.Start, _picker.Close()); // nothing was open
    }

    /// <summary>Red and F9 both close the page.</summary>
    [Fact]
    public void Leaving_the_page_the_first_time_saves_nothing_and_the_question_comes_again()
    {
        _picker.Enter(Career);
        Press(MenuButton.Down);
        _picker.Close();
        Assert.Null(_picker.Page);
        Assert.Equal(ModPage.Start, _picker.Take()); // a green that comes too late
        Assert.Null(_picker.CastFor(Career));
        Assert.False(File.Exists(Path.Combine(_folder, PickBook.FileName)));

        Assert.Equal(ModPage.Characters, _picker.Enter(Career));
        Assert.Equal(0, _picker.Page!.Selected);
        Assert.Equal(ModPage.Characters, Restarted().Enter(Career));
    }

    [Fact]
    public void Leaving_the_page_later_keeps_the_pick()
    {
        Pick("ada");
        _picker.Change(Career, ModPage.Start);
        Press(MenuButton.Blue);
        _picker.Close();
        Assert.Equal("ada", _picker.CastFor(Career)!.Pick.Character);
        Assert.Equal(ModPage.Campaign, _picker.Enter(Career));
    }

    [Fact]
    public void Leaving_the_page_before_the_first_pick_does_not_answer_the_question_either()
    {
        _picker.Change(Career, ModPage.Start);
        _picker.Close();
        Assert.Equal(ModPage.Characters, _picker.Enter(Career));
    }

    [Fact]
    public void A_pick_that_is_no_longer_unlocked_survives_a_red_and_comes_back()
    {
        Pick("ada2");
        var all = _closet;
        _closet = all with { People = all.People.Select(person => person with { Outfits = person.Outfits.Take(1).ToList() }).ToList() };
        _picker.Refresh();
        Assert.Equal(ModPage.Campaign, _picker.Enter(Career));
        Assert.StartsWith("Ada - Night Owl is no longer unlocked", _messages.Text);
        Assert.Equal("On stage in The Last Signal: your usual character, because Ada - Night Owl is locked.", _picker.OnStage(Career));

        _picker.Change(Career, ModPage.Start);
        Assert.Equal("", _messages.Text); // or it would hide the line of the page
        Assert.StartsWith("Ada - Night Owl is no longer unlocked. Press red to keep", Hint());
        _picker.Close();

        _closet = all;
        _picker.Refresh();
        Assert.Equal("On stage in The Last Signal: Ada, Night Owl.", _picker.OnStage(Career));
        _picker.Change(Career, ModPage.Start);
        Assert.DoesNotContain("no longer", Hint());
    }

    [Fact]
    public void Green_saves_what_the_page_shows_also_over_a_pick_that_is_no_longer_unlocked()
    {
        Pick("ada2");
        _closet = _closet with { People = new[] { new Person("Eve", new[] { new Outfit("eve", "Original outfit", "") }) } };
        _picker.Refresh();
        _picker.Change(Career, ModPage.Start);
        Assert.Equal(ModPage.Start, _picker.Take());
        Assert.Equal(new Pick(null, null), _picker.CastFor(Career)!.Pick);
        Assert.EndsWith("from now on: the usual character.", _log.Last());
    }

    [Fact]
    public void Nobody_is_asked_who_has_nobody_to_pick()
    {
        _closet = _closet with { People = Array.Empty<Person>() };
        _picker.Refresh();
        Assert.Equal(ModPage.Campaign, _picker.Enter(Career));
    }

    [Fact]
    public void Without_the_hook_there_is_no_page()
    {
        var picker = Start(); // and no Refresh
        Assert.False(picker.Works);
        Assert.Equal((ModPage.Campaign, ModPage.Start), (picker.Enter(Career), picker.Change(Career, ModPage.Start)));
        Assert.Null(picker.OnStage(Career));
        Assert.Null(picker.CastFor(Career));
        Assert.Equal("", _messages.Text);
    }

    [Theory]
    [InlineData(true, ModPage.Campaign)]
    [InlineData(false, ModPage.Start)]
    public void A_page_that_cannot_be_shown_lets_the_player_through(bool isOnTheWay, ModPage expected)
    {
        if (isOnTheWay) _picker.Enter(Career);
        else _picker.Change(Career, ModPage.Start);
        Assert.Equal(ModPage.Characters, _picker.Show(false, (_, _) => { }));
        Assert.Equal(expected, _picker.Show(false, (_, _) => throw new InvalidOperationException("broken")));
        AssertIsOff(_picker);
        Assert.Equal(ModPage.Start, _picker.Change(Career, ModPage.Start));
    }

    [Fact]
    public void The_career_goes_on_if_the_characters_cannot_be_read()
    {
        var picker = new CharacterPicker(() => throw new InvalidOperationException("broken"), _ => null, _folder, _messages, _log.Add, _errors.Add);
        picker.Refresh();
        AssertIsOff(picker);
        picker.Refresh();
        Assert.Single(_errors); // it does not try again
    }

    [Fact]
    public void The_player_hears_that_their_pick_is_not_saved()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, PickBook.FileName), "{ \"Version\": 2 }");
        var picker = Restarted();
        Assert.Contains("not saved now", _messages.Text);
        _messages.Clear();
        picker.Enter(Career);
        Assert.Contains("not saved now", _messages.Text);
        Assert.Equal(ModPage.Campaign, picker.Take());
    }

    [Fact]
    public void A_boss_plays_once_they_are_beaten()
    {
        _closet = _closet with { Bosses = new[] { new StageBoss("keith", "Keith", "", "The Last Signal", false) } };
        _picker.Refresh();
        _picker.Enter(Career);
        Press(MenuButton.Up);
        Assert.False(_picker.CanTake);

        _picker.Close();
        _closet = _closet with { Bosses = new[] { new StageBoss("keith", "Keith", "", "The Last Signal", true) } };
        _picker.Refresh();
        _picker.Enter(Another);
        Press(MenuButton.Up);
        Assert.True(_picker.CanTake);
        _picker.Take();
        Assert.Equal(new Pick(null, null, "keith"), _picker.CastFor(Another)!.Pick);
        Assert.Contains("the boss 'keith'", _log.Single());

        _closet = _closet with { Bosses = Array.Empty<StageBoss>() }; // the game no longer lets them be on stage
        _picker.Refresh();
        Assert.Null(_picker.CastFor(Another));

        // So their usual character plays, with the guitar from the shop.
        _picker.GuitarFromShop = () => "The shovel";
        Assert.EndsWith("your usual character, because the boss you picked is not available now. Guitar: The shovel.", _picker.OnStage(Another));
    }

    [Fact]
    public void The_first_page_follows_the_shop()
    {
        string? guitar = null;
        _picker.GuitarFromShop = () => guitar;
        Pick("ada");
        Assert.Equal("On stage in The Last Signal: Ada, Original outfit.", _picker.OnStage(Career));
        guitar = "The shovel";
        Assert.Equal("On stage in The Last Signal: Ada, Original outfit. Guitar: The shovel.", _picker.OnStage(Career));
        guitar = "Diamond star";
        Assert.EndsWith("Guitar: Diamond star.", _picker.OnStage(Career));
    }

    [Fact]
    public void A_picked_guitar_that_is_gone_only_matters_without_one_from_the_shop()
    {
        _picker.Enter(Career);
        Press(MenuButton.Down);
        Press(MenuButton.Yellow);
        _picker.Take();
        _closet = _closet with { Guitars = Array.Empty<OwnedGuitar>() };
        _picker.Refresh();
        _picker.GuitarFromShop = () => "The shovel";
        _picker.Enter(Career);
        Assert.Equal("", _messages.Text);
        _picker.GuitarFromShop = () => null;
        _picker.Enter(Career);
        Assert.StartsWith("The guitar you picked is no longer unlocked", _messages.Text);
    }

    private void AssertIsOff(CharacterPicker picker)
    {
        Assert.False(picker.Works);
        Assert.Null(picker.Page);
        Assert.Contains("cannot pick a character now", _messages.Text);
        Assert.Contains("broken", _errors.Single());
        Assert.Equal(ModPage.Campaign, picker.Enter(Career));
        Assert.Null(picker.CastFor(Career));
        Assert.Null(picker.OnStage(Career));
    }

    private CharacterPicker Start() => new(() => _closet, id => id == "ada2" ? "Ada - Night Owl" : null, _folder, _messages, _log.Add, _errors.Add);

    private CharacterPicker Restarted()
    {
        var picker = Start();
        picker.Refresh();
        return picker;
    }

    private void Pick(string outfit)
    {
        _picker.Enter(Career);
        Press(MenuButton.Down);
        if (_picker.Page!.Pick.Character != outfit) Press(MenuButton.Blue);
        Assert.Equal(outfit, _picker.Page.Pick.Character);
        _picker.Take();
    }

    private void Press(MenuButton button) => Assert.True(_picker.Press(button, MenuPhase.Press));

    private string Hint()
    {
        var text = "";
        _picker.Show(false, (_, hint) => text = hint);
        return text;
    }

    private sealed class Messages : INotice
    {
        public string Text { get; private set; } = "";

        public void Show(string text, Tone tone, double seconds = 6) => Text = text;

        public void Clear() => Text = "";
    }
}
