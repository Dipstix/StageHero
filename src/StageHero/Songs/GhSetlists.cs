namespace StageHero.Songs;

/// <summary>The solo careers of the first three Guitar Hero games, in the order of the originals.</summary>
public static class GhSetlists
{
    public static readonly GhSetlist Gh1 = new("Guitar Hero", "gh1", "gh1", new GhTier[]
    {
        new(new[] { ("I Love Rock 'n Roll", "Joan Jett"), ("I Wanna Be Sedated", "Ramones"), ("Thunder Kiss '65", "White Zombie"), ("Smoke on the Water", "Deep Purple"), ("Infected", "Bad Religion") }),
        new(new[] { ("Iron Man", "Black Sabbath"), ("More Than a Feeling", "Boston"), ("You Got Another Thing Comin'", "Judas Priest"), ("Take Me Out", "Franz Ferdinand"), ("Sharp Dressed Man", "ZZ Top") }),
        new(new[] { ("Killer Queen", "Queen"), ("Hey You", "The Exies"), ("Stellar", "Incubus"), ("Heart Full of Black", "Burning Brides"), ("Symphony of Destruction", "Megadeth") }),
        new(new[] { ("Ziggy Stardust", "David Bowie"), ("Fat Lip", "Sum 41"), ("Cochise", "Audioslave"), ("Take It Off", "The Donnas"), ("Unsung", "Helmet") }),
        new(new[] { ("Spanish Castle Magic", "Jimi Hendrix"), ("Higher Ground", "Red Hot Chili Peppers"), ("No One Knows", "Queens of the Stone Age"), ("Ace of Spades", "Motörhead"), ("Crossroads", "Cream") }),
        new(new[] { ("Godzilla", "Blue Öyster Cult"), ("Texas Flood", "Stevie Ray Vaughan"), ("Frankenstein", "Edgar Winter"), ("Cowboys from Hell", "Pantera"), ("Bark at the Moon", "Ozzy Osbourne") }),
    });

    /// <summary>The version for the Xbox 360, with 48 songs.</summary>
    public static readonly GhSetlist Gh2 = new("Guitar Hero II", "gh2x", "gh2", new GhTier[]
    {
        new(new[] { ("Surrender", "Cheap Trick"), ("Possum Kingdom", "Toadies"), ("Heart-Shaped Box", "Nirvana"), ("Salvation", "Rancid"), ("Strutter", "Kiss") }, ("Shout at the Devil", "Mötley Crüe")),
        new(new[] { ("Mother", "Danzig"), ("Life Wasted", "Pearl Jam"), ("Cherry Pie", "Warrant"), ("Woman", "Wolfmother"), ("You Really Got Me", "Van Halen") }, ("Tonight I'm Gonna Rock You Tonight", "Spinal Tap")),
        new(new[] { ("Carry On Wayward Son", "Kansas"), ("Search and Destroy", "Stooges"), ("Message in a Bottle", "The Police"), ("Billion Dollar Babies", "Alice Cooper"), ("Them Bones", "Alice in Chains") }, ("War Pigs", "Black Sabbath")),
        new(new[] { ("Monkey Wrench", "Foo Fighters"), ("Hush", "Deep Purple"), ("Girlfriend", "Matthew Sweet"), ("Who Was in My Room Last Night?", "Butthole Surfers"), ("Can't You Hear Me Knockin'", "The Rolling Stones") }, ("Sweet Child o' Mine", "Guns N' Roses")),
        new(new[] { ("Rock and Roll, Hoochie Koo", "Rick Derringer"), ("Tattooed Love Boys", "Pretenders"), ("John the Fisherman", "Primus"), ("Jessica", "Allman Brothers"), ("Bad Reputation", "Thin Lizzy") }, ("Last Child", "Aerosmith")),
        new(new[] { ("Crazy on You", "Heart"), ("Trippin' on a Hole in a Paper Heart", "Stone Temple Pilots"), ("Dead!", "My Chemical Romance"), ("Killing in the Name", "Rage Against the Machine"), ("Freya", "The Sword") }, ("Stop", "Jane's Addiction")),
        new(new[] { ("Madhouse", "Anthrax"), ("The Trooper", "Iron Maiden"), ("Rock This Town", "Stray Cats"), ("Laid to Rest", "Lamb of God"), ("Psychobilly Freakout", "Reverend Horton Heat") }, ("YYZ", "Rush")),
        new(new[] { ("Beast and the Harlot", "Avenged Sevenfold"), ("Carry Me Home", "The Living End"), ("Institutionalized", "Suicidal Tendencies"), ("Misirlou", "Dick Dale"), ("Hangar 18", "Megadeth") }, ("Free Bird", "Lynyrd Skynyrd")),
    });

