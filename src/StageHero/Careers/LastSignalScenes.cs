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
                "One guitar. One amp, found in the trash. No fans.",
                "The lawnmower moved out to make room for you.",
                "The amp hums when it's off. It hums when it's unplugged.",
                "That's probably fine.",
            },
            new(0, "A bicycle", "$4.50", "A hum", 0.12f), "Heard you tune up once. Wrote it down, with the time."),
        new("Loudest house on the street", "Blacktop House. A skatepark with a stage.", new[]
            {
                "Keith's meter gave you a score: Too Loud. You had it framed.",
                "Forty teenagers love you. So does Keith, who will deny it.",
                "The skatepark wants you on Friday. They have a real stage!",
                "The hum has found a beat. Nobody taught it one.",
            },
            new(41, "A borrowed hatchback. Smells of dog.", "$38 and a pizza", "A hum with a beat", 0.25f), "Posted the victory video already. You play tomorrow."),
        new("Big in one parking lot", "The Cinder Tap. A bar, if you're being kind.", new[]
            {
                "Kickflip took the video down. Two thousand people had saved it.",
                "You bought a van. It turns left. On good days, also right.",
                "The Cinder Tap pays you in cash. And in nachos.",
                "The static came on the van's radio. The van has no radio.",
            },
            new(2041, "A van. It turns left.", "$212 and nachos", "On a radio that isn't there", 0.4f), "Has ended more gigs than the power company."),
        new("They named a sandwich after you", "Berth Nine. The docks, after dark.", new[]
            {
                "Lorraine gave you the bell. It hangs in the van now.",
                "The Cinder Tap named a sandwich after you. Mostly onion.",
                "Next, the docks. Your dressing room is a shipping container.",
                "Every ship in port heard the static. At the same second.",
            },
            new(14_300, "Same van. New door.", "$1,900, all in coins", "Heard by every ship", 0.55f), "Built the stage by hand. Decides when you may leave it."),
        new("Approved by the union", "The Electric Nave. A cathedral with speakers.", new[]
            {
                "The Foreman gave you a hard hat. That's basically a hug.",
                "The dock crew built you a tour bus. It has a chimney.",
                "Then the phone rang: one concert, beamed into space. You're in!",
                "That night the static played your song back to you. In tune.",
            },
            new(96_000, "A tour bus with a chimney", "$31,000, minus the chimney", "It knows your songs", 0.7f), "Got sixty people to pray for rain on your show. It's raining."),
        new("The choir is on the bus", "Crestline Arena. It has its own weather.", new[]
            {
                "Sixty singers joined the tour. The bus is very full.",
                "You're on a billboard. Somebody drew you a lovely moustache.",
                "The choir worked it out: the static isn't noise. It's a reply.",
                "Something heard the first rock broadcast. It's been practicing.",
            },
            new(1_200_000, "Four buses. Three are choir.", "$2 million, on paper", "It's a reply", 0.9f), "Bought the arena, the front row and your parking spot."),
        new("Not for sale", "Valleyglow Festival. The night of the broadcast.", new[]
            {
                "Goldie's check bounced. So did the crowd, all night long.",
                "The slot is yours. Tonight you play for the whole planet.",
                "Keith came to see you. The meter stayed at home.",
                "At nine o'clock the static stopped. Something has arrived.",
            },
            new(40_000_000, "A helicopter. The van sulks.", "Enough. Finally.", "Gone quiet", 0f), "Has played a thousand worlds. None of them make a sound now."),
        new("Still loud", "Everywhere with a speaker.", new[]
            {
                "The Headliner heard your last chord, and asked for one more.",
                "A thousand silent worlds heard it too. They're tuning up.",
                "Keith has filed a noise complaint against the entire planet.",
                "Your old amp still hums. Now you know it's applause.",
            },
            new(8_000_000_041, "The old van. Now it turns right too.", "$4.50. You bought the garage.", "Applause", 1f), "Far away, somebody is shouting for an encore."),
    };
}
