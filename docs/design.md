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

The solo careers of seven Guitar Hero games and the first Rock Band, played with the player's own copies of the songs. They are in a separate build. The core mod has no list of their songs and cannot add any, and it never runs the code of the guitar battles. Stage Hero adds the songs to the game itself. They are only read, never copied, and nothing of them is in this repo.

- A career appears when all its songs are there. If some are missing it stays off, none of them are added, and the log says which. The first page of Stage Hero has a card for each campaign.
- The order is the original's own, and the same on every difficulty. A song is known by the `unlock_id` in its `song.ini`, or else by its title and artist. Of a song that was sold again for a later game, the copy of the career's own game comes first.
- The player can have more than one copy of a song. After the career's own game, those with a `notes.mid` come first, because a `notes.chart` is often made by a fan and only for Expert, and then it goes by the path. If a copy cannot be read, has no notes for a difficulty, or is a boss's song without the part of the boss, the next one is tried, so an extra copy never switches a career off. Only then is a second copy read, so this costs no time at the start. The log says which copies were left out.
- The notes are in a `notes.mid` or a `notes.chart`. Each has a reader of its own (`SongMidi` and `ChartFile`), and `SongChart` works out the times for both. If a folder has both files, the `notes.mid` counts, unless it is no good. A line in a `notes.chart` that makes no sense is left out, as in other games. These files can come from anywhere, so a damaged one must give a clear message, and never a long wait or a full memory.
- **Guitar Hero** has 6 tiers of 5 songs, without encores or bosses. 3 of them on Easy, 4 on Medium, and all on Hard and Expert open the next tier. The original stops after the fifth tier on Easy. Ours goes on.
- **Guitar Hero II** has 8 tiers and 8 encores: 5 songs in each tier on the Xbox 360, and 4 in another order on the PlayStation 2. The longer career comes first if the player has both. If one of the songs that only this one needs has no good copy, the shorter career is there instead, and the note about the songs says why. The songs needed are as in the first game, and all of them if there are only 4. The original has no encores on Easy. Ours has.
- We know that those games ask for 3 to 5 songs, but not exactly how many on which difficulty, so these numbers are ours *(proposed)*.
- **Guitar Hero III** has 8 tiers of 4 songs, 7 encores and 3 bosses. The three bosses usually have no `unlock_id`, so they are found by their titles. It takes the career's own versions, in which the player and the boss each have half of the song. The longer versions that were sold as extras usually have no part for the boss, so nobody could win a battle with them. A copy without Stage Power phrases is not used for a battle either, because then the player gets no attacks.
- 3 of a tier's 4 songs on Easy and Medium, and all 4 on Hard and Expert, open the encore, or the boss if there is one. A beaten boss opens the next tier. Without a boss, those songs do. The encore opens at the same moment and is extra: it pays more, but nobody has to play it to go on. Tier 8 ends with its boss. An encore stays a surprise until it opens.
- **Guitar Hero: Metallica** has the 9 stages of the original, with 1 to 10 songs in each. The ninth is the bonus stage of some versions. Without its three songs the career ends after the eighth. About three quarters of a stage opens the next one, on every difficulty. The last song of each stage is its encore, except in the Ice Cave, which has one song. It has no bosses, characters or paintings of its own.
- **Guitar Hero World Tour** has the 18 gigs of its guitar career, **Guitar Hero 5** its 14 venues, and **Guitar Hero: Warriors of Rock** the 11 chapters of its quest, all in the order of the originals. They work as the one of Metallica does, and the last song of each stage is the encore there too, also where the original had none. They have no bosses, characters or paintings of their own.
- The two guitar duels of World Tour are normal songs in a bonus stage at the end, so that nobody misses the career because of them *(proposed)*.
- **Rock Band** has the nine cities of its solo tour for guitar, and its 13 bonus songs as a bonus stage at the end *(proposed)*.
- These five careers are only files in `Careers/GuitarHero`, and need no code. Another game can be added in the same way. `tools/careers` checks a folder with songs against it.
- The three bosses are guitar battles, see below.
- Stage Tour has seven venues, so some tiers share one *(proposed)*.
- Progress is in a file for each career, such as `guitar-hero-1.json`, next to the other career's `career.json`. It is kept by the place of a song in the career, so folders can be moved and renamed.
- The songs are added while the game reads its own. Their notes are given to the game in its own form, and their sound goes straight to its sound system. The parts that do this follow the [Custom Song Loader](https://github.com/MarcDufresne/CSL-Custom-Song-Loader) by MarcDufresne, under its MIT licence, which is in `src/StageHero/Loader`. We compared the notes of 316 songs with what that mod makes of them, and found no difference.
- The game measures Stage Power in bars, and needs to know how many there are before each change of the time signature (`SongChart.BarTicks`). Its own `QuarterTickOffsetToMeasureTicks` already gives the sum from the start, so nothing may be added to it. Until 0.12.0 we did that, and the count doubled with every change.
- If another mod adds the same song, by its title, artist and length, ours goes to the songs that the game knows but does not list. This is decided when the game makes its lists, after every mod has added its songs.
- An added song never sends a score and never writes to the game's saves, also if the player starts it from the game's own menus. If the mod cannot make sure of that, it leaves the song.

## The Last Signal

At your first garage gig, your busted amp has a strange hum that gets louder at every show. Rivals want your slot on a concert being broadcast into space. Then you learn the hum is an answer: something has been listening since the first rock broadcast, and it is coming to play. Every world it has out-played has gone silent.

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

The story is told in eight scenes: one before the first song, one after each boss, and the last of those is the end. Each has a title, where the band is now, five short lines, how the band is doing (fans, wheels, cash and the hum), and who comes next. It is a road from rags to riches, with jokes that come back: the fans of the first stage are still in the number of the last one, the van that only turns left is still there at the end, and Keith never quite gives up. The hum of the old amp tells the real story. It finds a beat, plays the player's own song back, turns out to be an answer, and goes quiet on the last night. In the end it is back, and most of it is applause.

- A scene comes when the player is back on the campaign page, before the news about their song. If one is due on a difficulty that they have only just switched to, it comes when they press green on a song, and then green at its end starts that song. Red goes back to the list instead.
- The opening comes once until the game is closed, also if the player tries more difficulties, and never on one with songs passed.
- A scene is staged like a short film: black bars, a painting that fills the screen, a big title, and the lines as captions at the lower left. Each has its own shots, and the camera moves to another one for a line that needs it.
- Wheels, cash and hum only come after the last line has been read, because they would give the joke away. They are in a strip at the bottom, small, next to who waits in the next stage. The fans count up first. The signal changes at the same moment, and dies on the last night.
- The lines come one by one, and each sentence by itself, because the joke is often in the last one: 28 milliseconds a letter, 0.4 seconds for each sentence and as much for each line. Green brings the rest at once, and then goes on. Both buttons have to be left alone for a moment first, after each press too, so that a double tap does not skip anything. A player who taps on and on gets through after two seconds at most.
- The career file says how many scenes were told. A file from before that has none, and counts as up to date, so nobody gets a pile of old scenes. Those players get one line that says there is a story and how to read it. If more than one is due, only the last is shown. If the file cannot be read there are no scenes, and the warning about that comes at once.
- The song during a scene is the one that the player goes on to: the one they have chosen, or else the first one that the last boss has opened. It simply goes on in the list after that. A song that is still a secret is never played. On the last night the music stops at the last line, together with the hum, and the end has the very first song of the career. It starts after the last chord has rung.
- Each place has a sound that goes on: rain and a hum, skateboards, a van, a harbour, a cathedral, a bus, a festival, and the old amp. What happens in a line has its own, such as the lawnmower that leaves, or all ships' horns at once. If the player skips a line, its sound is left out. It comes with its own sentence, and not with the whole line. The noise of the festival stops with the last line there, and in the end the hum of the old amp turns out to be applause, with something else far behind it. The sounds are cut and mixed from recordings that are free for all, with strings, drums and voices that are worked out ([how, and from where](../tools/sounds/README.md)). The places are far quieter than the song, and nothing is more than 3 dB louder than it.
- The lines fit on one line on the screen. People in the story have no pronouns. There are no real people, brands or quotes.
- The Guitar Hero careers have no scenes. Their story is that of the original.
- After the last scene comes a page with the player's own tour (`EndingPage`), over the picture of that scene. It has the career, the difficulty, how many songs were passed there and with how many stars, how many bosses are beaten, and what the tip jar ever got. These are only numbers from the files of the player. Losses are not saved, so it says nothing about them. The fans and the van are those of the story. Under them is what there still is to do: songs that were not passed, a harder difficulty, and the shop.
- It comes when the last stage of a career is done, on every difficulty, and after the ending when that is read again. The careers without a story have it too, without fans and van. There it is what orange and yellow show when the career is done.

### What the bosses say

Each boss has a voice of their own, and all lines are in `Careers/BossLines.cs` and `Careers/GhVoices.cs`, and the first dares next to the bosses in `Story.cs` and `Gh3Story.cs`. They follow the same rules as the scenes: no pronouns, no real people, brands or quotes, and a line that needs to be explained goes.

| When | Where |
|---|---|
| The first dare | The introduction, and the panel on the page while they wait |
| A rematch, at least three lines | The introduction. They take turns by how often the boss was met on all difficulties, so it is never the same one twice in a row. A song that is started again has no introduction and does not count |
| They win | Above the game's fail menu, and on the page until they are beaten |
| They lose | On stage, under the big words. The page after it says what is open now. The first time that the last boss is beaten, the stage says that the career is complete |
| After that | On the page, and on the character page |
| Two notes | On the page, in the panel of the boss, after 3 and 6 songs of their stage. Each comes once, whatever the difficulty, and only with a song that is passed for the first time. If a player is already past one, they do not get it later |

- How often each boss was met and which notes were shown is in the career file, in `Met` and `Notes`. Files from before that do not have them, and a boss who is already beaten counts as met once. An older version of the mod leaves them out when it saves.
- The bosses of Guitar Hero III send no notes. Their careers have no story of ours, and three or four songs open the boss.

## Boss battles

Every boss has one trick that changes how their song is played. The campaign page says what it is. The boss's introduction says it before the song. A player who starts the song again gets no introduction, and then the name and rule are between the two highways for six seconds (three for the last boss, whose rounds are called one by one), unless they have lost to the boss before. They are also there while the song is paused. During the song nothing is drawn over the notes or above the highway, and there is as little to read as possible. A sound and a glow from behind the highway say that something happens: along both edges if it is about the notes, and behind the crowd meter or the Stage Power meter if it is about that. Orange is trouble and blue is good news. Only the bell also has words: the seconds left to use Stage Power are to the right of that meter, because the player has to act. And if there is something to count, such as a streak or the seconds of overtime, that is below the stars, with a bar. The numbers are a first guess, to be tuned on Hard by playing *(proposed)*.

### The battle

The boss plays the lead part too, on a second highway next to the player's, as a guest that the game plays for. There is one crowd for both, from 0 to 1, and it starts at 0.5. Each mistake moves it by 4 to 5 divided by the number of notes in the song, so a long song is as hard as a short one. Over 0.5 at the last note is a win, and at 0 the player has a last stand.

- How often the boss misses a note is 11.3 to 21.5 % on Hard, higher on Easy and Medium, and lower on Expert. On Easy and Medium some bosses also have a factor of their own, because the tricks are not equally hard there. The bosses whose trick costs crowd by itself make more mistakes than the others, and the last battle is the hardest on every difficulty. The more of the crowd the player has, the more a boss concentrates, down to half as many mistakes. At three quarters that is called out once. Over 0.6 their mistakes also move the crowd less and less, down to a twentieth, or to half while an attack of the player is on them. The player's always count in full. So a clear lead is held with attacks and not by itself. After each loss they make 12 % more on Hard and Expert, 24 % more on Medium and 30 % more on Easy, for up to six losses, so nobody is stuck at one for good. While the player's Stage Power is on, 20 to 36 points come on top (Expert to Easy).
- Each phrase the player finishes loads an attack, at most three, and never the same one twice in a row. Tilting the guitar or the Stage Power button sends one, the newest first: dead frets (4 s, every note is missed), a broken string (8 s, every note on that fret is missed, and 20 points more on the others) and Lefty Flip (6 s, 70 points more misses). An attack also starts Stage Power for as much as one phrase gives, even with less than half a meter, and leaves the rest of the meter for the others. A tilt is when the neck comes up from where the player usually holds it, not a fixed height (`TiltSwitch`). A request that comes a little early waits for up to a second (`PowerRequest`), so nobody has to ask twice. Outside of battles tilt works as in the game itself.
- In a simulation on Hard, someone who misses 5 % of the notes nearly always wins. Someone who misses 10 % and uses their attacks beats Keith more than nine times out of ten and the Headliner seven times out of ten, with the others in between. Without attacks Keith still loses nine times out of ten, but the last four bosses only three to six times out of ten. And someone who misses 5 % until the last 30 seconds, and then every fourth note, loses about half of the battles. The tests keep it near that.
- In the last 30 seconds mistakes count triple, also with overtime, and the boss attacks as soon as the call about that has been read and their trick leaves room for it (the Headliner does not, because that is when Silence comes). What the boss only misses because of an attack or the Stage Power of the player counts once, as always. Otherwise it would be best to save every attack for the end. In the simulation that now makes little difference against most bosses, and it is much worse against Lorraine and the Headliner.
- Those 30 seconds begin with two drums and a crowd that gets on its feet. While it is close, which is a crowd between 35 and 65 %, the clock and the place where both colours meet beat like a heart. In the last 10 seconds the clock always does, and the heart is heard too. It is never a beat to play to: it is low, soft at its edges, quieter than anything else in the mod, and each beat comes a little sooner than the one before, from 0.8 to 1.4 a second. All of it stays on the plate at the top, away from the notes (`LastSeconds`).
- When the crowd goes more than 0.03 over the middle to the other side, that is called out, at most every 8 seconds. The player's highway glows, the crowd cheers or boos, and the boss reacts.
- A last stand (`LastStand`) is the way back from nothing, in these battles and in those of the Guitar Hero III campaign. The attacks on the player are taken away and the boss sends none. 5, 6, 8 or 10 hits (Easy to Expert) bring them back with 25 % of the crowd, or 35 % of their own rock meter, and the boss waits three more seconds. Ten mistakes end it, and those in the first second do not count. It has no clock, because a part without notes would use it up. A light for each hit takes the place of the meter. After that, the next one has to be earned by getting back to half. There is none at Death Drain, nor after the last note.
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
| Speed Run | Every note is a tap, and notes move 35% faster on both lanes, up to a limit for players who already have them fast. The song itself does not speed up |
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

- Where that makes a boss of The Last Signal easier or harder, they miss more or fewer notes than usual, with numbers for each difficulty. We let the computer play 1,500 battles against each on every difficulty, and it wins about as often as usual, at most 4 in 100 battles more or less. It misses 20 notes in a hundred on Easy, 15 on Medium, and 10 on Hard and Expert. Kid Kickflip can be somewhat harder than usual for someone who misses more, and a little easier for someone who misses less. Without a whammy bar that works, Goldie is harder too, because dead frets take the place of the flipped highway. The last battle is the hardest on every difficulty here too.
- The bosses of Guitar Hero III have the same numbers as usual. In our simulation the winner depends on how many battle phrases the player finishes, and hardly on what the boss sends, so it cannot tell if they are as hard.
- How much harder all strums and notes in twos and threes are, or how much easier all taps are, is a guess, and has to be tuned by playing. The simulated player finds them as easy as other notes. It matters: on Hard, someone who misses two more notes in a hundred beats the Foreman or the Choirmaster far less often. So with the setting off these two may be easier than usual.

### With attacks that are off

Each attack has a switch in the options (`BossRules`). A boss never sends one that is off. If that leaves a boss of The Last Signal with none, they send the first that is still on of: broken string, amp overload, dead frets, lefty flip. If nothing is on, they only have their trick. The bosses of Guitar Hero III just win what is left. What the player sends stays the same, and it works from the next battle on.

### On stage

Each boss is a character that we made ourselves. They stand where the game puts the second guitarist, and take over that performer's bones, so they play and move like everyone else and come and go with them. Two out of three shots of the venue are of them. Each has a guitar of their own, such as a shovel or a coffin, which hangs on the instrument that the performer holds. Behind them stands what they have brought: Keith's front door, Kickflip's ramp, Lorraine's bar. That stays where it is, and is gone with the song. Without venues (a setting of the game) there is nobody on stage. If a boss does not fit after a game update, the game's own performer stands there, and the song goes on as usual. `tools/characters` has how they are made.

### Guitar battles

The rules and numbers are those of the boss battles in Guitar Hero III, as others have written them down from the game. Nothing of the game itself is in this project. The rivals are characters of our own, like the other bosses.

- The song is the career's own version, in which both guitarists have their own half. The boss plays the rhythm part on a second highway next to yours, with their own guitar track. They are a guest player that the game's own bot plays, and they leave before the results.
- Each highway has its own rock meter and attacks above it, and the time you have left to win is between them. A new attack flies up from the notes, and the one that is next is big and has its name. A bolt of lightning goes to whoever is attacked and knocks their highway aside, and a sign over it says what it is and what to do about it. What the player has to act on is on top and the biggest, and an attack that has not begun yet says that it is coming. Dead frets have a cross on them, and a broken string is dark and snapped. When a rock meter is nearly empty its panel is red, and the edges of the player's highway too. At Death Drain only that is left. Every attack has a picture and a sound of our own.
- The game's own panel at the top right is hidden, because its stars and score add up what both of you do. Its progress bar and clock go with it, and the time left to win takes their place. The score, streak and multiplier on both highways are hidden too. The results screen shows your own score, how many of the notes you came to you hit, and the stars of the battle or none if you lost.
- Both rock meters start in the middle. A hit fills yours, and a miss or a stray strum empties it. In the red all of that counts 35% more, and in the green 15% less. If the boss's is empty you win, and if yours is you have a last stand, see [above](#the-battle). On Easy and Medium nobody can lose in the first fifth or tenth of the time.
- The Stage Power phrases of both parts are battle phrases. Each one gives an attack, never the same twice in a row. Up to three can wait, and a fourth takes the place of the newest. Tilting the guitar or the Stage Power button sends off the newest one, and there is no Stage Power.
- The boss never misses unless they are under attack. Then each fret of a note can go wrong, so attacks do the most when the boss has many notes or chords to play. They send off an attack after 1.7 seconds, or at once if they have two.
- Double notes and difficulty up come in at the far end of the highway if the boss sends them, so the player can always read what they have to play. The boss does not have to read. So double notes of the player start 0.6 seconds after they are sent, also for the notes that can be seen already. The notes of another difficulty still come in at the far end, but they confuse the boss after 0.6 seconds.
- If both still stand near the end of the song, the boss wins with Death Drain. It cannot be stopped. If the song ends before that has emptied your rock meter, you have lost too.
- If you lose you get the game's own fail menu, 1.5 seconds later so that you see it happen. It starts on Restart Song, and says who won. A win ends the song after 0.8 seconds. Only after Hal Fyre the song jumps to its last 51 seconds, and you play those alone and cannot fail any more. The win counts before that, so leaving early loses nothing. A win gives 3 to 5 stars for how full your rock meter is.
- After four lost battles you may skip Jon Protello or Count Chopula, with green while you hold orange on the campaign page. Then the next tier and the encore are open, but the boss does not count as passed. You can beat them later. Hal Fyre cannot be skipped. The lost battles are counted for each difficulty, and only until the game closes.
- There is no battle in practice. If the boss is not on stage any more, the song goes on without the battle. If your guitar drops out, the boss leaves too, and the game closes the song as it always does. The log says why.

Who has an attack is for the usual setting, see [above](#with-the-notes-as-they-were-written).

| Attack | What it does | Until | Who has it |
|---|---|---|---|
| Amp overload | Each note goes away and comes back by itself, and the highway shakes | 7.5 seconds | All |
| Difficulty up | The notes are those of the next difficulty. There is none on Expert | 5 seconds | All |
| Double notes | Single notes become pairs and pairs become threes, by a fixed table, and all have to be strummed | 5 seconds | All |
| Whammy bar | All frets are dead | You push the whammy bar 2, 2, 3 or 3 times | All |
| Broken string | One fret is dead, or one more if you have one already | You tap it 3, 4, 5 or 6 times | Count Chopula and Hal Fyre |
| Lefty flip | The highway is turned around | 5 seconds | Hal Fyre |

Where there are four numbers, they are for Easy to Expert. The same attack again adds to the one that is on.

These things are not as in the original:

- Count Chopula's rock meter fills half as fast on Medium, Hard and Expert. We let the computer play the real songs 60 times by these rules. With the original's number, even a player who hits 98% of the notes lost two of three battles on Hard. With ours, one who hits 92% wins about half of them, about as many as against Jon Protello. That was before there was a last stand. Nobody has tuned this with a guitar yet.
- Difficulty up and double notes start with the first notes that cannot be seen yet. Stage Tour shows notes earlier than Guitar Hero III, so that takes about four seconds instead of two.
- You repair a broken string and dead frets with half as many taps and pushes. The original's 12 taps and 6 pushes on Expert felt too long to a player. The boss still needs all of them (6, 8, 10 or 12 taps, and 3, 4, 5 or 6 pushes), so your attacks do as much as before.
- Steal power is not here, because the original only has it when two players battle.

The bosses are characters of our own with joke names, not the real guitarists of the original: Jon Protello is a robot made of an amplifier and a television, Count Chopula a vampire, and Hal Fyre a manager from hell. 

If a battle breaks after a game update, the battles are off until the next start, and their songs can be played and passed like any other.

### Tweaks

Two small changes to Stage Tour itself work in every song and menu, not only in the careers. They only change what you see. Both can be turned off in the options.

- **No intro videos.** The game goes straight to its title screen.
- **Steady frets.** Stage Tour throws a fret up at each hit and strum, also while you hold it down, and its glow blinks ten times a second. Now a fret that is held stays down and lit until you let it go, and its sparks fly once for each press.

## The end of a song

After the player's last note, the notes, scores and menus go away and only the stage is left. Big words over a picture of the signal say how it went. They stay for four seconds, over the rest of the song if there is any, and wait if the player pauses. A boss gets a bigger show of six seconds, and has the last word in it. A boss says what is open now, and that the crowd wants an encore if there is one. The Headliner gets the whole screen for eight. Then come the game's results, and then the Stage Hero page with what the song opened. The words are our own, except that the Guitar Hero III career says "You rock!" and "Song failed" as the original did.

| Ending | Words |
|---|---|
| Passed | Loud and clear! |
| Passed without a miss | Not one note missed! |
| Passed with five stars | They want your autograph! |
| Passed with more stars than ever before | Better than last time! |
| Passed with one star or none | That was close. They loved it. |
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

The words land with a deep drum and a cymbal crash. A boss gets a second one, with a pick dragged up the strings before it. A lost signal dies away in static. The mod makes these sounds itself while the game starts, and also the bell, the whistle and the power cut of the bosses. The sounds of the story, the stars, the tips and the trophies have real recordings in them. The crowd of the venue cheers or boos with the game's own sounds, unless crowd sound is off in the game's settings, and every boss who is beaten also gets fireworks. All of it follows the game's volume.

Under the words the stars of the game land one by one, each with a small hit and the fifth with a big one, and after them the tips are counted with the sound of coins. A song without a miss gets a golden sign next to the stars, FULL COMBO, which lands after the last of them and turns them to gold. Gold stars mean a full combo and nothing else, also in the list: five stars with a miss are blue. All of it is there at least half a second before the moment begins to go, so it takes no longer than it would without (`EndSteps`). The other careers and all bosses keep their own words. When the song is over and the game waits for its results, green shows everything at once, and pressed again it goes on. While the song still plays, green belongs to the song. After a lost battle it does nothing for two seconds, because the player may still be busy with the notes.

A full combo is every note of the song, and no strum too many. A battle that was won before its last note has none, because nobody knows how the rest would have gone. The career saves it for each difficulty (`FullCombos`, next to the stars), and the list shows FC next to them, and the stars in gold, for good. A file from before this has none, because the mod did not keep it.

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

- A song pays for each new star, on each difficulty: one part for each of the first three, a bit more for the fourth and the most for the fifth. The pay follows the story: a garage has a few hundred dollars for a song, $500 for three stars and up to $1,000 for five, and each stage pays more, up to more than $15,000 in the last. No two crowds are alike: some songs bring up to a fifth more, always the same ones. An encore pays a quarter more, and a secret song a tenth. A boss pays $2,000 in the first stage and up to $40,000 in the last, once for all difficulties. All of it is in `Tips`.
- Money is counted in hundreds of dollars, also in `shop.json`. So a file from before the large amounts is still right: what cost $250 then was 250 of them. The first stages pay less than they did before 0.13.0. What a career was worth more by then is in `Kept`, and goes on top of what it is worth now. So everybody who played before has at least what they had, and their next song pays at once. What is in the jar is never saved. It is what the careers are worth, minus what was paid for what the player owns. So progress from before the update counts, nothing can be paid twice, and two files cannot disagree.
- If an update pays more, the player gets the rest by itself, once. `BossPay` in `shop.json` has a number for the pay when each career was last counted, and only serves to say that on the first page, once. A career that is counted for the first time gives no such gift, because all of it is new.
- `shop.json` also has the most that each career was ever worth. Without that, the money of a career would go when its file is deleted or damaged, when its songs are gone, or in the build without the Guitar Hero careers. A career that is begun again pays when it goes beyond that.
- A career that cannot be saved pays nothing for now. What was passed in it is forgotten after a restart, and the shop should not pay for something that the career will forget.
- The file has what was paid for each thing. If an update changes a price, that is for who does not have it yet. What this version of the mod does not know stays in the file, and still counts as paid.
- If the file and its backup cannot be read, the shop is closed and writes nothing until that is solved. The careers go on, and what they earn is counted later, because it follows from them.
- The first green on something for sale only asks, and for a moment after that green does nothing, so two quick taps buy nothing. Any other button means no.
- Buying something is a small moment: a stamp on the empty corner of its picture for two and a half seconds, what it cost rises from its row, the number of the tip jar gets larger and counts down to what is left, there is a sound for it, the window shows the new thing in Stage Power at once, and each thing has a line of its own (`SaleMoment`). Without pulses nothing moves there. The stamp and the number are just there. The sound also comes if the scenes of the story are quiet.
- The page of a career says once for each thing that there is enough in the jar for it. If there is enough for more than one, it only names the dearest. Other news goes first, and then this waits until the page opens again. `shop.json` has what was said, and what the player could already pay for when they were in the shop.
- Trophies are free. They are the player's from the first win on, also if the career is not there any more. A trophy of a boss in a career that is not there is not shown, unless the player has it.
- The first win over a boss has a page of its own (`TrophyPage`), after the scene and before the news: it goes dark, one light comes on after half a second, the living guitar turns in it, the name lands at 1.7 seconds, a joke comes at 2.6, and then the lane, the character and the money, one by one. All of it is there after less than six seconds. The first green shows the rest, the second puts the guitar on. Red leaves at any time.
- That page never comes more than once in a row. If the trophies of more than one boss are new, such as for players who beat them before there was a shop, one page sums them up, and green only goes on. It only comes on the page of a career, never in a setlist. If the player closes the page before its end, it comes again until the game is closed. The things are saved as theirs from the moment of the win, whatever happens to the page.
- The guitar on that page is the one from the shop (`GuitarStage`), or the painted one if that does not work. Without either there is only the light. If the page itself fails, the player goes on to the news as if they had seen it.
- Who has two things of a kind also has **Random** for it, as the first in the list. Every career song then has another one of theirs (`RandomPicks`): each comes once before one comes again, and never the same twice in a row. It changes when a song is started from the page, not when it is played again from the stage. `shop.json` has `random.lane` and so on for it, which an older version takes for a thing that the player does not own, so it shows the usual look. The window goes through what the player has.
- What the player buys is only a look, never an advantage. It is always the mod's own, never something that Stage Tour sells or keeps locked. Songs that are not part of a career keep the game's own looks.
- A window shows the selected look on a small highway with notes of all five colours, also if it is locked: wanting it is the point. The rest of the highway is what the player wears. Without a lane, notes or Stage Power of ours there are plain ones, because the game's own are not copied. The page does not say so, because that only raises questions.
- The picture is what the page is about, so it is as wide as the list, and the name is on it. The list has a small still of each thing, made from the same effects at its best moment, one in a frame. For a lane it is cut to what the lane is wanted for, such as the face or the bell, and its dark parts get more light. Kinds with only a few things have rows that are twice as high, with larger stills. They are made when the player comes to that kind (`LookStills`). They go when the shop closes. At the right of a row is what it is to the player: a price, a tick, a star for a trophy, or whom to beat, with a padlock over the still.
- That window is the real thing: the same effects as in a song, filmed by a camera of our own far below the menu (`LookStage`). `ShopSong` plays there by itself. A lane begins with a long streak and four seconds of Stage Power, because nobody waits for the best part on each row. Then it is played as usual, somebody misses a note, and the streak grows again. For a Stage Power the camera looks further up. Notes are small, so for them it goes down to the frets, and every two seconds one is hit in slow motion. The guitar of a boss turns there with everything that is alive on it (`GuitarStage`). All of it is made when the shop opens and goes when it closes.
- Looks without effects, and everything on a computer where the effects do not work, have a painted picture instead (`LookWindow`). The mod does that point by point on another thread, 30 times a second and only while the shop is open. A lane takes about a second to draw, and until it is there the window says that it is on its way. If a look fails there too, it has no picture and can still be bought.
- After the song, the stage counts how much it was, and says which trophy came with it. The news on the career page is long enough already, so the page only has the amount in its top line.

### Requests

The money above comes from new stars, so it runs out. A request always pays: the crowd asks for a song that the player has passed on this difficulty, and pays for it: a few hundred dollars in the first stage and up to about $10,000 in the last, and more for each star they ask for. It should not pay much more than a new song does, or nobody would need those.

- Each career has one request on each difficulty, once three of its normal songs are passed. It is never a boss, an encore or a secret song, and never the song that was just played. Songs in setlists have nothing to do with it.
- Two times out of three the crowd wants as many stars as the player's best, and else one more. If the best is five, it is five again or just any pass. A pass with fewer stars makes the wish one star smaller. Otherwise a player who always gets three stars would be stuck with the first wish for four. Nothing else changes a request, and there is no button for another one.
- The wishes are in `Careers/RequestWords.cs`. One does not come again within ten on the same difficulty, and two difficulties never have the same one at a time.
- The career file has them in `Requests`: how many were played, the song, the stars, and the numbers of the last ten wishes. It is not there until the first one, and files from before that get theirs when the player looks at the difficulty. A request that is not fair, or for a song that is gone, is replaced by another.
- The money of the requests is a source of its own in `shop.json` for each career, such as `career.requests`. Like the rest it only pays for what goes beyond the most that it ever was. There is one difference: a career that is begun again has forgotten how many there were, but the page promises money, so a request that was just played always pays.
- If the tip jar does not work or the career cannot be saved, the page does not show the request, because nobody would pay for it.
- The tag is dark on white. All other colours on the page are those of the frets or of the page itself.

What one time through The Last Signal pays, with 95 songs and 7 bosses, on one difficulty and without requests:

| 3 stars | 4 stars | 5 stars |
| --- | --- | --- |
| $510,200 | $666,400 | $848,800 |

The cheapest things, Main street and Hot streak, cost $4,000 each, which is about eight songs in the first stage with three stars: a first evening. Coin-op and Worn picks are within reach in the second stage, and then there is something new to buy every few evenings, for $40,000 to $125,000. Dead channel, The Signal and Bottled lightning cost $170,000 each, because those are what players want most, and Blue static fire and The deep are a little dearer. **Event horizon** for $540,000 is dear on purpose. It takes a little more than what The Last Signal pays once with three stars on one difficulty. Everything together costs $2,320,000, four and a half times as much. Other difficulties, careers and stars pay for the rest, or requests.

## Achievements

Stage Hero has achievements of its own, on a page of their own. They have nothing to do with Steam or with Stage Tour, and nothing is sent anywhere.

- There are 28 for everybody (`AchievementList`), and 56 more in the version for the player's own songs (`GhAchievements`): 5 for the first Guitar Hero, 27 for the second and 24 for the third. Each game's are only there with its career.
- Guitar Hero II and III had achievements on the Xbox 360. Those for one player that make sense here have the same names and goals. Left out are those for two players, online games, the shops, songs outside the career, and 750,000 points in one song, which is more than any song of the career is worth. Awards that were called after a real person have names of our own, and the first game had none, so its five are ours. Goals in points can stay as they are, because Stage Tour counts points as Guitar Hero did: 50 for a note, up to four times that, and double with Star Power.
- In the old games each difficulty was for itself. Here a harder career is worth the easier ones too.
- Most are worked out from the saved careers and the shop (`PlayerRecord`). So what was played before this update counts, and the page can say how far the player is. Others can only be seen when they happen, such as a song without a miss (`Feat`), or 500 notes in a row in a song of one game (`Achievement.When`). Three are about more than one song and nothing else remembers them, so `Counters` counts notes, points and failed songs from this version on.
- An achievement that the player has once is theirs for good, also if a career is begun again. `achievements.json` in the saves folder has which ones and what was counted, with a backup next to it.
- A new one has a small message at the top of the screen (`AchievementToasts`, `ToastView`), over the stage, the results or a page. It waits for the stars and the tips, and never comes during the notes, on a loading screen or over a scene of the story. They come one after another for three to five seconds each, and the third sums up the rest if there are more than three. It takes no button. What a failed song brought waits for the menu, because on stage there is a bigger problem. The first time that there are achievements at all, one line on the page says how many the player has from before.
- If something about them fails, their page is off until the game is restarted. The careers never depend on them.

## Cheats

The options have a tab with the cheats that Guitar Hero III players know. They are for career songs only (`Cheats`, `CheatsInSong`), and setlists never have them, because those count in Stage Tour.

- **Hyperspeed**, **Precision Mode**, **Performance Mode** and **Air Guitar** make a song harder or only change what is seen, so it counts. **Easy Expert** makes it easier, so it does not count, and the player reads that before and after the song.
- Precision Mode and Easy Expert use the game's own scale for the time in which a note can be hit: half, and one and a half times as long. If both are on, Precision Mode wins.
- Performance Mode takes the notes and scores away as the end of a song does, and gives them back in a pause. It leaves songs with a boss alone, whose tricks have to be seen.
- **No Fail** is Stage Tour's own switch, for the whole game. The game marks a song as failed also when No Fail keeps it going, so such a song does not count in a career (read in the code). The page says once when it is on.
- The game's fail menu comes up while the player is still strumming, and has that switch two strums down. In the first second and a half it does not react to a press, so nobody turns it on without seeing it. That is for every song.
- Large gems are not there: the game draws all notes at once, in one size.

## Looks

Our own looks for the highway, for the notes, for Stage Power and for the fire of a long streak. They change what a song looks like, and never how it plays. The player can wear one of each kind. Bosses can have a lane of their own, which the player gets as a trophy for beating them. The list is in `LookCatalogue`. A look that is not ready yet cannot be seen or won. The player buys and chooses them in [the shop](#the-tip-jar-and-the-shop).

For who finds a living lane too busy there is `LaneBrightness`, from 100 down to 20 percent of how bright it looks, which is less of the light than that (`LaneDarkness`). It is the last step of every lane (`Lane` in `Stage.hlsl`), so notes, hits, Stage Power and fire stay as bright as they are. The shop shows the lanes as they were made.

| Ready | Kind | What it is |
|---|---|---|
| Main street | Lane, alive | The band's own town in the rain, upside down in the puddles. Every hit sends warm light through the windows, a long streak wakes the whole street, and in Stage Power there are gold and white fireworks. It was the garage floor once, so its Id is still `lane.garage` |
| Dead channel | Lane, alive | A screen with nothing on but snow, and a crowd that stands behind the glass with its back to the player. The longer the streak, the more of them have turned round. Behind them a face comes nearer, whose eyes follow the hits, and in Stage Power it is right behind the glass and screams, with both hands flat against it. Its Id is `lane.static` |
| Dive bar | Lane, alive | The Cinder Tap, seen through its counter: a river of beer between shelves of bottles, small neon signs, and a jukebox at the end. Every hit lights two of the bottles from within. In Stage Power the brass bell of Loud Lorraine swings through it |
| Building site | Lane, alive | A tower in a town at night, that the player builds. For every ten notes in a row the crane sets down another floor, with the crew on top of it, and its windows light up. For eighty it gets a yellow helmet. Every hit is a spark of welding. In Stage Power light runs up the tower, the crew cheers and it rains sparks down both sides. A trophy of the Foreman |
| Stained glass | Lane, alive | A cathedral from within. Every hit lights panes in the windows along the nave, their light falls on the floor, and a streak lights the rose window at the end from its middle outwards, all of it for fifty notes. In Stage Power it comes near and shines. A trophy of the Choirmaster |
| Goldie's vault | Lane, alive | A sea of molten gold between walls of safes. A golden record rises over it like the sun as the streak grows, safes open for 25 and for 50 notes in a row, hits throw up coins, and in Stage Power all safes open and it rains money. A trophy of Goldie |
| The deep | Lane, alive | A lane over the sea, with a huge spotted animal that lights up with the hits. In Stage Power it opens one eye, as wide as the lane |
| Event horizon | Lane, alive | A lane over a black hole that bends the light, so that the stars behind it become rings. The notes that were hit fall into it, and a long streak makes its ring wider and brighter. No light of Stage Power reaches the hole |
| Vinyl | Notes, alive | Black records with a label and an edge in the colour of the fret. They spin below two still wedges of light, and a line of sound follows them. Every hit jumps on a meter with bars, whose tops hang in the air for a moment |
| Worn picks | Notes, alive | Picks of old pearl that point to the player. Bands of light wander across them as they come closer, and their edges are worn white. The string that they lie on swings behind them, and every hit plucks it, so that it rings for half a second |
| Bottled lightning | Notes, alive | Small round bottles with a cork and lightning in them, which break when they are hit. They are a little higher than other notes, and as wide |
| The Signal | Stage Power, alive | Your sound runs up both sides of the lane as bars of light, to a radio tower that stands over the far end. It lights up from the ground, and then it answers with waves, one for every second beat |
| Blue static fire | Stage Power, alive | A wave runs up the lane under an arch of lightning, and leaves walls of blue fire along both sides. More arches follow on the beat. The game's own flames are hidden for as long as the highway has it |
| Feedback | Stage Power, alive | Three stacks of amplifiers jump up at the far end. Their speakers pump, their tubes get hotter, and the howl swings along both sides of the lane like a string |
| Hot streak | Fire, alive | The plain one, and the cheapest. Fine flames that go from orange to red to blue |
| Coin-op | Fire, alive | Hundreds of small pixels on one raster, as in an old arcade, with a coin now and then. The skin is made of pixels too. Orange, pink, light blue |
| Cold hands | Fire, alive | The skin freezes over, needles of ice grow out of the fingers and break off, and snowflakes and cold mist sink down. Pale blue, green-blue, violet |
| Ghost light | Fire, alive | The hand is mist with threads of light in it. Long wisps curl away from the fingers, and small skulls rise and open their mouths. Green, violet, pale blue |
| Firebird | Fire, alive | Two wings of burning feathers grow out of the hand, get larger with the streak and beat at every hit. Loose feathers and fine flames rise. Gold, red, and then pink and white |


- They are only in the songs of our careers. Setlists, quickplay and online rooms keep the game's own look, because scores are compared there. Nothing goes into the player's profile or the game's saves.
- The game has no looks like these, so none of ours can stand in for something it sells. All pictures are drawn by our own code from nothing, while the song loads (`LaneArt`). There are no picture files.
- Notes come first. On a screen the cap of a note is about 200 of 255 bright and its colour about as strong, and the game's own floor is about 35. Our lanes are at most 65 on average, and 122 in any shape as big as a part of a note. A lane can have colours, but no piece of it as big as a note comes near the colour of one. Nothing across it looks like a beat, and its edges are not lighter than the rest, because light there means something in a battle. The tests check this for every lane.
- A shop can show a small picture of a lane with `LaneArt.DrawSmall`, which is quicker than the real one.
- Our notes keep everything that the player reads (`NoteArt`): the five colours are as strong as the game's own and at least as far from each other, a strum has a grey cap in a black ring, a note without a strum a white cap and a white line around its body, and a tap a dark cap in a white ring. In Stage Power they glow orange. What a set is made of stays what it is for all three: the bottles are always dark glass, and a tap has white lightning, white edges and a white cork with a dark middle. At least half of what is seen of a record is black, also in Stage Power, and only its label turns white for a tap. The middle of the cap is where the note is hit, also on the picks, whose points are nearer to the player. Open notes, missed notes, held notes, and the ring around notes of a Stage Power phrase are the game's own. Only the player has them, never a boss. If they do not fit after a game update, the player has the game's own notes and keeps their lane.
- Looks for Stage Power are light that lies over the floor and under the notes, on any lane, also the game's own (`PowerArt`, `LaneLight`). They are drawn by our own code on another thread, a small picture for every frame. If the game does not let us do that, the lane only gets a blue light that swells and fades.
- They pulse on every beat, every second one or every fourth, so that there are never more than three in two seconds. The rule for web pages, at most three flashes in a second, is never broken. Our own aim is stricter: at most two, and a change half as big counts too. The tests check that for places all over the lane, at many speeds and also at the start. Between those places, one or two in a thousand have a third small one at some speeds. Nothing gets near white. With `PulsingLane` set to `false` nothing moves or pulses. Notes and frets have the colours that the game gives them then.
- Looks that are alive are effects for the graphics card (`tools/effects`). `StageMood` knows where the song is, the streak, Stage Power and the last eight hits, and `StageShow` tells the effects once a frame. That takes 0.03 to 0.07 ms and leaves almost no garbage. On a fast graphics card a lane takes 0.1 ms in 1920 x 1080, and Stage Power and the hits together 0.02 to 0.06 ms. A graphics card with less than 2.5 GB of memory, and one on which the game stays under 48 frames a second for three seconds, gets a simpler way: fewer layers, less fine noise and half the steps around the black hole. `Effects` under `Looks` in the settings can be `Auto`, `Full` or `Simple`. Where the effects do not work, the older picture of the look is there instead, or the game's own look.
- They keep the same rules: calm where notes travel, no colours of frets in the middle, and at most two pulses a second. With `PulsingLane` set to `false` there are no pulses, no wave and no arches, and everything moves at half speed.
- A fret shows only its last hit, small enough not to reach the next fret, so that the row of frets stays the clearest thing in fast parts.
- The fire starts at 25 notes in a row, and changes its colour at 60 and at 120 (`StreakFire`). A miss puts it out in a third of a second. It burns in two places with the same effect: at the frets that the player holds, and on the fingers of their character on stage. On stage the hand on the neck burns from the start, and the other one joins it in the last colour. In the shop the window shows the hand of the player's own character from near (`HandStage`), and the highway in a corner.
- At the frets it lies under the notes, its upper half lets the notes through, and no flame reaches the next fret. It is low, no higher than about the next note, and only goes up a bit at a hit, because the player looks there. It takes a second and a half to come and two seconds to turn into the next colour. Only the fret whose note brought the new colour lights up for it, and never all five. With `PulsingLane` set to `false` a hit does not make it flare up. Otherwise each hit does that at its own fret, which is small, like the game's own flames. The hands on stage throw light on a large part of the picture, so they flare up less than twice a second, however fast the notes come.
- A fire is a swarm of some hundred small pieces, each with a short life (`Fire.hlsl`). On stage each of them begins somewhere on the skin of a finger, at the place where that finger was at that moment (`HandFire` writes down the last second), so the fire leans back when a hand moves. It only does that a little: flames that stay where they began soon hang in the air. The skin itself glows too, with cracks, frost or feathers that stick to it (`Skin.hlsl`). Nothing may look like a card that is held in front of the hand. Each burning hand also has a light, which falls on the guitar and on who plays it. From far away the pieces are larger, or nobody would see them. They take part in the pass in which Stage Tour's camera asks how far away everything is, or they would be as blurred as the wall behind them. This works for bosses that the player picked as well. If it does not fit after a game update, only the frets burn.
- Nobody has a fire until they buy one in the shop. One thing in the shop is for both the hands and the frets, and taking it off puts both out.
- Bosses always play on the picture of a lane (`LaneArt`), so the lanes of the Foreman, the Choirmaster and Goldie have both: the picture for them, the world below for the player who won it.
- If a lane does not fit after a game update, that highway has the game's own look in that song, and the others keep theirs. The log says so, and the song goes on.
- The pulse is made with the game's own colour for the lane, or with brighter pictures if a version of the game does not have that. To try the second way, start the game with the environment variable `STAGEHERO_PULSE_BY` set to `Picture`, or to `Both` for turns.

### Guitars

The guitars of the bosses are trophies too: free once the player has beaten them, and then the player's own character can have them in the songs of our careers. None of them is for sale.

- Every figure holds its guitar with the bone that the game's instrument is, so the guitar comes off without a part of the boss (`GuitarShape`). It hangs on the player's usual instrument, which is hidden.
- The game knows for each of its instruments and each size of body how it hangs and where the left hand goes. `GuitarFit` says for each of ours which one it is held like. So the hands are the same whatever guitar the player has in Stage Tour.
- The character page has a guitar for each career, and the shop has one for all of them. The one from the shop is played, and what was picked on that page stays saved under it. Both pages say so in the line below, the character page shows the one from the shop with the pick under it, and the first page names the guitar. Someone who plays as a boss keeps the guitar of that boss.
- They are alive (`LivingGuitar`): light and small things on top of the guitar that the game lights, on the same shape and in the air around it. Notes that are hit run along their strings. Keith's has a meter that shows how loud it is, and the rings from the ear cups go further when it is louder. The deck has a striped sun over a road of light on its front, a game on the screen below it, and its wheels turn and leave lines of light. In the varnish of the blue one is water in which every hit is a drop, with fireflies above. The front half of the shovel glows, and every hit strikes sparks from it. The harp has strings of light and a soft light behind its frame, the star is cut like a stone, with light and dark faces and small rainbows where they meet, and glints, and the dish sends rings. The prototype was left switched on: its lamps and its needle follow the hits, and now and then it throws sparks. Something looks out of the coffin, and once every eight seconds it stares. The coals breathe. The bosses on stage have the same, and so does a player who plays as one. Their light follows the notes that the player hits, because the game does not say what a boss hits. If this fails, the guitar is as plain as before.
- In the window of the shop the guitar turns around its neck. Where the effects do not work, that is painted by the mod from the same model and pictures (`GuitarFrame`), on the other thread like the lanes, 20 times a second. That takes about a third of one core, and 17 MB that all guitars share. When the shop closes, that memory can be used again for other things. It starts with the front each time that it is selected, and the back passes quickly. The deck starts with its back, because its game is there.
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
- At the end the page adds up the stars and names the best song: the one with the most stars, and of those the one with the most notes hit. The mod only reads this from the results. If it cannot, or if there is more than one player, the page says how many songs were played.
- They are saved in `setlists.json` in the same careful way as the careers. Songs that are not in the game now stay in the file and are skipped. They do not count towards the 30, and go when the player takes out the last song that is there.
- One player on lead guitar, like the careers. The game could do it for more, so that can come later *(proposed)*.

## News about versions

The first page says when there is a newer version, and a small page has the places to get it. The mod never downloads or replaces anything itself.

- GitHub's address for the latest release is asked at most once a day, on another thread, once the player is in the menus. A song stops it. The time is saved before the question, so a crash or a missing answer does not lead to a second one, and if it cannot be saved nothing is asked.
- GitHub leaves drafts and pre-releases out of that address. So players hear about a version when its release is marked as the latest, which is best done when all stores have it.
- The question has only the name `StageHero` in it, which GitHub needs. There are no cookies, and it never goes on to another address. The answer has five seconds and 256 KB. Only `tag_name` is read, and only if it is three plain numbers, which are compared as numbers. No other text and no link from the answer is ever shown or opened (`GitHubRelease`, `ReleaseVersion`).
- The three pages are fixed in the code (`UpdateLinks`). The one on Thunderstore fits the build that the player has.
- The line is only there when the first page has no other message, and orange only works while the line is there. Once the page was opened, it is quiet until the next start.
- The player can also dismiss that one version, which is saved in `updates.json` next to the careers, or switch it off for good, which sets `Check` under `[Updates]` to `false`. Then nothing is asked at all.
- If it fails, the player hears nothing. There is one debug line in the log, which names no server and no folder.

## The look

- The pages follow Stage Tour: its fonts, button pictures and colours, read from the running game and never copied into the repo. Menus may borrow the feel of Guitar Hero, but not its artwork.
- Behind them are paintings of our own: one for each campaign behind its songs, and one for all other pages. Each has a depth and a mask of what glows, so the mod can show it with a slow camera, lamps that flicker, haze and dust. What is near is a layer of its own with soft edges, and moves over a painting of what is behind it. `tools/pictures` says how to make one. They are on a layer of their own, because a page is only drawn again when something changes. Only the one that is on the screen is in memory, and it is loaded on another thread. They are darker and softer behind the lists. Words outside of the boxes have a dark ground of their own, so the rest of the painting stays bright: white words keep at least 4.5 to 1 on it, and big titles 3 to 1, even if the painting were white. If a painting is not there or its effect does not work, that page has the game's own moving background.
- When a page opens, its painting is there alone for 0.7 seconds and then the title and the lists glide in. The page works from the first moment, and any button brings them at once. After 12 seconds without a button the lists step back until only the painting is there, and the next button brings them back and does its normal job. Not while a message is up, and not on the pages for characters and the shop, which have something else to look at. Between pages with the same painting there is no wait. None of this without a painting, or with `MovingPictures` or `ListsStepBack` off (`PageMotion`).
- Our own part is the signal: a waveform from blue to orange, next to the title of a page, in the main menu and at the end of a song. A page whose painting has it does not get a second one.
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
| Use the menu background | `RenderMenuBackgroundCustomRenderer.RenderTarget` (works in the game). Only for a page without a painting |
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
| Keep the band from jumping | In a shot that lasts longer than a move, the move starts again, and the performer is back where it began. `BandMoves` calls `PlayRandomBodyAnimMatchingMood` 0.6 seconds before that, and makes the `CrossFade` in it a blend. For some moves the game also shifts a part of the body at once (`IKAnimator.ApplyAnimationIK`), so that shift is spread over the blend. Only in career songs, and only from a move of the game's own lists (works in the game) |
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
| Set hands on fire | The finger bones of a performer with a guitar are called `ThumbFinger2_L`, `ThumbFinger3_L` and so on, also for our own bosses. A second skin on the same bones can glow. To be as sharp as the performer, a fire also needs a pass `DepthNormalsOnly` (works in the game) |
| See which frets are held | `Highway.FretArray._pressedMask`, with green as 2, red as 4 and so on (works in the game) |
| Read the guitar | `PlasticBand.Devices.FiveFretGuitar` (works in the game) |
| Notice a song starting | Scene 2, `Gameplay`, is loaded (works in the game). Scene 1 is `Menu`, 3 is `Results` |
