# The sounds of the story

What you hear in the scenes of The Last Signal, and when something is won, is put together by the recipes in `story.py`. They cut small pieces out of real recordings, change how fast and how bright they are, add strings, drums, bells and voices that are worked out, and put all of it in one room. The finished sounds are in `src/StageHero/Audio/Story`, so you need this only to change one.

## Make them

You need `ffmpeg`, and Python with `numpy` and `scipy`. Put the recordings of the list below in one folder, with `_` for each space in a name. Then:

```
python tools/sounds/make.py <folder with the recordings> src/StageHero/Audio/Story
python tools/sounds/make.py <folder with the recordings> src/StageHero/Audio/Story Mower Coins
```

- `kit.py`: the tools, such as filters, rooms, strings, and a meter for how loud something is.
- `story.py`: one recipe for each sound. The names are those of `StoryEffect.cs`.
- `make.py`: writes the .ogg files.

## Rules

- A sound that happens is at most 3 dB over the song, which was taken to be at -20 LUFS. Most are at -21 LUFS, in their loudest 0.4 seconds. The stars and the tips come while a song ends, so they are about 3 dB louder. A place is at -37 to -39 LUFS, and the small tap of a line at -35.
- The song leads. Nothing in a sound may be a melody that goes against it.
- A place lasts 13 seconds, and nobody may hear where it starts again. So change such a sound with `turning`, which lets the filters go round.
- All of them together stay under 1.5 MB. A test looks at that.
- Only recordings that are in the public domain or CC0, without words, music or a jingle. Write them down here.

## Where the recordings are from

All are from Wikimedia Commons, and each page was read for its licence. The table has the names of the templates there:

- **PD-pdsounds.org** and **PD-author**: from the PDSounds collection. Somebody else moved them to Commons, but whoever put a recording into that collection agreed to give it to the public domain, and the page names them.
- **self, cc-zero**: the author put it on Commons, under CC0.
- **cc-zero**: the author released it elsewhere under CC0, and the page links to that.

So they need no credit. But thank you to everybody who made them.

What is free is the recording, and not what others say or play in it. So the parts with people in them were checked for words that can be understood and for music, by programs that recognise both. Do that again for each new part.

