using System.Runtime.CompilerServices;
using HarmonyLib;
using RebirthClient.Common.Cosmetics;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Common.Players;
using RebirthClient.Venues.Common;
using StageHero.Play;

namespace StageHero.Characters;

/// <summary>Puts the character on stage that the player picked for a campaign.</summary>
/// <remarks>
/// The game saves its profiles while a song loads. So the character in the profile is never changed, not even for a moment:
/// the game only hears another name when it puts someone on stage.
/// </remarks>
internal static class CharacterOnStage
{
    private static readonly Random Chance = new();
    private static SongPlayer? _player;

    /// <summary>Throws if the game no longer has what this needs.</summary>
    public static void Apply(SongPlayer player)
    {
        foreach (var type in new[] { typeof(CharacterOnStage), typeof(Wardrobe) })
        foreach (var method in AccessTools.GetDeclaredMethods(type).Where(method => !method.ContainsGenericParameters)) RuntimeHelpers.PrepareMethod(method.MethodHandle); // what the hook calls has to fit the game too

        Hooking.HookAll($"{Plugin.Id}.characters", typeof(CharacterOnStage), hook => hook(typeof(PerformerSpawner), "Spawn", nameof(BeforeSpawn), null));
        _player = player;
        player.Casting = new Casting();
    }

    /// <summary>Someone is about to come on stage. The game does this for everyone in the band when it sets up a venue.</summary>
    private static void BeforeSpawn(Profile profile, PersonaInstrument instrument, ref CharacterCosmetic characterCosmetic, ref PrefabCosmetic instrumentCosmetic)
    {
        if (_player is not { Active: true, Casting: { } casting, Cast: { Pick.Character: { } id } cast }) return;
        try
        {
            var picked = Wardrobe.Character(id);
            var isPlayer = profile is not null && profile.Pointer == _player.Profile?.Pointer;
            if (picked is null)
            {
                if (isPlayer) Plugin.Logger.LogWarning($"The character for {cast.Campaign}, '{id}', is not unlocked in Stage Tour now, so the usual one plays.");
                return;
            }

            var who = characterCosmetic == null ? "" : Wardrobe.GroupOf(characterCosmetic);
            switch (casting.RoleOf(profile?.Pointer, who, Wardrobe.GroupOf(picked)))
            {
                case Role.Picked:
                    var guitar = instrument == PersonaInstrument.Guitarist && cast.Pick.Guitar is { } wanted ? Wardrobe.Guitar(wanted) : null;
                    Plugin.Logger.LogInfo($"On stage in {cast.Campaign}: '{picked.Id}' in place of '{IdOf(characterCosmetic)}', with {(guitar is null ? $"the usual '{IdOf(instrumentCosmetic)}'" : $"'{guitar.Id}' in place of '{IdOf(instrumentCosmetic)}'")}.");
                    characterCosmetic = picked;
                    if (guitar is not null) instrumentCosmetic = guitar;
                    break;
                case Role.StandIn when characterCosmetic != null:
                    var people = Wardrobe.Characters.Prepend(_player.Profile!.Persona.Character).ToList();
                    if (casting.StandIn(people.Select(Wardrobe.GroupOf).ToList(), Wardrobe.GroupOf(picked), Chance.NextDouble()) is not { } place) break;
                    Plugin.Logger.LogInfo($"In the band in {cast.Campaign}: '{people[place].Id}' in place of '{characterCosmetic.Id}', who is on stage already.");
                    characterCosmetic = people[place];
                    break;
            }
        }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"The character for {cast.Campaign} could not be put on stage, so the usual one plays. {error}");
        }
    }

    private static string IdOf(Cosmetic? cosmetic) => cosmetic == null ? "nothing" : cosmetic.Id;
}
