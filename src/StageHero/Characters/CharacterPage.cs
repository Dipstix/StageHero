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
    private readonly IReadOnlyList<Person> _people;
    private readonly IReadOnlyList<OwnedGuitar> _guitars;
    private readonly Dictionary<Person, int> _looks = new();
    private int _guitar; // 0 is the player's own
    private bool _orangeIsDown;

    /// <param name="now">What the player picked before, or null if they were never asked.</param>
    /// <param name="isOnTheWay">The player has just chosen the campaign, and goes on to it from here.</param>
    public CharacterPage(Campaign campaign, Closet closet, Pick? now, bool isOnTheWay)
    {
        Campaign = campaign;
        IsOnTheWay = isOnTheWay;
        _closet = closet;
        _people = closet.People.OrderBy(person => person.Name, StringComparer.InvariantCultureIgnoreCase).ToList();
        _guitars = closet.Guitars.OrderBy(guitar => guitar.Kind, StringComparer.InvariantCultureIgnoreCase).ThenBy(guitar => guitar.Name, StringComparer.InvariantCultureIgnoreCase).ToList();

        // Someone that the player does not have any more does not play either.
        if (closet.Find(now?.Character) is not { } found) return;
        Selected = Current = _people.ToList().IndexOf(found.Person) + 1;
        _looks[found.Person] = found.Person.Looks.ToList().IndexOf(found.Look);
        _guitar = _guitars.ToList().FindIndex(guitar => guitar.Id == now!.Guitar) + 1;
    }

    public Campaign Campaign { get; }

    /// <summary>The player goes on to the campaign from here, because they have never been asked who plays in it. Otherwise they came here to change it.</summary>
    public bool IsOnTheWay { get; }

    /// <summary>How many rows there are.</summary>
    public int Count => _people.Count + 1;

    public int Selected { get; private set; }

    /// <summary>The row of who plays now.</summary>
    public int Current { get; }

    /// <summary>The selected one, or null on the first row.</summary>
    public Person? Person => PersonAt(Selected);

    /// <summary>The look of the selected person that would be picked now.</summary>
    public Outfit? Look => LookAt(Selected);

    /// <summary>Which of their looks that is, from 1.</summary>
    public int LookNumber => Person is { } person ? _looks.GetValueOrDefault(person) + 1 : 0;

    /// <summary>The guitar that would be picked now, or null for the player's own.</summary>
    public OwnedGuitar? Guitar => Person is null || _guitar == 0 ? null : _guitars[_guitar - 1];

    /// <summary>Which of the guitars that is, from 1. The player's own is the first.</summary>
    public int GuitarNumber => _guitar + 1;

    public int GuitarCount => _guitars.Count + 1;

    /// <summary>The name of the character that the player has in Stage Tour.</summary>
    public string UsualCharacter => _closet.UsualCharacter;

    /// <summary>What the look and the guitar are called.</summary>
    public (string Look, string Guitar) Names => (Look?.Name ?? _closet.UsualCharacter, Guitar?.Name ?? _closet.UsualGuitar);

    /// <summary>What green picks now.</summary>
    public Pick Pick => new(Look?.Id, Guitar?.Id);

    public Person? PersonAt(int row) => row == 0 ? null : _people[row - 1];

    /// <summary>The look that this person has on the page.</summary>
    public Outfit? LookAt(int row) => PersonAt(row) is { } person ? person.Looks[_looks.GetValueOrDefault(person)] : null;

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
        var before = (Selected, Pick);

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
            case MenuButton.Blue when isPress && Person is { } person: _looks[person] = LookNumber % person.Looks.Count; break;
            case MenuButton.Yellow when isPress && Person is not null: _guitar = _orangeIsDown ? NextKind() : (_guitar + 1) % GuitarCount; break;
        }

        return before != (Selected, Pick);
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
