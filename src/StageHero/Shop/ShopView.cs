using StageHero.Look;
using UnityEngine;

namespace StageHero.Shop;

/// <summary>Draws the shop: the kinds at the top, what there is of the chosen one on the left, and the selected thing, large, with what the player wears below it on the right.</summary>
internal sealed class ShopView
{
    private const float TabHeight = 58f;
    private const float ListTop = PageParts.ListTop + TabHeight + 14f;
    private const int Rows = 8;
    private const int FewRows = 4; // with no more than these there is room for tall ones

    // The picture is what the page is about, so it gets more room than the box next to other lists.
    private const float ListWidth = 820f, SideWidth = PageParts.ContentWidth - ListWidth - 40f;
    private const float Edge = 8f; // around the picture

    private readonly Sheet _sheet = new("shop", 30000);
    private object? _drawn;

    /// <summary>A kind with only a few things has rows that are twice as high, with larger pictures.</summary>
    public static bool IsTall(ShopPage page) => page.Lines.Count <= FewRows;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second. The picture moves by itself.</summary>
    /// <param name="sale">What the player has just bought.</param>
    /// <param name="corner">A second picture, which goes small into a corner of the large one, or null.</param>
    /// <param name="stills">The small pictures for the list.</param>
    public void Show(ShopPage page, int money, SaleMoment sale, LookWindowState window, Texture? picture, Texture? corner, LookStills stills, bool venuesAreOff, Notice notice, bool greenWorks, double now)
    {
        var state = page.StateOf(page.Item);
        var jar = (Number: sale.Jar(money, now), Size: sale.JarSize(now), IsCounting: sale.IsCounting(now));
        var stamp = sale.Has(page.Item.Id, now) ? (Size: sale.Size(now), Strength: sale.Strength(now)) : default;
        var risen = sale.Risen(now);
        var wanted = (page.Item, state, page.IsAsking, (money, jar, stamp, risen), (window, corner != null), notice.Read(), (greenWorks, stills.Count), PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        PageParts.Begin(_sheet);
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Heading(_sheet, left, "Shop", Tips.InJar(jar.Number, 0), jar.IsCounting ? Colors.Orange : Colors.Text, isComplete: false, jar.Size);
        DrawTabs(page, left);
        var first = PageParts.FirstRow(page.Selected, page.Lines.Count, Rows);
        var (pitch, height) = IsTall(page) ? (2 * PageParts.RowPitch, PageParts.RowPitch + PageParts.RowHeight) : (PageParts.RowPitch, PageParts.RowHeight);
        for (var i = 0; i < Math.Min(Rows, page.Lines.Count); i++) DrawRow(page, first + i, stills, new Rect(left, ListTop + i * pitch, ListWidth, height));
        if (risen is { } way) DrawPaid(sale.Paid(money), way, new Rect(left, ListTop + (page.Selected - first) * pitch, ListWidth, height));
        PageParts.ScrollBar(_sheet, left, first, Rows, page.Lines.Count, ListWidth);

        const float wornHeight = 78f;
        var side = new Rect(left + PageParts.ContentWidth - SideWidth, PageParts.ListTop, SideWidth, PageParts.Bottom - PageParts.ListTop - wornHeight - 8f);
        DrawItem(page, state, money, window == LookWindowState.Shown ? picture : null, corner, window == LookWindowState.Loading, side);
        if (stamp.Strength > 0) DrawStamp(new Vector2(side.x + Edge + LookStage.Width - 190f, side.y + Edge + 90f), stamp);
        DrawWorn(page, new Rect(side.x, side.yMax + 8f, side.width, wornHeight));

        if (page.IsAsking) PageParts.Message(_sheet, left, ShopTexts.Hint(page, venuesAreOff), (new Color(0.16f, 0.09f, 0.015f, 0.97f), Colors.Orange, Icon.Green));
        else if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else PageParts.Hint(_sheet, left, ShopTexts.Hint(page, venuesAreOff));

        PageParts.Buttons(_sheet, left,
            ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), (ShopTexts.Green(page), greenWorks && state is not (ItemState.Locked or ItemState.TooDear), new[] { Icon.Green }),
            (page.IsAsking ? "No" : "Back", true, new[] { Icon.Red }), ("Next kind", page.Kinds.Count > 1, new[] { Icon.Blue }));
        _sheet.End();
    }

    private void DrawTabs(ShopPage page, float left)
    {
        const float gap = 10f;
        var pitch = (ListWidth + gap) / page.Kinds.Count;
        for (var i = 0; i < page.Kinds.Count; i++)
        {
            var isChosen = page.Kinds[i] == page.Kind;
            var tab = new Rect(left + i * pitch, PageParts.ListTop, pitch - gap, TabHeight);
            _sheet.Box(tab, isChosen ? Colors.Selected : Colors.Row, isChosen ? Color.white : Colors.Line);
            _sheet.Text(new Rect(tab.x, tab.y + 2f, tab.width, tab.height), page.Kinds[i].Name.ToUpperInvariant(), Typeface.Title, 36, isChosen ? Color.white : Colors.Dim, TextAnchor.MiddleCenter);
        }
    }

