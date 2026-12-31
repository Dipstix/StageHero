namespace StageHero.Careers;

/// <summary>
/// The story of The Last Signal, from a garage to a show for the whole planet: a scene before the first stage, and one after
/// each. The people in it have no pronouns, so that every player can imagine them their own way.
/// </summary>
public static class LastSignalScenes
{
    public static readonly IReadOnlyList<Scene> All = new Scene[]
    {
        new("Nobody asked for this", "Your garage. Tuesday.", new[]
            {
                "You start a band in the garage. The lawnmower has to move out.",
                "There's no money for an amp, so you take one home from the trash.",
                "It hums even when it's unplugged, as if someone is on the other end.",
                "You play louder to drown it out. Now the whole street can hear you.",
                "Next door, Keith reaches for the decibel meter.",
            },
            new(0, "A bicycle", "$4.50", "Unplugged, still humming", 0.12f), "Your neighbor. Has written down every noise since March."),
        new("Loudest house on the street", "Blacktop House. A skatepark with a stage.", new[]
            {
                "Keith lost, measured you one last time, and wrote it down: TOO LOUD.",
                "You had it framed. It's the first review the band ever got.",
                "The skatepark three streets away heard everything, and wants you to play.",
                "But that stage belongs to Kid Kickflip, who doesn't share it for free.",
                "At home, the hum in your amp has changed. Now it keeps time with you.",
            },
            new(41, "A borrowed hatchback. Smells of dog.", "$38 and a pizza", "Keeps time with you", 0.25f), "Has already posted the video of beating you. You play tomorrow."),
        new("Big at one skatepark", "The Cinder Tap. A bar, if you're being kind.", new[]
            {
                "Kickflip lost, and took the video down. Two thousand people had saved it.",
                "Suddenly you have fans, so you buy a van to go and meet them.",
                "It was cheap because it only turns left. Every trip takes a bit longer.",
                "First stop: the Cinder Tap, a bar that pays its bands in cash and nachos.",
                "On the way, the hum comes out of the van's radio. The van has no radio.",
            },
            new(2041, "A van. Left turns only.", "$212 and nachos", "On a radio that isn't there", 0.4f), "Runs the bar. Rings the closing bell when a band gets too good."),
        new("They named a sandwich after you", "Berth Nine. The docks, after dark.", new[]
            {
                "You played right through Lorraine's closing bell. Now it hangs in your van.",
                "The bar named a sandwich after you. It's all onion, so everyone cries.",
                "Some dock workers cried too, and asked you to play at Berth Nine.",
                "Your dressing room there is a shipping container. It has a better door.",
                "That night, every ship in port hears your amp's hum on its radio.",
            },
            new(14_300, "Same van. New door.", "$1,900, all in coins", "Heard by every ship", 0.55f), "Built the stage by hand. Decides when you may leave it."),
        new("Approved by the union", "The Electric Nave. A cathedral with speakers.", new[]
            {
                "You outworked the Foreman, so the dock crew built you a tour bus.",
                "It's made of shipping containers and has a chimney. Nobody asked why.",
                "Then the phone rings. One band will get to play a show beamed into space.",
                "To be that band, you first have to win over a cathedral full of singers.",
                "That night the hum plays one of your own songs back to you. In tune.",
            },
            new(96_000, "A tour bus with a chimney", "$31,000, minus the chimney", "It knows your songs", 0.7f), "Has sixty singers praying that your amp breaks."),
        new("The choir is on the bus", "Crestline Arena. It has its own weather.", new[]
            {
                "The choir changed sides in the last verse. All sixty now live on your bus.",
                "Your band is on a billboard. Keith climbed up to ask it to keep quiet.",
                "The choir has perfect pitch, and has worked out what the hum really is.",
                "It's an answer. Someone out there heard you play, and has been practicing.",
                "Fill Crestline Arena, and the show in space is yours. Goldie just bought it.",
            },
            new(1_200_000, "One bus. Sixty-one toothbrushes.", "$2 million, on paper", "It's an answer", 0.9f), "Owns the arena and the front row. Wants your place in space."),
        new("Not for sale", "Valleyglow Festival. The night of the broadcast.", new[]
            {
                "Goldie offered you a fortune to lose. You said no, and kept the pen.",
                "So the show is yours. Tonight the whole planet listens, and so does space.",
                "Keith and Lorraine are in the front row. Neither will admit to being a fan.",
                "At nine o'clock your amp goes quiet, for the first time since the garage.",
                "Whoever was on the other end has stopped calling. They have arrived.",
            },
            new(40_000_000, "A helicopter. The van sulks.", "Enough. Finally.", "Gone quiet", 0f), "Has outplayed a thousand worlds, and each fell silent. You're next."),
        new("Still loud", "Everywhere with a speaker.", new[]
            {
                "You won. The Headliner heard your last chord, and asked for one more.",
                "A thousand silent worlds heard it too. One by one, they're tuning up.",
                "Keith filed a complaint against the whole planet. You had it framed.",
                "You could live anywhere now. You bought the garage, and the lawnmower.",
                "Your old amp is still unplugged, and the universe still echoes through it.",
            },
            new(8_000_000_041, "The old van. Still only turns left.", "$4.50. You bought the garage.", "Applause, mostly", 1f), "It's mostly applause. Last night it was a song nobody has written."),
    };
}
