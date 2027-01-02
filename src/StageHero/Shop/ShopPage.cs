using StageHero.Careers;
using StageHero.Play;
using StageHero.Setlists;

namespace StageHero.Shop;

/// <summary>What green did.</summary>
public enum ShopStep { Nothing, Asked, Bought, PutOn, TookOff }

/// <summary>The shop: one list for each kind of thing. The first green on something for sale only asks, and the second one pays.</summary>
public sealed class ShopPage
{
    private readonly ShopBook _book;
    private readonly IReadOnlyList<ShopItem> _items;
    private readonly IReadOnlyDictionary<string, StageBoss> _bosses;
    private readonly int[] _places; // each kind keeps its own
    private int _kind;

    /// <param name="bosses">Those of all careers that are there. A trophy of another one is only shown if the player has it.</param>
    public ShopPage(ShopBook book, IReadOnlyList<ShopKind> kinds, IEnumerable<ShopItem> items, IEnumerable<StageBoss> bosses)
    {
        _book = book;
        _bosses = bosses.GroupBy(boss => boss.Id).ToDictionary(same => same.Key, same => same.First());
        _items = items.Where(item => item.Boss is null || _bosses.ContainsKey(item.Boss) || book.Owns(item.Id)).ToList();
        Kinds = kinds.Where(kind => _items.Any(item => item.Kind == kind.Id)).ToList();
        _places = new int[Kinds.Count];
        Lines = InKind();
    }

    /// <summary>Those that have something in them.</summary>
    public IReadOnlyList<ShopKind> Kinds { get; }

    public ShopKind Kind => Kinds[_kind];

    /// <summary>What there is of the chosen kind.</summary>
    public IReadOnlyList<ShopItem> Lines { get; private set; }

    public int Selected => _places[_kind];

    public ShopItem Item => Lines[Selected];

    /// <summary>The player pressed green on something for sale, and is asked whether they are sure.</summary>
    public bool IsAsking { get; private set; }

    public ItemState StateOf(ShopItem item) =>
        item.IsRandom || _book.Owns(item.Id) ? _book.Worn(item.Kind) == item.Id ? ItemState.Worn : ItemState.Owned
        : item.Boss is not null ? ItemState.Locked
        : item.Price > _book.Money ? ItemState.TooDear : ItemState.ForSale;

    /// <summary>What the player wears of a kind, or null for what the game itself has.</summary>
    public ShopItem? WornOf(ShopKind kind) => _items.Prepend(ShopItem.Random(kind)).FirstOrDefault(item => item.Kind == kind.Id && StateOf(item) == ItemState.Worn);

    /// <summary>The boss whose trophy this is, or null if it is no trophy or their career is not there.</summary>
    public StageBoss? BossOf(ShopItem item) => item.Boss is { } id ? _bosses.GetValueOrDefault(id) : null;

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return false;
        var isPress = phase == MenuPhase.Press;
        var before = (_kind, Selected, IsAsking);
        switch (button)
        {
            case MenuButton.Up: _places[_kind] = Steps.Move(Selected, -1, Lines.Count, isPress); break;
            case MenuButton.Down: _places[_kind] = Steps.Move(Selected, 1, Lines.Count, isPress); break;
            case MenuButton.JumpStart or MenuButton.JumpUp: _places[_kind] = 0; break;
            case MenuButton.JumpEnd or MenuButton.JumpDown: _places[_kind] = Lines.Count - 1; break;
            case MenuButton.Left when isPress: Turn(-1); break;
            case MenuButton.Right or MenuButton.Blue when isPress: Turn(1); break;
        }

        // Whatever they want, it is not to buy this now. A strum bar that is still held also goes on to another one.
        if (isPress && button != MenuButton.Green || (_kind, Selected) != (before._kind, before.Selected)) IsAsking = false;
        return before != (_kind, Selected, IsAsking);
    }

    /// <summary>Green: asks, buys and puts on, puts on, or takes off, whatever fits the selected one.</summary>
    public ShopStep Take()
    {
        var item = Item;
        var asked = IsAsking;
        IsAsking = false;
        switch (StateOf(item))
        {
            case ItemState.Worn:
                _book.Wear(item.Kind, null);
                return ShopStep.TookOff;
            case ItemState.Owned:
                _book.Wear(item.Kind, item.Id);
                return ShopStep.PutOn;
            case ItemState.ForSale when !asked:
                IsAsking = true;
                return ShopStep.Asked;
            case ItemState.ForSale when _book.Buy(item.Kind, item.Id, item.Price):
                Lines = InKind(); // with the second one of a kind comes Random
                _places[_kind] = Lines.ToList().IndexOf(item);
                return ShopStep.Bought;
            default:
                return ShopStep.Nothing;
        }
    }

    /// <summary>What the player has of the chosen kind.</summary>
    public IReadOnlyList<ShopItem> Yours => _items.Where(item => item.Kind == Kind.Id && _book.Owns(item.Id)).ToList();

    /// <summary>The player does not want to buy it after all.</summary>
    /// <returns>False if they were not asked, so red leaves the page.</returns>
    public bool Refuse()
    {
        var asked = IsAsking;
        IsAsking = false;
        return asked;
    }

    private void Turn(int step)
    {
        _kind = (_kind + step + Kinds.Count) % Kinds.Count;
        Lines = InKind();
    }

    /// <summary>Random is the first, for who has something to choose from.</summary>
    private IReadOnlyList<ShopItem> InKind()
    {
        if (Kinds.Count == 0) return Array.Empty<ShopItem>();
        var random = ShopItem.Random(Kind);
        var items = _items.Where(item => item.Kind == Kind.Id);
        return (Yours.Count > 1 || _book.Worn(Kind.Id) == random.Id ? items.Prepend(random) : items).ToList();
    }
}