    /// <summary>What the player wears has a tick, a trophy a star and a locked one a padlock, so it does not take colour to tell.</summary>
    private void DrawRow(ShopPage page, int index, LookStills stills, Rect row)
    {
        const float tagWidth = 300f, iconSize = 34f;
        var isTall = IsTall(page);
        var picture = isTall ? new Vector2(LookStills.TallWidth, LookStills.TallHeight) : new Vector2(LookStills.Width, LookStills.Height);
        var (indent, top) = (picture.x + 26f, isTall ? 26f : 6f);
        var item = page.Lines[index];
        var state = page.StateOf(item);
        var selected = index == page.Selected;
        PageParts.Row(_sheet, row, selected);
        var still = new Rect(row.x + 8f, row.center.y - picture.y / 2f, picture.x, picture.y);
        if (stills.Of(item.Id) is { } small)
        {
            _sheet.Picture(still, small, state == ItemState.Locked ? new Color(0.6f, 0.6f, 0.66f) : Color.white);
            if (state == ItemState.Worn) _sheet.Box(still, Color.clear, Colors.Blue);
        }

        if (item.IsRandom)
        {
            _sheet.Box(still, Colors.Header, state == ItemState.Worn ? Colors.Blue : Colors.Line);
            _sheet.Text(new Rect(still.x, still.y + 2f, still.width, still.height), "?", Typeface.Title, (int)(still.height * 0.8f), Color.white, TextAnchor.MiddleCenter);
        }

        if (state == ItemState.Locked) _sheet.Icon(still.center.x - 18f, still.center.y - 18f, 36f, Icon.Lock, Colors.Text);

        // what it is to the player, at the right: a price, or an icon with a word
        Icon? icon = state switch { ItemState.Worn => Icon.Tick, ItemState.Owned when item.Boss is not null => Icon.Star, _ => null };
        if (icon is { } sign) _sheet.Icon(row.xMax - 20f - iconSize, row.y + top + 4f, iconSize, sign);
        var tag = new Rect(row.xMax - tagWidth - (icon is null ? 24f : 30f + iconSize), row.y + top, tagWidth, 42f);

        var canHave = state is not (ItemState.Locked or ItemState.TooDear);
        _sheet.Text(new Rect(row.x + indent, row.y + top, row.width - indent - 24f - _sheet.Measure(ShopTexts.Tag(page, item), Typeface.Body, 30).x - iconSize - 24f, 42f), item.Name, Typeface.Body, isTall ? 36 : 32, canHave || selected ? Color.white : Colors.Dim);
        if (isTall) _sheet.Text(new Rect(row.x + indent, row.y + top + 52f, row.width - indent - 24f, 76f), item.About, Typeface.Body, 26, selected ? Colors.Text : Colors.Dim, TextAnchor.UpperLeft, wrap: true);
        else _sheet.Text(new Rect(row.x + indent, row.y + 43f, row.width - indent - 14f, 34f), item.About, Typeface.Body, 23, selected ? Colors.Text : Colors.Dim);
        _sheet.Text(tag, ShopTexts.Tag(page, item), Typeface.Body, 30, state switch { ItemState.Worn or ItemState.Owned => Colors.Blue, ItemState.ForSale => Colors.Orange, _ => Colors.Dim }, TextAnchor.MiddleRight);
    }

    /// <summary>What was paid goes up from where the price was, and is gone soon.</summary>
    private void DrawPaid(int paid, float risen, Rect row)
    {
        var eased = 1 - (1 - risen) * (1 - risen);
        var place = new Rect(row.xMax - 324f, row.y - 6f - 72f * eased, 300f, 54f);
        var (text, strength) = ($"-{Tips.Money(paid)}", Math.Min(1, 3f * (1 - risen)));
        var wide = _sheet.Measure(text, Typeface.Title, 54).x;
        _sheet.Fill(new Rect(place.xMax - wide - 14f, place.y + 2f, wide + 28f, 50f), new Color(0.02f, 0.02f, 0.05f, 0.94f * strength)); // or it could not be read over the price above
        _sheet.Text(place, text, Typeface.Title, 54, PageParts.Faded(Colors.Orange, strength), TextAnchor.MiddleRight);
    }

