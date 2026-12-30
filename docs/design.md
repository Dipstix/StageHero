# Stage Hero design

Items marked *(proposed)* have not been confirmed yet. Game behaviour marked *(untested)* comes from reading class definitions, not from running it.

## The careers

They all use the same career system with different song lists, stories and themes. Each keeps separate progress for every difficulty, and each is open from the start *(proposed)*. Four are built: **The Last Signal**, with the game's own songs, and those of **Guitar Hero**, **Guitar Hero II** and **Guitar Hero III**, which have their own section below. One with custom songs is only an idea so far.

| | The Last Signal | A career with custom songs *(proposed)* |
|---|---|---|
| Songs | The game's own (it lists 95, all with a guitar part on every difficulty) | Our curated list of custom songs |
| Size | 7 stages of 12 songs and a boss song, with the remaining 4 as secret songs | 7 stages of 5, then grow *(proposed)* |
| Boss unlocks after | 9 of 12 songs | 4 of 5 songs *(proposed)* |
| Story | See below | A sequel: bring music back to the worlds The Headliner silenced *(proposed)* |

- Guitar only to start, tuned on Hard first.
- The difficulty curve follows Guitar Hero 3: a steady climb that gets properly hard at the end. Stage Tour's newer mechanics add to it, mostly in the boss battles.
- Songs are ordered by the game's own guitar rating for the difficulty being played, the one its Tour mode uses to choose songs. On Hard it runs from 2.5 to 6.5.
- The order differs between difficulties, so each one gets its own career order. "Teenage Dirtbag", for example, is 8th on Hard but about half-way on Expert.
- The songs are divided evenly over the stages in order of difficulty. The hardest one of each stage goes to its boss, and the next hardest is secret if there are more than 12 others.
- A song is passed if one player on lead guitar gets to the end at the chosen difficulty and full speed, without failing. A secret song opens when all 12 others in its stage are passed.
- Progress is saved by song, and each stage's songs are saved with it, so a game update cannot move songs between stages. Songs added to the game later become secret songs of the stage they fit. Passed songs that the game removes still count.
- Losing to a boss means trying again, with no penalty.
- Stage Hero gets its own identity: its own themes, models and artwork, not only what the game has. Themes, songs and stages are data, so adding them does not mean rewriting the mod.
- Custom songs are for personal use. The repo and any release contain the song list, never the songs.

## The Guitar Hero careers

The solo careers of the first three Guitar Hero games, played with the player's own copies of the songs. They are in a separate build. The core mod has no list of their songs and cannot add any, and it never runs the code of the guitar battles. Stage Hero adds the songs to the game itself. They are only read, never copied, and nothing of them is in this repo.

