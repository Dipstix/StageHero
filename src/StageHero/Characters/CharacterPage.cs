using StageHero.Careers;
using StageHero.Play;
using StageHero.Setlists;

namespace StageHero.Characters;

/// <summary>
/// The page where the player picks who plays in a campaign, and what each button does there. The first row leaves everything
/// as it is in Stage Tour, and the people come after it.
/// </summary>
public sealed class CharacterPage
{
    private readonly Closet _closet;
    private readonly List<Person> _people;
    private readonly List<OwnedGuitar> _guitars;
    private readonly Dictionary<Person, int> _outfits = new();
    private readonly Pick? _old;
    private readonly int _oldRow;
    private int _guitar; // 0 is the player's own
    private bool _orangeIsDown;

    /// <param name="old">What the player picked before, or null if they never did.</param>
    public CharacterPage(Campaign campaign, Closet closet, Pick? old)
    {
        Campaign = campaign;
        _closet = closet;
        _old = old;
        _people = closet.People.OrderBy(person => person.Name, StringComparer.InvariantCultureIgnoreCase).ToList();
        _guitars = closet.Guitars.OrderBy(guitar => guitar.Kind, StringComparer.InvariantCultureIgnoreCase).ThenBy(guitar => guitar.Name, StringComparer.InvariantCultureIgnoreCase).ToList();

        // Someone that the player does not have any more does not play either.
        if (closet.Find(old?.Character) is not { } found) return;
        Selected = _oldRow = _people.IndexOf(found.Person) + 1;
        _outfits[found.Person] = found.Place;
        _guitar = _guitars.FindIndex(guitar => guitar.Id == old!.Guitar) + 1;
    }

    public Campaign Campaign { get; }

    /// <summary>The player has never picked anything for this campaign.</summary>
    public bool IsFirstTime => _old is null;

    /// <summary>How many rows there are.</summary>
    public int Count => _people.Count + 1;

    public int Selected { get; private set; }

    /// <summary>The selected one, or null on the first row.</summary>
    public Person? Person => PersonAt(Selected);

    /// <summary>The outfit of the selected person that would be picked now.</summary>
    public Outfit? Outfit => OutfitAt(Selected);

    /// <summary>Which of their outfits that is, from 1.</summary>
    public int OutfitNumber => Person is { } person ? _outfits.GetValueOrDefault(person) + 1 : 0;

    /// <summary>The guitar that would be picked now, or null for the player's own.</summary>
    public OwnedGuitar? Guitar => Person is null || _guitar == 0 ? null : _guitars[_guitar - 1];

    /// <summary>Which of the guitars that is, from 1. The player's own is the first.</summary>
    public int GuitarNumber => _guitar + 1;

    public int GuitarCount => _guitars.Count + 1;

    /// <summary>The name of the character that the player has in Stage Tour.</summary>
    public string UsualCharacter => _closet.UsualCharacter;

    /// <summary>What the outfit and the guitar are called.</summary>
    public (string Outfit, string Guitar) Names => (Outfit?.Name ?? _closet.UsualCharacter, Guitar?.Name ?? _closet.UsualGuitar);

    /// <summary>What green picks now.</summary>
    public Pick Pick => PickAt(Selected);

    /// <summary>Green would change nothing.</summary>
    public bool IsOnStageNow => IsOnStage(Selected);

    /// <summary>This row is what the player picked before, also with this outfit and this guitar.</summary>
    public bool IsOnStage(int row) => PickAt(row) == _old;

    public Person? PersonAt(int row) => row == 0 ? null : _people[row - 1];

    /// <summary>The outfit that this person has on the page.</summary>
    public Outfit? OutfitAt(int row) => PersonAt(row) is { } person ? person.Outfits[_outfits.GetValueOrDefault(person)] : null;

    /// <summary>The first letter of someone's name.</summary>
    public string GroupOf(int row) => PersonAt(row) is { } person ? Steps.Letter(person.Name) : "";

    /// <summary>The page was away for a while, so a button may have been let go since.</summary>
    public void ForgetHeldButtons() => _orangeIsDown = false;

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Orange) _orangeIsDown = phase != MenuPhase.Release;
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return false;
        var isPress = phase == MenuPhase.Press;
        var before = (Selected, OutfitNumber, _guitar);

        // Gamepads and keyboards have jump buttons. On a guitar, orange turns a strum into one.
        if (_orangeIsDown && button == MenuButton.Up) button = MenuButton.JumpUp;
        if (_orangeIsDown && button == MenuButton.Down) button = MenuButton.JumpDown;
        switch (button)
        {
            case MenuButton.Up: Selected = Steps.Move(Selected, -1, Count, isPress); break;
            case MenuButton.Down: Selected = Steps.Move(Selected, 1, Count, isPress); break;
            case MenuButton.JumpUp: Selected = Steps.StartOfGroup(Selected - 1, GroupOf); break;
            case MenuButton.JumpDown: Selected = Steps.StartOfNextGroup(Selected, Count, GroupOf); break;
            case MenuButton.JumpStart: Selected = 0; break;
            case MenuButton.JumpEnd: Selected = Count - 1; break;
            case MenuButton.Blue when isPress && Person is { } person: _outfits[person] = OutfitNumber % person.Outfits.Count; break;
            case MenuButton.Yellow when isPress && Person is not null: _guitar = _orangeIsDown ? NextKind() : (_guitar + 1) % GuitarCount; break;
        }

        return before != (Selected, OutfitNumber, _guitar);
    }

    /// <summary>
    /// What green would pick on this row. The row of the old pick keeps what is no longer unlocked, so that it comes back when
    /// the player unlocks it again.
    /// </summary>
    private Pick PickAt(int row)
    {
        var old = row == _oldRow ? _old : null;
        if (OutfitAt(row) is not { } outfit) return old ?? new Pick(null, null);
        if (_guitar > 0) return new Pick(outfit.Id, _guitars[_guitar - 1].Id);
        return new Pick(outfit.Id, _closet.FindGuitar(old?.Guitar) is null ? old?.Guitar : null);
    }

    /// <summary>The first guitar of the next kind, or the player's own after the last.</summary>
    private int NextKind()
    {
        var kind = Guitar?.Kind;
        var next = _guitar;
        while (next < _guitars.Count && _guitars[next].Kind == kind) next++;
        return (next + 1) % GuitarCount;
    }
}
