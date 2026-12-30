using RebirthClient.Common.Menu;
using RebirthClient.Gameplay.Menu;
using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// After a lost guitar battle the game shows its own fail menu. That says how much of the song was played, and starts on
/// "Continue Song", which cannot win the battle any more. Here it says who won, and starts on "Restart Song". The boss has the
/// last word, in the room above the menu.
/// </summary>
internal sealed class FailMenuHelp
{
    /// <summary>First the player reads who won.</summary>
    private const float WordsAfter = 0.5f;

    private const float FadeSeconds = 0.3f;

    private readonly Sheet _sheet = new("last word", 30001);
    private FailMenu? _menu;
    private float _since;

    public void Update(SongPlayer player)
    {
        // Whoever gives up in the menu is still in a pause for the game, and the moment at the end is on the screen.
        if (!player.Active || !player.Guitars.IsLost || !player.IsPaused || player.Finale.HasBegun)
        {
            Hide();
            return;
        }

        if (_menu == null) Find(player);
        if (_menu != null && player.LastWord is var (boss, words)) Draw(boss, words, Time.unscaledTime - _since);
    }

    public void Hide()
    {
        _menu = null;
        _sheet.Hide();
    }

    private void Find(SongPlayer player)
    {
        _menu = Object.FindAnyObjectByType<FailMenu>();
        if (_menu == null) return;
        _since = Time.unscaledTime;
        _menu._descriptionText.text = player.Guitars.Battle?.HowItWasLost ?? "The boss won the battle";

        // The items have no names of their own. Restart is the one before No Fail.
        var items = _menu.GetComponentsInChildren<Navigatable>();
        for (var i = 1; i < items.Length; i++) if (items[i].Pointer == _menu._noFailToggle.Pointer) items[i - 1].Select();
    }

    private void Draw(string boss, string words, float age)
    {
        const int nameSize = 40, wordsSize = 42;
        const float top = 24f, height = 124f; // the game's menu begins just below that
        words = BossLines.Quote(words);
        _sheet.Begin(Mathf.Clamp01((age - WordsAfter) / FadeSeconds));
        var width = Math.Max(_sheet.Measure(boss.ToUpperInvariant(), Typeface.Title, nameSize).x, _sheet.Measure(words, Typeface.Body, wordsSize).x) + 96f;
        var box = new Rect((_sheet.Width - width) / 2f, top, width, height);
        _sheet.Box(box, new Color(0.005f, 0.008f, 0.02f, 0.94f), Colors.Orange);
        _sheet.Text(new Rect(box.x, box.y + 10f, box.width, 48f), boss.ToUpperInvariant(), Typeface.Title, nameSize, Colors.Orange, TextAnchor.MiddleCenter);
        _sheet.Text(new Rect(box.x, box.y + 54f, box.width, 58f), words, Typeface.Body, wordsSize, Color.white, TextAnchor.MiddleCenter);
        _sheet.End();
    }
}