- A career appears when all its songs are there. If some are missing it stays off, none of them are added, and the log says which. The first page of Stage Hero has a card for each campaign.
- The order is the original's own, and the same on every difficulty. A song is known by the `unlock_id` in its `song.ini`, or else by its title and artist. Of a song that was sold again for a later game, the copy of the career's own game comes first.
- The player can have more than one copy of a song. After the career's own game, those with a `notes.mid` come first, because a `notes.chart` is often made by a fan and only for Expert, and then it goes by the path. If a copy cannot be read, has no notes for a difficulty, or is a boss's song without the part of the boss, the next one is tried, so an extra copy never switches a career off. Only then is a second copy read, so this costs no time at the start. The log says which copies were left out.
- The notes are in a `notes.mid` or a `notes.chart`. Each has a reader of its own (`SongMidi` and `ChartFile`), and `SongChart` works out the times for both. If a folder has both files, the `notes.mid` counts, unless it is no good. A line in a `notes.chart` that makes no sense is left out, as in other games. These files can come from anywhere, so a damaged one must give a clear message, and never a long wait or a full memory.
- **Guitar Hero** has 6 tiers of 5 songs, without encores or bosses. 3 of them on Easy, 4 on Medium, and all on Hard and Expert open the next tier. The original stops after the fifth tier on Easy. Ours goes on.
- **Guitar Hero II** has 8 tiers and 8 encores: 5 songs in each tier on the Xbox 360, and 4 in another order on the PlayStation 2. The longer career comes first if the player has both. If one of the songs that only this one needs has no good copy, the shorter career is there instead, and the note about the songs says why. The songs needed are as in the first game, and all of them if there are only 4. The original has no encores on Easy. Ours has.
- We know that those games ask for 3 to 5 songs, but not exactly how many on which difficulty, so these numbers are ours *(proposed)*.
- **Guitar Hero III** has 8 tiers of 4 songs, 7 encores and 3 bosses. The three bosses usually have no `unlock_id`, so they are found by their titles. It takes the career's own versions, in which the player and the boss each have half of the song. The longer versions that were sold as extras usually have no part for the boss, so nobody could win a battle with them. A copy without Stage Power phrases is not used for a battle either, because then the player gets no attacks.
- 3 of a tier's 4 songs on Easy and Medium, and all 4 on Hard and Expert, open the encore, or the boss if there is one. The encore comes after the boss and opens the next tier. Tier 8 ends with its boss. An encore stays a surprise until it opens.
- The three bosses are guitar battles, see below.
- Stage Tour has seven venues, so some tiers share one *(proposed)*.
- Progress is in `guitar-hero-1.json`, `guitar-hero-2.json` and `guitar-hero-3.json`, next to the other career's `career.json`. It is kept by the place of a song in the career, so folders can be moved and renamed.
- The songs are added while the game reads its own. Their notes are given to the game in its own form, and their sound goes straight to its sound system. The parts that do this follow the [Custom Song Loader](https://github.com/MarcDufresne/CSL-Custom-Song-Loader) by MarcDufresne, under its MIT licence, which is in `src/StageHero/Loader`. We compared the notes of 316 songs with what that mod makes of them, and found no difference.
- If another mod adds the same song, by its title, artist and length, ours goes to the songs that the game knows but does not list. This is decided when the game makes its lists, after every mod has added its songs.
- An added song never sends a score and never writes to the game's saves, also if the player starts it from the game's own menus. If the mod cannot make sure of that, it leaves the song.

## The Last Signal

At your first garage gig, your busted amp picks up a strange static that gets louder at every show. Rivals want your slot on a concert being broadcast into space. Then you learn the static is a reply: something has been listening since the first rock broadcast, and it is coming to play. Every world it has out-played has gone silent.

| Stage | Title | Venue (its name in the game) | Boss | Trick *(proposed)* |
|---|---|---|---|---|
| 1 | Turn It Down! | Gibson Garage | Noise-Complaint Keith | Short Circuit |
| 2 | Dropping In | Skatepark (Blacktop House) | Kid Kickflip | Speed Run |
| 3 | Last Orders | Dive bar (The Cinder Tap) | Last Call Lorraine | Last Call |
| 4 | Heavy Lifting | Dockside (Berth Nine) | The Foreman | Overtime |
| 5 | Preaching to the Choir | Cathedral (The Electric Nave) | The Choirmaster | Full Choir |
| 6 | Selling Out | Arena (Crestline Arena) | Goldie Platinum | Paid Crowd |
| 7 | The Last Signal | Festival (Valleyglow Festival) | The Headliner | Final Broadcast |

### The scenes

The story is told in eight scenes: one before the first song, one after each boss, and the last of those is the end. Each has a title, where the band is now, four short lines, how the band is doing (fans, wheels, cash and the static), and who comes next. It is a road from rags to riches, with jokes that come back: the fans of the first stage are still in the number of the last one, the van that only turns left is still there at the end, and Keith never quite gives up. The static tells the real story. It hums, finds a beat, plays the player's own song back, turns out to be a reply, and goes quiet on the last night.

- A scene comes when the player is back on the campaign page, before the news about their song. If one is due on a difficulty that they have only just switched to, it comes when they press green on a song, and then green at its end starts that song. Red goes back to the list instead.
- The opening comes once until the game is closed, also if the player tries more difficulties, and never on one with songs passed.
- Wheels, cash and static stay as they were one scene earlier until the last line has been read, because they would give the joke away. The signal behind the title changes at the same moment, and dies on the last night.
- The lines come one by one, at 28 milliseconds a letter and a second extra for each. Green brings the rest at once, and then goes on. Both buttons have to be left alone for a moment first, after each press too, so that a double tap does not skip anything. A player who taps on and on gets through after two seconds at most.
- The career file says how many scenes were told. A file from before that has none, and counts as up to date, so nobody gets a pile of old scenes. Those players get one line that says there is a story and how to read it. If more than one is due, only the last is shown. If the file cannot be read there are no scenes, and the warning about that comes at once.
- The lines fit on one line on the screen. People in the story have no pronouns. There are no real people, brands or quotes.
- The Guitar Hero careers have no scenes. Their story is that of the original.

## Boss battles

Every boss has one trick that changes how their song is played. The campaign page says what it is. The boss's introduction says it before the song. A player who starts the song again gets no introduction, and then the name and rule are between the two highways for six seconds (three for the last boss, whose rounds are called one by one), unless they have lost to the boss before. They are also there while the song is paused. During the song nothing is drawn over the notes or above the highway, and there is as little to read as possible. A sound and a glow from behind the highway say that something happens: along both edges if it is about the notes, and behind the crowd meter or the Stage Power meter if it is about that. Orange is trouble and blue is good news. Only the bell also has words: the seconds left to use Stage Power are to the right of that meter, because the player has to act. And if there is something to count, such as a streak or the seconds of overtime, that is below the stars, with a bar. The numbers are a first guess, to be tuned on Hard by playing *(proposed)*.

### The battle

The boss plays the lead part too, on a second highway next to the player's, as a guest that the game plays for. There is one crowd for both, from 0 to 1, and it starts at 0.5. Each mistake moves it by 4 to 5 divided by the number of notes in the song, so a long song is as hard as a short one. Over 0.5 at the last note is a win, and at 0 the battle is lost at once.

- How often the boss misses a note is 11.3 to 21.5 % on Hard, higher on Easy and Medium, and lower on Expert. On Easy and Medium some bosses also have a factor of their own, because the tricks are not equally hard there. The bosses whose trick costs crowd by itself make more mistakes than the others, and the last battle is the hardest on every difficulty. The more of the crowd the player has, the more a boss concentrates, down to half as many mistakes. At three quarters that is called out once. Over 0.6 their mistakes also move the crowd less and less, down to a twentieth, or to half while an attack of the player is on them. The player's always count in full. So a clear lead is held with attacks and not by itself. After each loss they make 12 % more on Hard and Expert, 24 % more on Medium and 30 % more on Easy, for up to six losses, so nobody is stuck at one for good. While the player's Stage Power is on, 15 to 30 points come on top.
- Each phrase the player finishes loads an attack, at most three, and never the same one twice in a row. Tilting the guitar or the Stage Power button sends one, the newest first: dead frets (4 s, every note is missed), a broken string (8 s, every note on that fret is missed) and Lefty Flip (6 s, 60 points more misses). An attack also starts Stage Power for as much as one phrase gives, even with less than half a meter, and leaves the rest of the meter for the others.
- In a simulation on Hard, someone who misses 5 % of the notes nearly always wins. Someone who misses 10 % and uses their attacks beats Keith more than nine times out of ten and the Headliner seven times out of ten, with the others in between. Without attacks Keith still loses nine times out of ten, but the last four bosses only three to six times out of ten. And someone who misses 5 % until the last 30 seconds, and then every fourth note, loses about half of the battles. The tests keep it near that.
- In the last 30 seconds mistakes count triple, also with overtime, and the boss attacks as soon as the call about that has been read and their trick leaves room for it (the Headliner does not, because that is when Silence comes). What the boss only misses because of an attack or the Stage Power of the player counts once, as always. Otherwise it would be best to save every attack for the end. In the simulation that now makes little difference against most bosses, and it is much worse against Lorraine and the Headliner.
- When the crowd goes more than 0.03 over the middle to the other side, that is called out, at most every 8 seconds. The player's highway glows, the crowd cheers or boos, and the boss reacts.
- On Easy (the first 40 % of the song) and Medium (25 %) mistakes cannot bring the crowd below 0.2, so that a bad start is not the end.
- What Paid Crowd takes from the crowd only counts for a fifth here, and never goes below 10 %. It also halves what the boss's mistakes are worth, until the player has won the crowd. Overtime doubles the mistakes of both.
- Every boss attacks too, from about five times in the shortest song to fourteen in the longest: first after 18 seconds, and then every 23 to 28, or every 15 to 20 while the player has more than three quarters of the crowd. Keith sends an amp overload, Kickflip Lefty Flip, Lorraine a broken string, and the Foreman dead frets that a push of the whammy bar repairs (two on Expert). The Choirmaster has an amp overload and dead frets in turns, Goldie Lefty Flip and a broken string, and the Headliner all four. All go under names of their own, and while one is on its way its sign says what it will do. There are two seconds of warning and five of attack (three on Easy, four on Medium), and a broken string has to be tapped. The dead frets pass by themselves after two seconds, because no note can be hit then. Not every guitar has a whammy bar that works, so if a player did not push theirs, the next time is 0.8 seconds. In the simulation someone without one still beats the Foreman on Hard in six out of ten battles instead of nearly nine, and for the others it matters less. A boss who starts to fight back waits until 5 seconds after their last attack (6 on Medium, 7 on Easy). A boss who is under attack themselves waits until that is over, so attacks are also a defence. They also wait while the lights are out or about to go out, while the bell rings, and until their last attack has been dealt with. The bell waits for that too. The Headliner sends none during Silence.
- The game keeps its own rock meter for each player out of it, and does not count the song for anything.

### The introduction and the acts

Songs begin two seconds before their music. For a boss the mod lets the game begin 6.5 seconds earlier, and uses that time to show who they are, with a camera of our own from the front. They also act, for 2.4 seconds each: with a kick or a jump when they send something or their trick begins, by holding their head or bending double when an attack hits them or they lose the lead (for 3.4 seconds, and nothing cuts the first two short), with a taunt when they take it or have had nothing to do for 11 seconds, and at the end. A boss who has lost drops to their knees and stays there for as long as the results are open. Two out of three shots of the stage are of the boss, and all of them in the last 20 seconds. Until the battle is decided the other guitarist gets no shot of their own, because they would look like the one to beat. The moves are the game's own animations for guitarists. Each change of move is hidden behind a cut, because the animations do not fit together.

These are the tricks. Some of them, and some attacks, are different with the setting `ChangeYourNotes` off, see [below](#with-the-notes-as-they-were-written).

| Trick | What happens |
|---|---|
| Short Circuit | Every 18 seconds the lights go out for 4, after a warning. Notes are then only visible for about the last 0.7 seconds |
| Speed Run | Every note is a tap, and notes move 35% faster, up to a limit for players who already have them fast. The song itself does not speed up |
| Last Call | When you have an attack or enough Stage Power, a bell rings, at most every 30 seconds. Use one within 6 seconds, or lose half of both. A single attack is lost too |
| Overtime | Every note has to be strummed. Every 30 seconds a whistle starts 10 seconds of overtime, in which misses and stray strums count double for the crowd |
| Full Choir | Notes get another one next to them, so single notes become pairs and pairs become threes. The game's own modifier picks which |
| Paid Crowd | The crowd slowly turns on you, and the mistakes of the boss move it half as much, until you hit 10 in a row (5 on Easy, 8 on Medium). Every 30 seconds it is paid again if you have won it, and then it takes 15 (7 and 11). Stage Power keeps it from leaving. This alone never ends the song: the last tenth of the meter is only lost by mistakes |
| Final Broadcast | Short Circuit, then Last Call, then Paid Crowd with blackouts. The last 40 seconds are Silence: it all stays dark until you hit a third of the notes that are left in a row, at most 50. Five seconds later it goes dark once more, for half of what is left then, unless the song is nearly over |

- They are the same on every difficulty.
- When things happen follows from the time in the song, except the bell, which waits until you have an attack or enough Stage Power to use. After a pause the game goes back 2.5 seconds, and the boss waits until the song is where it was.
- If a game update breaks a battle, the bosses are off until the next start, and their songs can still be played and passed.
- The boss modifiers in the game itself are made for its Tour mode, such as one that steals Tour money. We use its note changes (taps, strums and extra notes) and do the rest ourselves.

### With the notes as they were written

With `ChangeYourNotes` set to `false` no boss changes what the player has to play. What the player sends to the boss stays the same. The campaign page, the introduction and the signs say what the boss does then.

| Boss | Usually | With the setting off |
|---|---|---|
| Keith | Lights out, amp overload | The same |
| Kid Kickflip | All taps, and the notes come in faster. Lefty flip | The notes come in faster, but are not all taps. A broken string |
| Lorraine | The bell, a broken string | The same |
| The Foreman | All strums, and overtime. Dead frets | Overtime, without the strums. Dead frets |
| The Choirmaster | Notes in twos and threes. Amp overload and dead frets | The bell. Amp overload and dead frets |
| Goldie | The paid crowd. Lefty flip and a broken string | The paid crowd. Dead frets and a broken string |
| The Headliner | The four rounds. All four attacks | The four rounds. The same attacks without lefty flip |
| Jon Protello | Amp overload, difficulty up, double notes, whammy bar | Amp overload, whammy bar |
| Count Chopula | What Jon Protello has, and a broken string | Amp overload, whammy bar, broken string |
| Hal Fyre | What Count Chopula has, and lefty flip | Amp overload, whammy bar, broken string |

- Where that makes a boss of The Last Signal easier or harder, they miss more or fewer notes than usual, with numbers for each difficulty. We let the computer play 4,000 battles against each on every difficulty, and it wins about as often as usual, at most 3 in 100 battles more or less. It misses 20 notes in a hundred on Easy, 15 on Medium, and 10 on Hard and Expert. Kid Kickflip can be up to about 11 in 100 battles harder than usual for someone who misses more, and up to about 5 easier for someone who misses less. Without a whammy bar that works, Goldie is harder too, because dead frets take the place of the flipped highway. The last battle is the hardest on every difficulty here too.
- The bosses of Guitar Hero III have the same numbers as usual. In our simulation the winner depends on how many battle phrases the player finishes, and hardly on what the boss sends, so it cannot tell if they are as hard.
- How much harder all strums and notes in twos and threes are, or how much easier all taps are, is a guess, and has to be tuned by playing. The simulated player finds them as easy as other notes. It matters: on Hard, someone who misses two more notes in a hundred beats the Foreman or the Choirmaster in about 55 of 100 battles instead of 87. So with the setting off these two may be easier than usual.

### On stage

Each boss is a character that we made ourselves. They stand where the game puts the second guitarist, and take over that performer's bones, so they play and move like everyone else and come and go with them. Two out of three shots of the venue are of them. Each has a guitar of their own, such as a shovel or a coffin, which hangs on the instrument that the performer holds. Behind them stands what they have brought: Keith's front door, Kickflip's ramp, Lorraine's bar. That stays where it is, and is gone with the song. Without venues (a setting of the game) there is nobody on stage. If a boss does not fit after a game update, the game's own performer stands there, and the song goes on as usual. `tools/characters` has how they are made.

### Guitar battles

The rules and numbers are those of the boss battles in Guitar Hero III, as others have written them down from the game. Nothing of the game itself is in this project. The rivals are characters of our own, like the other bosses.

- The song is the career's own version, in which both guitarists have their own half. The boss plays the rhythm part on a second highway next to yours, with their own guitar track. They are a guest player that the game's own bot plays, and they leave before the results.
- Each highway has its own rock meter and attacks above it, and the time you have left to win is between them. A new attack flies up from the notes, and the one that is next is big and has its name. A bolt of lightning goes to whoever is attacked and knocks their highway aside, and a sign over it says what it is and what to do about it. What the player has to act on is on top and the biggest, and an attack that has not begun yet says that it is coming. Dead frets have a cross on them, and a broken string is dark and snapped. When a rock meter is nearly empty its panel is red, and the edges of the player's highway too. At Death Drain only that is left. Every attack has a picture and a sound of our own.
- The game's own panel at the top right is hidden, because its stars and score add up what both of you do. Its progress bar and clock go with it, and the time left to win takes their place. The score, streak and multiplier on both highways are hidden too. The results screen shows your own score, how many of the notes you came to you hit, and the stars of the battle or none if you lost.
- Both rock meters start in the middle. A hit fills yours, and a miss or a stray strum empties it. In the red all of that counts 35% more, and in the green 15% less. Whoever's is empty loses at once. On Easy and Medium nobody can lose in the first fifth or tenth of the time.
- The Stage Power phrases of both parts are battle phrases. Each one gives an attack, never the same twice in a row. Up to three can wait, and a fourth takes the place of the newest. Tilting the guitar or the Stage Power button sends off the newest one, and there is no Stage Power.
- The boss never misses unless they are under attack. Then each fret of a note can go wrong, so attacks do the most when the boss has many notes or chords to play. They send off an attack after 1.7 seconds, or at once if they have two.
- If both still stand near the end of the song, the boss wins with Death Drain. It cannot be stopped. If the song ends before that has emptied your rock meter, you have lost too.
- If you lose you get the game's own fail menu, 1.5 seconds later so that you see it happen. It starts on Restart Song, and says who won. A win ends the song after 0.8 seconds. Only after Hal Fyre the song jumps to its last 51 seconds, and you play those alone and cannot fail any more. The win counts before that, so leaving early loses nothing. A win gives 3 to 5 stars for how full your rock meter is.
- After four lost battles you may skip Jon Protello or Count Chopula, with green while you hold orange on the campaign page. Then the encore is open, but the boss does not count as passed. You can beat them later. Hal Fyre cannot be skipped. The lost battles are counted for each difficulty, and only until the game closes.
- There is no battle in practice. If the boss is not on stage any more, the song goes on without the battle. If your guitar drops out, the boss leaves too, and the game closes the song as it always does. The log says why.

Who has an attack is for the usual setting, see [above](#with-the-notes-as-they-were-written).

| Attack | What it does | Until | Who has it |
|---|---|---|---|
| Amp overload | Each note goes away and comes back by itself, and the highway shakes | 7.5 seconds | All |
| Difficulty up | The notes are those of the next difficulty. There is none on Expert | 5 seconds | All |
| Double notes | Single notes become pairs and pairs become threes, by a fixed table, and all have to be strummed | 5 seconds | All |
| Whammy bar | All frets are dead | You push the whammy bar 3, 4, 5 or 6 times | All |
| Broken string | One fret is dead, or one more if you have one already | You tap it 6, 8, 10 or 12 times | Count Chopula and Hal Fyre |
| Lefty flip | The highway is turned around | 5 seconds | Hal Fyre |

Where there are four numbers, they are for Easy to Expert. The same attack again adds to the one that is on.

These things are not as in the original:

- Count Chopula's rock meter fills half as fast on Medium, Hard and Expert. We let the computer play the real songs 60 times by these rules. With the original's number, even a player who hits 98% of the notes lost two of three battles on Hard. With ours, one who hits 92% wins about half of them, about as many as against Jon Protello. Nobody has tuned this with a guitar yet.
- Difficulty up and double notes start with the first notes that cannot be seen yet. Stage Tour shows notes earlier than Guitar Hero III, so that takes about four seconds instead of two.
- Steal power is not here, because the original only has it when two players battle.

The bosses are characters of our own with joke names, not the real guitarists of the original: Jon Protello is a robot made of an amplifier and a television, Count Chopula a vampire, and Hal Fyre a manager from hell. 

If a battle breaks after a game update, the battles are off until the next start, and their songs can be played and passed like any other.

### Tweaks

Two small changes to Stage Tour itself work in every song and menu, not only in the careers. They only change what you see. Both can be turned off in the settings file, under `Tweaks`.

- **No intro videos.** The game goes straight to its title screen.
- **Steady frets.** Stage Tour throws a fret up at each hit and strum, also while you hold it down, and its glow blinks ten times a second. Now a fret that is held stays down and lit until you let it go, and its sparks fly once for each press.

## The end of a song

After the player's last note, the notes, scores and menus go away and only the stage is left. Big words over a picture of the signal say how it went. They stay for four seconds, over the rest of the song if there is any, and wait if the player pauses. A boss gets a bigger show of six seconds, which also says what is open now. The Headliner gets the whole screen for eight. Then come the game's results, and then the Stage Hero page with what the song opened. The words are our own, except that the Guitar Hero III career says "You rock!" and "Song failed" as the original did.

| Ending | Words |
|---|---|
| Passed | Loud and clear! |
| Failed, also if the player carried on | Signal lost *(the signal dies away to a flat line)* |
| Beat Keith | Noise complaint dismissed! |
| Beat Kid Kickflip | Kickflip wipes out! *(proposed)* |
| Beat Lorraine | Last call cancelled! *(proposed)* |
| Beat The Foreman | The Foreman clocks out! *(proposed)* |
| Beat The Choirmaster | The choir is yours! *(proposed)* |
| Beat Goldie | Goldie goes bust! *(proposed)* |
| Beat The Headliner | They heard you |
| Beat Jon Protello or Count Chopula | Protello is unplugged! / Chopula is toast! |
| Beat Hal Fyre | Contract torn up! |
| Any encore | What an encore! |

The words land with a deep drum and a cymbal crash. A boss gets a second one, with a pick dragged up the strings before it. A lost signal dies away in static. The mod makes these sounds itself, and also the bell, the whistle and the power cut of the bosses, so there are no recordings in it. The crowd of the venue cheers or boos with the game's own sounds, unless crowd sound is off in the game's settings, and the last boss also gets fireworks. All of it follows the game's volume.

The song counts from this moment, so it is not lost if the player quits before the results.

## The character of the player

Before a career starts for the first time, the player picks who is on stage in it: someone they have in Stage Tour, in one of their outfits and with one of their guitars. It works for every career, and there is one pick for all difficulties.

- The first choice is the same as in Stage Tour, and it is selected when the page opens, so green goes on as usual. The question comes until the player has chosen: red goes back to the first page and saves nothing. Players who are halfway through a career are asked too.
- The page comes before the opening scene, and does not depend on the setting for the story.
- It is changed on the first page, where a line says who plays in the selected career. The buttons below the songs of a career have no room for one more.
- Of the game's own characters and guitars, only what the player has unlocked is in the list. The mod never unlocks anything of the game, and does not show what is locked there.
- The game saves its profiles while a song loads, so the character in the profile is never changed, not even for a moment. The game only hears another name when it puts the player on stage. Songs that are not part of a career are left alone.
- Nobody is on stage twice. If the game wants to fill up the band with someone who is there already, the player's usual character comes, or else someone who is free.
- The page shows what the game says about them, and a window with the character itself, in the outfit and with the guitar that green would pick. The game has no pictures of its characters, so it makes them in the same way as in its own menus, from the same template, and we film them with a camera of our own. They stand far below the menu, where no other camera or light reaches. Small people look a little smaller, but everyone fills most of the window. They are turned a little, so that the neck of the guitar takes less room.
- How big someone is in the window is decided before the first picture, with room for how wide they can be at one moment, and it never changes after that. They lean about 0.3 m from side to side while they play, and the camera goes with them. It follows the bones and the guitar in every frame, and measures the whole shape twice a second. The log has where they are in the window for the first 12 seconds, if it also writes debug lines.
- Someone is loaded when the player has stayed on them for a fifth of a second. There is only ever one: the next is loaded when the one before is gone. All of it goes when the page closes. If the window fails, it is off until the game is restarted and the list takes its place. If it fails with a boss, only that boss has no picture, and the window says so.
- The bosses that the player has beaten, on any difficulty and in any career, can be picked for every career. A boss who was skipped is not beaten. The others are in the list too, with their name and how to unlock them, but not with a picture. That is no more than the career's own page says.
- A boss as the player is the same figure as the opponent, on the bones of the player's own performer, without the set behind them. Each figure owns what it is made of, so there can be two of the same boss. Their guitar is a part of them, so the player cannot change it.
- To make a figure takes a few tenths of a second on the game's main thread. While a song loads nobody sees that. For the window, the files are read and the pictures unpacked on another thread, and the rest is done in about ten frames.
- Picks are saved in `band.json` in the same careful way as the careers. One that is no longer unlocked stays in the file, and the usual character plays. On the page, red keeps it for later. Green saves exactly what the page shows, also over a pick like that.
- If a game update breaks this, there is no page and no button for it, and everything else works. If the page itself fails, the player reads that and goes on to where they were going.

## The tip jar and the shop

Career songs earn money, and the player spends it on looks in a shop that all careers share. The money in the story is something else: that belongs to the band in it, so the pages always say "tip jar".

- $10 for each new star, counted for each song and difficulty, and $50 for each boss, once for all difficulties. What is in the jar is never saved. It is what the careers are worth, minus what was paid for what the player owns. So progress from before the update counts, nothing can be paid twice, and two files cannot disagree.
- `shop.json` also has the most that each career was ever worth. Without that, the money of a career would go when its file is deleted or damaged, when its songs are gone, or in the build without the Guitar Hero careers. A career that is begun again pays when it goes beyond that.
- A career that cannot be saved pays nothing for now. What was passed in it is forgotten after a restart, and the shop should not pay for something that the career will forget.
- The file has what was paid for each thing. If an update changes a price, that is for who does not have it yet. What this version of the mod does not know stays in the file, and still counts as paid.
- If the file and its backup cannot be read, the shop is closed and writes nothing until that is solved. The careers go on, and what they earn is counted later, because it follows from them.
- The first green on something for sale only asks, and for a moment after that green does nothing, so two quick taps buy nothing. Any other button means no.
- Trophies are free. They are the player's from the first win on, also if the career is not there any more. A trophy of a boss in a career that is not there is not shown, unless the player has it.
- What the player buys is only a look, never an advantage. It is always the mod's own, never something that Stage Tour sells or keeps locked. Songs that are not part of a career keep the game's own looks.
- A window shows the selected look on a piece of highway with notes of all five colours, also if it is locked: wanting it is the point. The rest of the highway is what the player wears, and Stage Power is only on for a look of that kind. Without a lane of ours it is a plain dark one, because the game's own picture is not copied.
- That window is painted from the art of the looks itself, so there are no second pictures that could differ. The mod does that point by point on another thread, 30 times a second and only while the shop is open, and the game only gets the finished picture. A lane takes about a second to draw. The selected one is the first, the others follow while the player looks around, and all of them are kept until the game closes. Until a lane is there, the window says that it is on its way. The picture of a guitar is taken away as soon as another thing is selected, so none is ever seen under the name of another. If a look fails there, it has no picture and can still be bought. If that is the lane that the player wears, the other looks are shown on the plain one. Stage Power begins and ends there again and again, so that its start can be seen too.
- After the song, a small line on stage says how much it was and which trophy came with it. The news on the career page is long enough already, so the page only has the amount in its top line.

What one time through a career pays, on one difficulty and with its bosses:

| Career | Songs | Bosses | 3 stars | 4 stars | 5 stars |
| --- | --- | --- | --- | --- | --- |
| The Last Signal | 95 | 7 | $3,200 | $4,150 | $5,100 |
| Guitar Hero | 30 | 0 | $900 | $1,200 | $1,500 |
| Guitar Hero II | 48 | 0 | $1,440 | $1,920 | $2,400 |
| Guitar Hero III | 42 | 3 | $1,410 | $1,830 | $2,250 |

The cheapest thing costs $250, which is nine songs with three stars: a first evening. Everything together costs $5,350. So The Last Signal once, on one difficulty, buys 60 % of it with three stars everywhere and 78 % with four, and even five do not buy all of it. Other difficulties and careers pay for the rest.

## Looks

Our own looks for the highway, for the notes and for Stage Power. They change what a song looks like, and never how it plays. The player can wear one of each kind. Bosses can have a lane of their own, which the player gets as a trophy for beating them. The list is in `LookCatalogue`. A look that is not ready yet cannot be seen or won. The player buys and chooses them in [the shop](#the-tip-jar-and-the-shop).

| Ready | Kind | What it is |
|---|---|---|
| Garage floor | Lane | A light slab with a big oil stain, an orange cable under bits of tape, and a guitar drawn with chalk |
| Dead channel | Lane | A television that lost its picture: soft noise, torn bands, and "NO SIGNAL" |
| Dive bar boards | Lane | Warm boards with gaps, nails, scratches and what is left of some drinks |
| Building site | Lane | Pale concrete between two bands of warning paint, with the tracks of a digger. The Foreman plays on it |
| Stained glass | Lane | A church window with pointed arches in deep colours. The Choirmaster plays on it |
| Gold record | Lane | Golden records that are wider than the lane, with a piece of the label. Goldie plays on it |
| Vinyl | Notes | Small records on a record player: black grooves around a paper label, coloured vinyl below, and the dots around the edge of the plate |
| Worn picks | Notes | Old plastic without any shine, with a pick on the cap, scratches, and pale edges where the colour has come off |
| The Signal | Stage Power | The signal of the mod as broad blue bars all along the lane. It shoots from the frets to the far end, and then its waves come back, one for each pulse |
| Blue static fire | Stage Power | Flames from the player's end, violet outside and pale inside, with bits of static. They roar up the whole lane once, and then flare up on every pulse |
| Feedback | Stage Power | The howl of an amplifier as a green wave that stands in the middle of the lane, and grows from the middle outwards once in two pulses. It keeps away from the edges, where light means something in a battle |

- They are only in the songs of our careers. Setlists, quickplay and online rooms keep the game's own look, because scores are compared there. Nothing goes into the player's profile or the game's saves.
- The game has no looks like these, so none of ours can stand in for something it sells. All pictures are drawn by our own code from nothing, while the song loads (`LaneArt`). There are no picture files.
- Notes come first. On a screen the cap of a note is about 200 of 255 bright and its colour about as strong, and the game's own floor is about 35. Our lanes are at most 65 on average, and 122 in any shape as big as a part of a note. A lane can have colours, but no piece of it as big as a note comes near the colour of one. Nothing across it looks like a beat, and its edges are not lighter than the rest, because light there means something in a battle. The tests check this for every lane.
- A shop can show a small picture of a lane with `LaneArt.DrawSmall`, which is quicker than the real one.
- Our notes keep everything that the player reads (`NoteArt`): the five colours are as strong as the game's own and at least as far from each other, a strum has a grey cap in a black ring, a note without a strum a white cap and a white line around its body, and a tap a dark cap in a white ring. In Stage Power they glow orange. Open notes, missed notes, held notes, and the ring around notes of a Stage Power phrase are the game's own. Only the player has them, never a boss. If they do not fit after a game update, the player has the game's own notes and keeps their lane.
- Looks for Stage Power are light that lies over the floor and under the notes, on any lane, also the game's own (`PowerArt`, `LaneLight`). They are drawn by our own code on another thread, a small picture for every frame. If the game does not let us do that, the lane only gets a blue light that swells and fades.
- They pulse on every beat, every second one or every fourth, so that there are never more than three in two seconds. The rule for web pages, at most three flashes in a second, is never broken. Our own aim is stricter: at most two, and a change half as big counts too. The tests check that for places all over the lane, at many speeds and also at the start. Between those places, one or two in a thousand have a third small one at some speeds. Nothing gets near white. With `PulsingLane` set to `false` nothing moves or pulses. Notes and frets have the colours that the game gives them then.
- If a lane does not fit after a game update, that highway has the game's own look in that song, and the others keep theirs. The log says so, and the song goes on.
- The pulse is made with the game's own colour for the lane, or with brighter pictures if a version of the game does not have that. To try the second way, start the game with the environment variable `STAGEHERO_PULSE_BY` set to `Picture`, or to `Both` for turns.

### Guitars

The guitars of the bosses are trophies too: free once the player has beaten them, and then the player's own character can have them in the songs of our careers. None of them is for sale.

- Every figure holds its guitar with the bone that the game's instrument is, so the guitar comes off without a part of the boss (`GuitarShape`). It hangs on the player's usual instrument, which is hidden.
- The game knows for each of its instruments and each size of body how it hangs and where the left hand goes. `GuitarFit` says for each of ours which one it is held like. So the hands are the same whatever guitar the player has in Stage Tour.
- The character page has a guitar for each career, and the shop has one for all of them. The one from the shop is played, and what was picked on that page stays saved under it. Both pages say so in the line below, the character page shows the one from the shop with the pick under it, and the first page names the guitar. Someone who plays as a boss keeps the guitar of that boss.
- In the window of the shop the guitar turns around its neck. That is painted by the mod from the same model and pictures (`GuitarFrame`), on the other thread like the lanes, 20 times a second. That takes about a third of one core, and 17 MB that all guitars share. When the shop closes, that memory can be used again for other things. It starts with the front each time that it is selected, and the back passes quickly.
- The three of Guitar Hero III are only in the build for your own songs, like the bosses.
- If anything fails, the player has their usual guitar in that song. Nothing goes into the profile.
- To try one without the shop, start the game with the environment variable `STAGEHERO_GUITAR` set to the name of a boss's files, such as `kickflip`. With `kickflip SG` it is held like an instrument of the game whose name starts with SG. This goes before the guitar from the shop, and it also works for the guitar of a boss that is not beaten yet.

## Setlists

A random song, a random set of five, and up to 20 setlists of the player's own with up to 30 songs. They are for playing without a goal, so they are not part of a career.

- The mod only makes a playlist of the game's own kind and starts it as Quickplay. The game has these for online parties, and its results screen goes on to the next song by itself. So nothing of a song is changed, protected or judged by the mod, and the scores count.
- They have all songs that the game lists and that have a rating for lead guitar, also those of other mods. A song that another mod or a career adds keeps its own rules about scores.
- A random set goes from easy to hard, like a night on stage. Random songs do not come twice until half of all songs have had their turn. That is forgotten when the game closes.
- The venue is the game's own number for any venue, which it reads again for each song.
- The difficulty is the one in the player's profile, as on the game's own difficulty screen. The page reads it when it opens, and writes it when a set starts.
- The first page opens first, also for a player with a single career. That is one press more on the way to the career, but nobody has to find the setlists.
- They are saved in `setlists.json` in the same careful way as the careers. Songs that are not in the game now stay in the file and are skipped. They do not count towards the 30, and go when the player takes out the last song that is there.
- One player on lead guitar, like the careers. The game could do it for more, so that can come later *(proposed)*.

## The look

- The pages follow Stage Tour: its fonts, button pictures, colours and moving background, read from the running game and never copied into the repo. Menus may borrow the feel of Guitar Hero, but not its artwork.
- Our own part is the signal: a waveform from blue to orange, in the main menu and at the end of a song.
- Blue is for good news, orange for the next thing to do and for real problems, and grey for what is locked.
- What matters is never shown by colour alone.
- If a game update takes away something the look needs, such as a font or a picture, that part is left out. If the menu item cannot be added, also because the main menu is not where it was, F9 opens the page and a hint says so.

## Build stages

1. Repo, save backup, mod loader, and a test mod that responds to the guitar.
2. Read the song list and sort it by guitar difficulty.
3. Launch a chosen song in a chosen venue.
4. The Last Signal in the song list: titled stages, locks, and saved progress.
5. The look: an item in the main menu, pages and messages in the style of the game, and a moment on stage at the end of each song.
6. Boss battles: a trick for each boss, and sound for the end of a song. **This completes the proof of concept.**
7. The Guitar Hero III career with the player's own songs, and its guitar battles.
8. The careers of Guitar Hero and Guitar Hero II, also with the player's own songs.
9. An idea for later: perhaps a career with custom songs, with its own story and art.

## Game hooks

Stage Tour is a Unity 6000.3.19f1 IL2CPP game. These were read from build 27382270, and are untested unless the table says otherwise.

| Need | Hook |
|---|---|
| Read the song list | `GlobalVariables.Songs.Cache` (works in the game) |
| Rate a song's difficulty | `TourSongSelector.GetIntensity(song, instrument, difficulty)` (works in the game; `SongReader` explains how to read the result) |
| Start a song | `LoadingRoutineHelpers.EnqueueGameplayScene` with the song and venue, then `LoadingManager.UnloadSceneAndLoad`, as the game's difficulty screen does (works in the game) |
| Play on another difficulty | Change the profile only while `GameplayManager.Awake` sets the song up (works in the game; only the usage statistics read it later, and the mod skips those) |
| Stay off the leaderboards | `Awake` opens the score stream only if `GameServer.IsLoggedIn` (works in the game). `GameplayAnalyticsReporter.TrySubmit` sends usage statistics |
| Stay out of the saves | `Band.DisableSaves` right after `Awake`, and again before `GameplayManager.FinishSong` (works in the game). `GameplayManager.UpdateSectionStats` saves practice progress when a song is quit |
| Stay out of the achievements | The game can complete one during a song, even if the song is not saved, and Steam gets it at once. All go through `CheckboxAchievement.MarkCompletion`, `CountedAchievement.set_Progression` and `SongTrackingAchievement.AddSong`, so these are skipped during a career song (works in the game), and also during any song that was added to the game |
| Know that a song could not be loaded | `GameplayManager.QuitSong`. The game switches the manager off before it calls this for that reason, and when the player quits it is still on |
| Know if a song was passed | `GameplayManager.FinishSong` is called when a song ends, or when the player gives up on the fail screen. Quitting from the pause menu does not call it. `Band.CreateResultStats` then has the stars, the players, and whether the player ever failed (works in the game). It should be the same with No Fail on (read in the code, not tried). With two players it only says failed if both failed |
| Take over the menu | `InputManager.SendMenuInput` gets every menu button from every device (works in the game) |
| Notice the last note | `IEngineControl.NoteIndex` reaches `NoteCount`, and `PendingScore` is 0 once a held note is over (works in the game). A long note that is hit early also has 0 until its own time, so the mod waits until this has been so for a quarter of a second (read in the code) |
| Stay on stage a little longer | A `FinishSong` that is blocked is asked for again every frame at the end of a song, but only once after a fail, so the mod then calls it itself (works in the game) |
| Add a main menu item | Copy the Play item and its preview in `MainMenu` before they wake up (works in the game) |
| Clear the stage | Switch off the `Canvas` next to `GameplayManager`. It draws the notes, the scores, and the pause and fail menus (works in the game) |
| Use the menu background | `RenderMenuBackgroundCustomRenderer.RenderTarget` (works in the game) |
| Name the mode in the results | `Results._gameModeIndicator` (works in the game) |
| Change all notes | Change the modifiers of the profile only while `GameplayManager.Awake` sets the song up, for example `AllTaps`, `AllStrums` or `DoubleNotes`. In `GameplayParameters.GlobalModifiers` these do nothing. Most of the flags that sound like live effects are only labels, and the game's boss effects in `RebirthCommon.Engine.BossMods` need its Tour mode |
| Change the crowd and Stage Power meters | `IEngineControl.GetConfig()` has `HealthBar`, with the points for a hit, a miss and a stray strum, and `StarPowerProvider` (works in the game). After taking Stage Power, call `CheckForUnavailable`, or it still looks ready to use |
| Darken only the venue | The notes, scores and menus are in an overlay canvas with order 0, so a canvas below that is over the venue only |
| Give one highway another floor | `HighwayMaterial._trackMesh` is its renderer, and all highways share one material. The game reads the property block before it writes how far the lane has moved, so a `_Diffuse` of our own in there stays (works in the game). The alpha of that picture makes the lane darker, and black at 255, so it has to be 0 (read in the shader) |
| Change the light on that floor | `_HighwayWoodTint` in the same block. The shader multiplies only the floor by it, and not the metal around it (works in the game) |
| Draw over the floor and under the notes | A flat mesh of our own on the object of the lane, 0.004 above it, on its layer and with its rendering layers, drawn with `Graphic.defaultGraphicMaterial` at 2790 (works in the game). The game has its solos in the same way at 2800. Notes write depth and the lane fades by depth, so both work by themselves. The inside of a fret is lower than the lane: the game marks it with 1 in the stencil buffer, and our material leaves those places out, as its solos and beat lines do. Beat lines are only 0.02 high, so anything higher covers them (both work in the game) |
| Give the notes of one highway another picture | `NoteRenderer._rightyConfig` and `_leftyConfig` have `UniqueNoteModels`, one for each shape, and each has a list `_models` with a mesh and a material. Every highway has lists of its own, and the material is read from there for every frame, so another material in the list is enough (works in the game). The property block of the notes is cleared for every frame. All notes share one picture, in which each part has its place (`NoteArt`) |
| Know where the beat is | `Chart.BeatMap.TimeToBeats` *(untested)* |
| Change the speed of the notes | `Highway._trackSpeedMultiplier` (works in the game) |
| Let a song begin earlier | Set `EngineConfig.START_TIME` before `GameplayManager.Awake`, and put it back once `_songStarted` is true (works in the game) |
| Look at the boss | A `CinemachineCamera` of our own with a very high priority goes before all of the venue's cameras (works in the game) |
| Hide a change of move | The game gives everyone in the band another move at each camera cut of the chart. Added songs have no cuts of their own, so the mod makes them from the beats (works in the game) |
| Put a boss on stage | After `GuitaristPerformerTemplate.OnInitialized`, hang our own model on the bones of the performer who is not the player, and on their `GuitarAndBassCosmeticInfo` (works in the game). The game's bodies come in several pieces with axes of their own, and some have no toes |
| Give the player another guitar | After the same method, hide what is below `GuitarAndBassCosmeticInfo` and hang our own model there. The hands follow `GuitaristPersonaTemplate.SpawnedInstrumentName` when `IKAnimator.Initialize` and `ApplyInstrumentOffsets` are called again (works in the game) |
| Show a character on our own page | A copy of the menu's `GuitaristPersonaTemplate`, which the spawners in `MenuBackground` hold, with `Initialize` for the character and the guitar. Destroying it gives back what it loaded (works in the game) |
| Let another character play | Change the character and the guitar that `PerformerSpawner.Spawn` gets. It is called for everyone in the band, with a profile only for real players (works in the game) |
| Show the boss | `VenueCameraManager.ActivateRandomCamera` chooses each shot, and `ActivateCamera` shows it. Both only know "a guitarist", and in a battle there are two. Each brings cameras of their own, which the game takes out of them and ties to one of their bones with a `ParentConstraint`: the camera itself, or what it follows. That is how the mod knows whose they are. Of the 27 that a boss has in most venues, it uses the ones that show them well in all seven venues. The others are in a wall or behind a pillar there, or have the face behind the crowd meter (works in the game) |
| Add a computer player | `PlayerContainer.AddLocalPlayer` with a guest profile that has `IsBot`, just before `GameplayManager.Awake`, and `RemoveLocalPlayer` after |
| Make the computer miss | `EngineConfig.IsBot` off until the note has passed (a player's bot was switched off this way in the game) |
| Block a fret | Clear it in `GuitarHitLogic._buttonMask` just before `UpdateHitLogic`. The step that sets it is built into a bigger one, so it cannot be hooked |
| Change notes during the song | Write to the memory behind `GuitarTrack.Notes` and `Sustains`, see `LiveNotes`. `GetElement(i)` and `GetMicroseconds(i)` return a reference, and the generated libraries turn that into a pointer to a boxed copy, so what they give is wrong. The rules and the highway can each have their own notes |
| Play a part of a song in a list | `PreviewContext.Create` and `Stop`, as in the game's own list. As there, the menu music is off meanwhile (`MenuStateManager._musicPlayer`), and the sound filter of the garage makes way for that of the song list (`GarageSnapshotManager`) |
| Play a sound | `RuntimeManager.PlayOneShot` for one of the game's, and `AudioManager.CoreApi` with `AudioManager.MasterChannelGroup` for our own |
| Read the guitar | `PlasticBand.Devices.FiveFretGuitar` (works in the game) |
| Notice a song starting | Scene 2, `Gameplay`, is loaded (works in the game). Scene 1 is `Menu`, 3 is `Results` |