    /// <summary>The version for the PlayStation 2 has 40 of those songs, in another order. A player with only these gets that career.</summary>
    public static readonly GhSetlist Gh2OnPlayStation = new("Guitar Hero II", "gh2", "gh2", new GhTier[]
    {
        new(new[] { ("Shout at the Devil", "Mötley Crüe"), ("Mother", "Danzig"), ("Surrender", "Cheap Trick"), ("Woman", "Wolfmother") }, ("Tonight I'm Gonna Rock You Tonight", "Spinal Tap")),
        new(new[] { ("Strutter", "Kiss"), ("Heart-Shaped Box", "Nirvana"), ("Message in a Bottle", "The Police"), ("You Really Got Me", "Van Halen") }, ("Carry On Wayward Son", "Kansas")),
        new(new[] { ("Monkey Wrench", "Foo Fighters"), ("Them Bones", "Alice in Chains"), ("Search and Destroy", "Stooges"), ("Tattooed Love Boys", "Pretenders") }, ("War Pigs", "Black Sabbath")),
        new(new[] { ("Cherry Pie", "Warrant"), ("Who Was in My Room Last Night?", "Butthole Surfers"), ("Girlfriend", "Matthew Sweet"), ("Can't You Hear Me Knockin'", "The Rolling Stones") }, ("Sweet Child o' Mine", "Guns N' Roses")),
        new(new[] { ("Killing in the Name", "Rage Against the Machine"), ("John the Fisherman", "Primus"), ("Freya", "The Sword"), ("Bad Reputation", "Thin Lizzy") }, ("Last Child", "Aerosmith")),
        new(new[] { ("Crazy on You", "Heart"), ("Trippin' on a Hole in a Paper Heart", "Stone Temple Pilots"), ("Rock This Town", "Stray Cats"), ("Jessica", "Allman Brothers") }, ("Stop", "Jane's Addiction")),
        new(new[] { ("Madhouse", "Anthrax"), ("Carry Me Home", "The Living End"), ("Laid to Rest", "Lamb of God"), ("Psychobilly Freakout", "Reverend Horton Heat") }, ("YYZ", "Rush")),
        new(new[] { ("Beast and the Harlot", "Avenged Sevenfold"), ("Institutionalized", "Suicidal Tendencies"), ("Misirlou", "Dick Dale"), ("Hangar 18", "Megadeth") }, ("Free Bird", "Lynyrd Skynyrd")),
    }, Longer: Gh2);

    public static readonly GhSetlist Gh3 = new("Guitar Hero III", "gh3", "gh3", new GhTier[]
    {
        new(new[] { ("Slow Ride", "Foghat"), ("Talk Dirty to Me", "Poison"), ("Hit Me With Your Best Shot", "Pat Benatar"), ("Story of My Life", "Social Distortion") }, ("Rock & Roll All Nite", "Kiss")),
        new(new[] { ("Mississippi Queen", "Mountain"), ("School's Out", "Alice Cooper"), ("Sunshine of Your Love", "Cream"), ("Barracuda", "Heart") }, ("Bulls on Parade", "Rage Against the Machine"),
            new[] { "Guitar Battle vs. Tom Morello", "Tom Morello Guitar Battle" }),
        new(new[] { ("When You Were Young", "The Killers"), ("Miss Murder", "AFI"), ("The Seeker", "The Who"), ("Lay Down", "Priestess") }, ("Paint It Black", "The Rolling Stones")),
        new(new[] { ("Paranoid", "Black Sabbath"), ("Anarchy in the UK", "Sex Pistols"), ("Kool Thing", "Sonic Youth"), ("My Name Is Jonas", "Weezer") }, ("Even Flow", "Pearl Jam")),
        new(new[] { ("Holiday in Cambodia", "Dead Kennedys"), ("Rock You Like a Hurricane", "Scorpions"), ("Same Old Song & Dance", "Aerosmith"), ("La Grange", "ZZ Top") }, ("Welcome to the Jungle", "Guns N' Roses"),
            new[] { "Guitar Battle vs. Slash", "Slash Guitar Battle" }),
        new(new[] { ("Black Magic Woman", "Santana"), ("Cherub Rock", "Smashing Pumpkins"), ("Black Sunshine", "White Zombie"), ("The Metal", "Tenacious D") }, ("Pride & Joy", "Stevie Ray Vaughan")),
        new(new[] { ("Before I Forget", "Slipknot"), ("Stricken", "Disturbed"), ("3's & 7's", "Queens of the Stone Age"), ("Knights of Cydonia", "Muse") }, ("Cult of Personality", "Living Colour")),
        new(new[] { ("Raining Blood", "Slayer"), ("Cliffs of Dover", "Eric Johnson"), ("The Number of the Beast", "Iron Maiden"), ("One", "Metallica") }, Boss: new[] { "The Devil Went Down to Georgia" }),
    });
}
