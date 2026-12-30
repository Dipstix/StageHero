using StageHero.Look;
using UnityEngine;

namespace StageHero.Shop;

/// <summary>Draws the shop: the kinds at the top, what there is of the chosen one on the left, and the selected thing and what the player wears on the right.</summary>
internal sealed class ShopView
{
    private const float TabHeight = 58f;
    private const float ListTop = PageParts.ListTop + TabHeight + 14f;
    private const int Rows = 8;

    private readonly Sheet _sheet = new("shop", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second. The picture moves by itself.</summary>
    public void Show(ShopPage page, int money, LookWindowState window, Texture? picture, bool venuesAreOff, Notice notice, bool greenWorks, double now)
    {
        var state = page.StateOf(page.Item);
        var wanted = (page.Item, state, page.IsAsking, money, window, notice.Read(), greenWorks, (Screen.width, Screen.height, (long)now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Background(_sheet);
        PageParts.Heading(_sheet, left, "Shop", Tips.InJar(money, 0), Colors.Text, isComplete: false);
        DrawTabs(page, left);
        var first = PageParts.FirstRow(page.Selected, page.Lines.Count, Rows);
        for (var i = 0; i < Math.Min(Rows, page.Lines.Count); i++) DrawRow(page, first + i, new Rect(left, ListTop + i * PageParts.RowPitch, PageParts.ListWidth, PageParts.RowHeight));
        PageParts.ScrollBar(_sheet, left, first, Rows, page.Lines.Count);

        const float wornHeight = 200f, earnHeight = 112f;
        var side = new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, PageParts.ListTop, PageParts.SideWidth, PageParts.Bottom - PageParts.ListTop - wornHeight - earnHeight - 16f);
        DrawItem(page, state, money, window == LookWindowState.Shown ? picture : null, window == LookWindowState.Loading, side);
        DrawWorn(page, new Rect(side.x, side.yMax + 8f, side.width, wornHeight));
        var earn = new Rect(side.x, side.yMax + wornHeight + 16f, side.width, earnHeight);
        _sheet.Box(earn, Colors.Panel, Colors.Line);
        _sheet.Text(new Rect(earn.x + 24f, earn.y + 10f, earn.width - 48f, earn.height - 12f), ShopTexts.HowToEarn, Typeface.Body, 24, Colors.Dim, TextAnchor.UpperLeft, wrap: true);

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
        var pitch = (PageParts.ListWidth + gap) / page.Kinds.Count;
        for (var i = 0; i < page.Kinds.Count; i++)
        {
            var isChosen = page.Kinds[i] == page.Kind;
            var tab = new Rect(left + i * pitch, PageParts.ListTop, pitch - gap, TabHeight);
            _sheet.Box(tab, isChosen ? Colors.Selected : Colors.Row, isChosen ? Color.white : Colors.Line);
            _sheet.Text(new Rect(tab.x, tab.y + 2f, tab.width, tab.height), page.Kinds[i].Name.ToUpperInvariant(), Typeface.Title, 36, isChosen ? Color.white : Colors.Dim, TextAnchor.MiddleCenter);
        }
    }

    /// <summary>What the player wears has a tick and a locked trophy a padlock, so it does not take colour to tell.</summary>
    private void DrawRow(ShopPage page, int index, Rect row)
    {
        const float indent = 94f, tagWidth = 300f;
        var item = page.Lines[index];
        var state = page.StateOf(item);
        var selected = index == page.Selected;
        PageParts.Row(_sheet, row, selected);
        if (state == ItemState.Worn) _sheet.Icon(row.x + 29f, row.y + 23f, 36f, Icon.Tick);
        else if (state == ItemState.Locked) _sheet.Icon(row.x + 31f, row.y + 25f, 32f, Icon.Lock, Colors.Dim);
        else if (state != ItemState.Owned) _sheet.Text(new Rect(row.x + 4f, row.y + 2f, 86f, row.height), "$", Typeface.Title, 40, state == ItemState.ForSale ? Colors.Orange : Colors.Faint, TextAnchor.MiddleCenter);
        else if (item.Boss is not null) _sheet.Icon(row.x + 27f, row.y + 21f, 40f, Icon.Star, Colors.Orange);

        var canHave = state is not (ItemState.Locked or ItemState.TooDear);
        _sheet.Text(new Rect(row.x + indent, row.y + 6f, row.width - indent - tagWidth, 42f), item.Name, Typeface.Body, 32, canHave || selected ? Color.white : Colors.Dim);
        _sheet.Text(new Rect(row.x + indent, row.y + 43f, row.width - indent - 24f, 34f), item.About, Typeface.Body, 25, selected ? Colors.Text : Colors.Dim);
        _sheet.Text(new Rect(row.xMax - tagWidth - 24f, row.y + 6f, tagWidth, 42f), ShopTexts.Tag(page, item), Typeface.Body, 30, state switch { ItemState.Worn or ItemState.Owned => Colors.Blue, ItemState.ForSale => Colors.Orange, _ => Colors.Dim }, TextAnchor.MiddleRight);
    }

    private void DrawItem(ShopPage page, ItemState state, int money, Texture? picture, bool isLoading, Rect box)
    {
        var label = state switch { ItemState.Worn => "On stage now", ItemState.Owned => "Yours", ItemState.Locked => "Locked", ItemState.TooDear => "Not enough in the tip jar yet", _ => "For sale" };
        PageParts.Side(_sheet, box, label, page.Item.Name);
        const float width = 640f, textHeight = 84f;
        var window = new Rect(box.center.x - width / 2f, box.y + 104f, width, width * LaneFrame.Height / LaneFrame.Width);
        if (picture is not null) _sheet.Picture(window, picture, Color.white);
        else
        {
            const int bars = 24;
            var strength = isLoading ? 0.25f : 0.1f;
            if (isLoading) _sheet.Text(new Rect(window.x, window.center.y + 50f, window.width, 40f), ShopTexts.PictureComes, Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleCenter);
            Signal.Draw(_sheet, new Rect(window.center.x - 120f, window.center.y - 40f, 240f, 80f), bars, 4f, (_, place) => PageParts.Faded(Signal.ColorAt(place), strength));
        }

        _sheet.Text(new Rect(box.x + 24f, box.yMax - textHeight - 6f, box.width - 48f, textHeight), ShopTexts.About(page, money), Typeface.Body, 28, Colors.Blue, TextAnchor.UpperLeft, wrap: true);
    }

    private void DrawWorn(ShopPage page, Rect box)
    {
        var pitch = Math.Min(46f, 144f / page.Kinds.Count);
        _sheet.Box(box, Colors.Panel, Colors.Line);
        _sheet.Text(new Rect(box.x + 24f, box.y + 10f, box.width - 48f, 40f), "IN YOUR CAREERS NOW", Typeface.Title, 32, Colors.Dim);
        for (var i = 0; i < page.Kinds.Count; i++)
        {
            var kind = page.Kinds[i];
            var worn = page.WornOf(kind);
            var y = box.y + 52f + i * pitch;
            _sheet.Text(new Rect(box.x + 24f, y, 200f, pitch), kind.Name, Typeface.Body, 27, Colors.Dim);
            _sheet.Text(new Rect(box.x + 224f, y, box.width - 248f, pitch), worn?.Name ?? kind.Without, Typeface.Body, 27, worn is null ? Colors.Text : Color.white);
        }
    }
}
