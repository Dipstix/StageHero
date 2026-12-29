using System.Runtime.ExceptionServices;
using RebirthClient.Common.Players;
using RebirthClient.Gameplay;
using RebirthCommon.Info;
using UnityEngine;
using UnityEngine.InputSystem;
using InputManager = RebirthClient.Common.Input.InputManager;

namespace StageHero.Play;

/// <summary>
/// The battle of a song with a boss who plays too, from beginning to end: the boss comes on stage, one of the two wins, and the boss leaves
/// again. When anything about it fails, there are no battles until the game is restarted, but the song goes on like any other.
/// </summary>
internal sealed class BattleStage
{
    private RivalPlayer? _boss;
    private BattleEnd? _end;
    private Exception? _error;
    private bool _isOff;

    /// <summary>The battle, from the moment the song is set up.</summary>
    public GuitarBattle? Battle { get; private set; }

    /// <summary>Called when the player has lost. They can still try again from the stage.</summary>
    public Action? Lost { get; set; }

    /// <summary>Called when the player has won, but still has the last part of the song to play.</summary>
    public Action? WonEarly { get; set; }

    /// <summary>The song may not end yet.</summary>
    public bool HoldsTheSong => Battle is not null && _end is { HoldsTheSong: true };

    public bool HasBoss => _boss is not null;

    /// <summary>Stays true after the battle, until the song is set up again.</summary>
    public bool IsLost => _end is { IsLost: true };

    public bool IsBoss(Player player) => _boss?.Is(player) == true;

    /// <summary>Whether the game takes this for a button that the boss has pressed.</summary>
    public bool IsBoss(int place) => _boss?.Place == place;

    /// <summary>Somebody presses Start on a device that no player has. Nobody new joins a battle, but a player can have lost theirs.</summary>
    /// <returns>False if the game must not give it to anyone.</returns>
    public bool LetsJoin(InputManager inputs, InputDevice device) => _boss?.LetsJoin(inputs, device) != false;

    public void AfterJoin(InputManager inputs) => _boss?.AfterJoin(inputs);

    /// <summary>Call this when the game is about to set up the song.</summary>
    /// <param name="playsLead">On the same part as the player, or else on the other guitar part.</param>
    public void Join(string boss, bool playsLead, Profile player) => Try(() => _boss = RivalPlayer.Join(boss, playsLead, player));

    /// <summary>The song is set up. Without a boss on stage there is no battle.</summary>
    public void Begin(Func<RivalPlayer, GuitarBattle> create)
    {
        if (_boss is not { } boss) return;
        Try(() =>
        {
            Battle = create(boss);
            _end = new BattleEnd(Battle.LastPartAt is not null, Battle.EndSeconds.Win, Battle.EndSeconds.Loss);
        });
    }

    /// <param name="songIsOver">The moment on stage has begun.</param>
    public void Update(GameplayManager gameplay, bool songIsOver)
    {
        if (Battle is { } battle) Try(() => Follow(gameplay, battle, songIsOver));
    }

    /// <summary>The game has come to the end of the song. If nobody has won yet, that is the boss.</summary>
    /// <returns>False if the player first has to see how the battle ends.</returns>
    public bool MaySongEnd()
    {
        if (!HoldsTheSong) return true;
        Battle!.RunOut();
        return false;
    }

    /// <summary>The player quits in the fail menu.</summary>
    public void GiveUp() => _end?.GiveUp();

    /// <summary>Lets the battle do its part in the middle of the game's own work. If that fails, the next update deals with it.</summary>
    /// <param name="always">It puts something back, so it is also needed after an error.</param>
    public void InBattle(Action<GuitarBattle> action, bool always = false)
    {
        if (Battle is not { } battle || (_error is not null && !always)) return;
        try { action(battle); }
        catch (Exception error) { _error ??= error; }
    }

    /// <summary>Something about the battles does not work.</summary>
    public void TurnOff()
    {
        _isOff = true;
        Leave();
    }

    /// <summary>Forgets everything about the last song.</summary>
    public void Reset()
    {
        Leave();
        _end = null;
    }

    /// <summary>The song goes on without the boss.</summary>
    public void SendBossAway()
    {
        var boss = _boss;
        _boss = null;
        try { boss?.Leave(); }
        catch (Exception error) { Plugin.Logger.LogError($"The boss could not leave the game. Restart Stage Tour if there is a second player in the menu. {error}"); }
    }

    private void Follow(GameplayManager gameplay, GuitarBattle battle, bool songIsOver)
    {
        if (songIsOver)
        {
            battle.Stop();
            return;
        }

        if (_error is { } error) ExceptionDispatchInfo.Throw(error); // keeps where it went wrong

        // Without a player the game leaves the song, but not while the boss is there. And without the boss it is a normal song.
        if (!battle.HasStopped && battle.WhyNot is { } reason)
        {
            Plugin.Logger.LogInfo($"The guitar battle ends here, and nobody has won. {reason}");
            Leave();
            return;
        }

        _boss?.StayOffTheBar();
        battle.Update();
        switch (_end!.Next(battle.Result, gameplay.Paused ? 0 : Time.unscaledDeltaTime))
        {
            case BattleStep.CountLoss: Lost?.Invoke(); break;
            case BattleStep.CountWin: WonEarly?.Invoke(); break;
            case BattleStep.EndSong:
                battle.Stop();
                gameplay.FinishSong(); // which first shows the moment on stage
                break;
            case BattleStep.PlayLastPart:
                battle.Stop();
                SendBossAway();
                battle.PlayLastPart(battle.LastPartAt!.Value);
                break;
            case BattleStep.Fail:
                battle.Stop();
                SendBossAway(); // the game only lets a band fail if all of it did
                battle.FailPlayer();
                break;
        }
    }

    private void Leave()
    {
        try { Battle?.Stop(); }
        catch (Exception error) { Plugin.Logger.LogError($"The guitar battle could not be stopped. {error}"); }
        Battle = null;
        _error = null;
        SendBossAway();
    }

    private void Try(Action action)
    {
        if (_isOff) return;
        try { action(); }
        catch (Exception error)
        {
            TurnOff();
            Plugin.Logger.LogError($"The guitar battles failed and are off until the game is restarted. Their songs can still be played. {error}");
        }
    }
}
