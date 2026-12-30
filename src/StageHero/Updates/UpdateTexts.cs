namespace StageHero.Updates;

/// <summary>What the player reads about a newer version.</summary>
public static class UpdateTexts
{
    public const string ModManager = "Do you use a mod manager? Then you can update Stage Hero in there.";
    public const string NoBrowser = "Your browser did not open. The address is on this page.";
    public const string Off = @"No more news about versions. To get it again, set Check = true in BepInEx\config\com.stagehero.mod.cfg.";
    public const string NotOff = @"That could not be saved, so it only counts until you close the game. See BepInEx\LogOutput.log.";

    private const string InBrowser = "Open its page in your browser";
    private const string Install = "Close the game before you put the new version in. Your career is kept.";

    public static string IsOut(ReleaseVersion latest, ReleaseVersion own) => $"Stage Hero {latest} is out. You have {own}.";

    public static string IsOpen(string site) => $"{site} is open in your browser.";

    public static string Dismissed(ReleaseVersion latest) => $"You will not hear about {latest} again.";

    public static IReadOnlyList<UpdateLine> Lines(ReleaseVersion latest, bool hasCampaigns) => new UpdateLine[]
    {
        new(UpdateChoice.Site, "Nexus Mods", InBrowser, $"{(hasCampaigns ? "Take the optional file, Stage Hero - Own Songs." : "Take the main file.")} {Install}", UpdateLinks.Nexus),
        new(UpdateChoice.Site, "Thunderstore", InBrowser, $"{(hasCampaigns ? "This is the page of Stage Hero Own Songs, which you have now." : "This is the page of Stage Hero.")} {Install}", hasCampaigns ? UpdateLinks.ThunderstoreOwnSongs : UpdateLinks.Thunderstore),
        new(UpdateChoice.Site, "GitHub", InBrowser, $"{(hasCampaigns ? "Take the zip that ends with -own-songs." : "Take the normal zip, without own-songs in its name.")} {Install}", UpdateLinks.GitHub),
        new(UpdateChoice.NotThisVersion, "Not this version", $"No more about {latest}", $"You will not hear about {latest} again. When there is an even newer version, you hear about that one."),
        new(UpdateChoice.Never, "Never tell me again", "No more about any version", @"Stage Hero stops asking GitHub once a day whether there is a newer version. To switch it on again, set Check to true under [Updates] in BepInEx\config\com.stagehero.mod.cfg."),
    };
}