    /// <summary>"SOLD", a little askew, as from a hand.</summary>
    private void DrawStamp(Vector2 middle, (float Size, float Strength) stamp)
    {
        const float turn = 7f;
        var (width, height) = (300f * stamp.Size, 112f * stamp.Size);
        var (sin, cos) = (Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
        var (paper, ink) = (new Color(0.13f, 0.02f, 0.02f, 0.94f * stamp.Strength), new Color(1f, 0.30f, 0.22f, stamp.Strength));
        _sheet.Line(At(-0.5f, 0f), At(0.5f, 0f), height, paper);
        const float thick = 8f;
        var (x, y) = (0.5f - thick / 2f / width, 0.5f - thick / 2f / height);
        _sheet.Line(At(-0.5f, -y), At(0.5f, -y), thick, ink);
        _sheet.Line(At(-0.5f, y), At(0.5f, y), thick, ink);
        _sheet.Line(At(-x, -0.5f), At(-x, 0.5f), thick, ink);
        _sheet.Line(At(x, -0.5f), At(x, 0.5f), thick, ink);
        var corner = At(-0.5f, -0.5f);
        _sheet.Text(new Rect(corner.x, corner.y, width, height), "SOLD", Typeface.Title, (int)(92f * stamp.Size), ink, TextAnchor.MiddleCenter, turn: turn);

        Vector2 At(float right, float down) => middle + new Vector2(right * width * cos + down * height * sin, down * height * cos - right * width * sin);
    }

    private void DrawItem(ShopPage page, ItemState state, int money, Texture? picture, Texture? corner, bool isLoading, Rect box)
    {
        var label = state switch { ItemState.Worn => "On stage now", ItemState.Owned => "Yours", ItemState.Locked => "Locked", ItemState.TooDear => "Not enough in the tip jar yet", _ => "For sale" };
        _sheet.Box(box, Colors.Panel, Colors.Line);
        var window = new Rect(box.x + Edge, box.y + Edge, LookStage.Width, LookStage.Height);
        if (picture is not null)
        {
            var height = window.width * picture.height / picture.width; // a painted picture is not as high
            _sheet.Picture(new Rect(window.x, window.center.y - height / 2f, window.width, height), picture, Color.white);
            if (corner != null)
            {
                var small = new Rect(window.xMax - 0.30f * window.width - 14f, window.yMax - 0.30f * window.height - 14f, 0.30f * window.width, 0.30f * window.height);
                _sheet.Picture(small, corner, Color.white);
                _sheet.Box(small, Color.clear, Colors.Line);
            }
        }
        else
        {
            const int bars = 24;
            var strength = isLoading ? 0.25f : 0.1f;
            if (isLoading) _sheet.Text(new Rect(window.x, window.center.y + 50f, window.width, 40f), ShopTexts.PictureComes, Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleCenter);
            Signal.Draw(_sheet, new Rect(window.center.x - 120f, window.center.y - 40f, 240f, 80f), bars, 4f, (_, place) => PageParts.Faded(Signal.ColorAt(place), strength));
        }

        // the name is on the picture, where it is dark
        var plate = new Rect(window.x, window.y + 12f, Math.Min(window.width, _sheet.Measure(page.Item.Name.ToUpperInvariant(), Typeface.Title, 56).x + 190f), 96f);
        _sheet.Glow(plate, new Color(0f, 0f, 0f, 0.72f));
        _sheet.Fill(new Rect(plate.x + 16f, plate.y + 10f, 8f, 76f), Colors.Blue);
        _sheet.Text(new Rect(plate.x + 40f, plate.y + 4f, window.width - 60f, 36f), label.ToUpperInvariant(), Typeface.Title, 30, Colors.Dim);
        _sheet.Text(new Rect(plate.x + 40f, plate.y + 34f, window.width - 60f, 58f), page.Item.Name.ToUpperInvariant(), Typeface.Title, 56, Color.white);

        _sheet.Text(new Rect(box.x + 24f, window.yMax + 16f, box.width - 48f, box.yMax - window.yMax - 18f), ShopTexts.About(page, money), Typeface.Body, 27, Colors.Blue, TextAnchor.UpperLeft, wrap: true);
    }

    private void DrawWorn(ShopPage page, Rect box)
    {
        _sheet.Box(box, Colors.Panel, Colors.Line);
        var wide = page.Kinds.Select(kind => Math.Max(kind.Name.Length + 3, (page.WornOf(kind)?.Name ?? kind.Without).Length + 2)).ToList(); // a long name gets more of the row than a short one
        var (x, letter) = (box.x + 24f, (box.width - 36f) / wide.Sum());
        for (var i = 0; i < page.Kinds.Count; i++)
        {
            var kind = page.Kinds[i];
            var worn = page.WornOf(kind);
            var cell = new Rect(x, box.y + 8f, wide[i] * letter - 12f, box.height - 16f);
            x += wide[i] * letter;
            _sheet.Text(new Rect(cell.x, cell.y, cell.width, 28f), $"{kind.Name} now".ToUpperInvariant(), Typeface.Title, 24, Colors.Dim);
            _sheet.Text(new Rect(cell.x, cell.y + 28f, cell.width, 32f), worn?.Name ?? kind.Without, Typeface.Body, 23, worn is null ? Colors.Text : Color.white);
        }
    }
}