| Recording | By | Templates on its page | Used in |
|---|---|---|---|
| [277021 sandermotions applause-2.wav](https://commons.wikimedia.org/wiki/File:277021_sandermotions_applause-2.wav) | Sandermotions | cc-zero | SmallCheer, Applause |
| [Aggressive electric buzzing.ogg](https://commons.wikimedia.org/wiki/File:Aggressive_electric_buzzing.ogg) | stephan | PD-pdsounds.org, PD-author | Bar, Billboard |
| [Applause ii.ogg](https://commons.wikimedia.org/wiki/File:Applause_ii.ogg) | thore | PD-pdsounds.org, PD-author | CrowdRises |
| [Bag of coins.ogg](https://commons.wikimedia.org/wiki/File:Bag_of_coins.ogg) | cori | PD-pdsounds.org, PD-author | Coins, Till, Count, Sold |
| [Boat by a wharf 2.ogg](https://commons.wikimedia.org/wiki/File:Boat_by_a_wharf_2.ogg) | ezwa | PD-pdsounds.org, PD-author | Docks |
| [Bus drive ambience with talk.ogg](https://commons.wikimedia.org/wiki/File:Bus_drive_ambience_with_talk.ogg) | qubodup | PD-pdsounds.org, PD-author | Bus |
| [Chopping leeks.ogg](https://commons.wikimedia.org/wiki/File:Chopping_leeks.ogg) | hugh | PD-pdsounds.org, PD-author | Onions |
| [Churchbells.ogg](https://commons.wikimedia.org/wiki/File:Churchbells.ogg) | Natalie | PD-pdsounds.org, PD-author | Cathedral |
| [Clickick switch.ogg](https://commons.wikimedia.org/wiki/File:Clickick_switch.ogg) | stephan | PD-pdsounds.org, PD-author | Plug, Telephone |
| [Closing an old door.ogg](https://commons.wikimedia.org/wiki/File:Closing_an_old_door.ogg) | ezwa | PD-pdsounds.org, PD-author | SmallCheer |
| [Coin dropped on wooden floor.ogg](https://commons.wikimedia.org/wiki/File:Coin_dropped_on_wooden_floor.ogg) | ezwa | PD-pdsounds.org, PD-author | Coins |
| [Coins dropped in metallic moneybox.ogg](https://commons.wikimedia.org/wiki/File:Coins_dropped_in_metallic_moneybox.ogg) | ezwa | PD-pdsounds.org, PD-author | Count, Star, LastStar, Tips, CoinCount |
| [Coins dropped on wooden floor.ogg](https://commons.wikimedia.org/wiki/File:Coins_dropped_on_wooden_floor.ogg) | ezwa | PD-pdsounds.org, PD-author | Coins |
| [Country night noise.ogg](https://commons.wikimedia.org/wiki/File:Country_night_noise.ogg) | hc | PD-pdsounds.org, PD-author | Skatepark, Everywhere |
| [Cruise ship Albatros ship horn.ogg](https://commons.wikimedia.org/wiki/File:Cruise_ship_Albatros_ship_horn.ogg) | Tvabutzku1234 | self, cc-zero | ShipHorns |
| [Cymbal sounds.ogg](https://commons.wikimedia.org/wiki/File:Cymbal_sounds.ogg) | aradlaw | PD-pdsounds.org, PD-author | LastChord, Title, Next, LastStar, Trophy |
| [Dipswitch on off.ogg](https://commons.wikimedia.org/wiki/File:Dipswitch_on_off.ogg) | stephan | PD-pdsounds.org, PD-author | Switch, Indicator, Radio, Billboard |
| [Eating potato snacks.ogg](https://commons.wikimedia.org/wiki/File:Eating_potato_snacks.ogg) | russiandoll | PD-pdsounds.org, PD-author | Nachos |
| [Festival concert people crowd.ogg](https://commons.wikimedia.org/wiki/File:Festival_concert_people_crowd.ogg) | stephan | PD-pdsounds.org, PD-author | Skatepark, Festival, CrowdRises |
| [Fireworks end of act applause.ogg](https://commons.wikimedia.org/wiki/File:Fireworks_end_of_act_applause.ogg) | stephan | PD-pdsounds.org, PD-author | Festival, Ovation, SmallCheer, CrowdRises, Applause |
| [Four sighs.ogg](https://commons.wikimedia.org/wiki/File:Four_sighs.ogg) | ezwa | PD-pdsounds.org, PD-author | Sniff |
| [Gong or bell vibrant.ogg](https://commons.wikimedia.org/wiki/File:Gong_or_bell_vibrant.ogg) | stephan | PD-pdsounds.org, PD-author | Cathedral, Arrival |
| [Gull 1.ogg](https://commons.wikimedia.org/wiki/File:Gull_1.ogg) | avphillips | PD-pdsounds.org, PD-author | Docks |
| [Gulls above the street at dawn.ogg](https://commons.wikimedia.org/wiki/File:Gulls_above_the_street_at_dawn.ogg) | earthcalling | PD-pdsounds.org, PD-author | Docks |
| [Gutter.ogg](https://commons.wikimedia.org/wiki/File:Gutter.ogg) | aldor | PD-pdsounds.org, PD-author | Garage |
| [Hardcover books dropped.ogg](https://commons.wikimedia.org/wiki/File:Hardcover_books_dropped.ogg) | stilgar | PD-pdsounds.org, PD-author | Skateboard, Container, Stamp, Sold |
| [Helicopter over a lake.ogg](https://commons.wikimedia.org/wiki/File:Helicopter_over_a_lake.ogg) | ezwa | PD-pdsounds.org, PD-author | Helicopter |
| [Hitting wooden pole.ogg](https://commons.wikimedia.org/wiki/File:Hitting_wooden_pole.ogg) | stephan | PD-pdsounds.org, PD-author | Skatepark, Cathedral, Switch, Knock, Frame, Skateboard, Indicator, Coins, Onions, HardHat, Telephone, Stamp, Line, Sold |
| [Knocking on wood or door.ogg](https://commons.wikimedia.org/wiki/File:Knocking_on_wood_or_door.ogg) | stephan | PD-pdsounds.org, PD-author | Knock |
| [Lawnmover diesel.ogg](https://commons.wikimedia.org/wiki/File:Lawnmover_diesel.ogg) | stephan | PD-pdsounds.org, PD-author | Mower |
| [Metal cabinet door jarring.ogg](https://commons.wikimedia.org/wiki/File:Metal_cabinet_door_jarring.ogg) | stephan | PD-pdsounds.org, PD-author | Container, Billboard, Till, Sold |
| [Metal drop thump.ogg](https://commons.wikimedia.org/wiki/File:Metal_drop_thump.ogg) | stephan | PD-pdsounds.org, PD-author | Van |
| [Metal pot and lid percu.ogg](https://commons.wikimedia.org/wiki/File:Metal_pot_and_lid_percu.ogg) | stilgar | PD-pdsounds.org, PD-author | Hammers |
| [Old school bell 4.ogg](https://commons.wikimedia.org/wiki/File:Old_school_bell_4.ogg) | ezwa | PD-pdsounds.org, PD-author | HandBell |
| [Open metallic door.ogg](https://commons.wikimedia.org/wiki/File:Open_metallic_door.ogg) | hc | PD-pdsounds.org, PD-author | Bus, Container |
| [Plattenknistern record.ogg](https://commons.wikimedia.org/wiki/File:Plattenknistern_record.ogg) | bernhardleimbrock | PD-pdsounds.org, PD-author | Plug, Silence |
| [Radio short wave frequency.ogg](https://commons.wikimedia.org/wiki/File:Radio_short_wave_frequency.ogg) | stephan | PD-pdsounds.org, PD-author | Radio, StaticTune, Reply, Silence |
| [Rain on a veranda and t.ogg](https://commons.wikimedia.org/wiki/File:Rain_on_a_veranda_and_t.ogg) | ezwa | PD-pdsounds.org, PD-author | Garage |
| [Restaurant ambience.ogg](https://commons.wikimedia.org/wiki/File:Restaurant_ambience.ogg) | stephan | PD-pdsounds.org, PD-author | Bar, Radio |
| [Retractable pen clickin.ogg](https://commons.wikimedia.org/wiki/File:Retractable_pen_clickin.ogg) | stilgar | PD-pdsounds.org, PD-author | Pen |
| [Rolling toy rattle on floor.ogg](https://commons.wikimedia.org/wiki/File:Rolling_toy_rattle_on_floor.ogg) | stephan | PD-pdsounds.org, PD-author | Skateboard |
| [Rubber squeaking.ogg](https://commons.wikimedia.org/wiki/File:Rubber_squeaking.ogg) | stephan | PD-pdsounds.org, PD-author | Tyres |
| [Rusty metal door clasp.ogg](https://commons.wikimedia.org/wiki/File:Rusty_metal_door_clasp.ogg) | stephan | PD-pdsounds.org, PD-author | Container, Till, Stamp, Sold |
| [Scirocco r 0.ogg](https://commons.wikimedia.org/wiki/File:Scirocco_r_0.ogg) | myvolkswagen | PD-pdsounds.org, PD-author | Bar, Van, Tyres |
| [Shaking coins in palm.ogg](https://commons.wikimedia.org/wiki/File:Shaking_coins_in_palm.ogg) | ezwa | PD-pdsounds.org, PD-author | Tips, CoinCount |
| [Shrieking squeaking.ogg](https://commons.wikimedia.org/wiki/File:Shrieking_squeaking.ogg) | stephan | PD-pdsounds.org, PD-author | ChoirAndBrakes |
| [Sound Effects - Applause after a concert.ogg](https://commons.wikimedia.org/wiki/File:Sound_Effects_-_Applause_after_a_concert.ogg) | Amada44 | self, cc-zero | Ovation, CrowdRises, Applause |
| [Steam engine.ogg](https://commons.wikimedia.org/wiki/File:Steam_engine.ogg) | aradlaw | PD-pdsounds.org, PD-author | Chimney |
| [Striking a bell 15cm large.ogg](https://commons.wikimedia.org/wiki/File:Striking_a_bell_15cm_large.ogg) | stephan | PD-pdsounds.org, PD-author | Docks, HandBell, Telephone, Till, Star, LastStar, Trophy, Sold |
| [Ting.ogg](https://commons.wikimedia.org/wiki/File:Ting.ogg) | thore | PD-pdsounds.org, PD-author | Frame |
| [Tools Ratchet.ogg](https://commons.wikimedia.org/wiki/File:Tools_Ratchet.ogg) | CapsLok | cc-zero | Hammers |
| [Water over rocks as tide recedes.ogg](https://commons.wikimedia.org/wiki/File:Water_over_rocks_as_tide_recedes.ogg) | earthcalling | PD-pdsounds.org, PD-author | Docks |
| [Wooden desk drawer.ogg](https://commons.wikimedia.org/wiki/File:Wooden_desk_drawer.ogg) | hugh | PD-pdsounds.org, PD-author | Till, Sold |
| [Zzrrrp sizzle.ogg](https://commons.wikimedia.org/wiki/File:Zzrrrp_sizzle.ogg) | stephan | PD-pdsounds.org, PD-author | Spark |
