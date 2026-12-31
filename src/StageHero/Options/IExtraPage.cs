using StageHero.Play;

namespace StageHero.Options;

/// <summary>A page that not every version of the mod has.</summary>
internal interface IExtraPage
{
    void Enter();

    void Leave();

    /// <summary>Green.</summary>
    /// <returns>Whether it did something.</returns>
    bool Take();

    /// <returns>Whether something changed.</returns>
    bool Press(MenuButton button, MenuPhase phase);

    /// <returns>False if the page cannot be shown.</returns>
    bool Show(bool greenWorks, double now);

    void Hide();
}
