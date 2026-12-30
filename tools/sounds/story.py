"""The recipe of each sound: which recordings, what is worked out, where it is and how loud. The names are those in StoryEffect.cs."""
import numpy as np

from kit import *

PLACE = 13.0  # seconds until the sound of a place starts again

# The three beats that the hum finds, that the static plays, and that the answer from space has: long, short short, long.
MOTIF = ((0.0, 0.42), (0.52, 0.16), (0.78, 0.16), (1.04, 0.62))


# What several of them need

def hum(length, seed=0, buzz=0.35, loops=False):
    """An old amplifier with nothing to do: the mains, their overtones, and a rectifier that buzzes a little differently each moment."""
    time = times(length)
    base = 60 if not loops else round(60 * length) / length
    result = sum(volume * np.sin(2 * np.pi * base * part * time + part * part) for part, volume in ((1, 1), (2, 0.8), (3, 0.36), (4, 0.3), (5, 0.12), (6, 0.17), (8, 0.1), (10, 0.06), (12, 0.05), (14, 0.03), (18, 0.02)))
    spikes = np.clip(np.sin(2 * np.pi * 2 * base * time) - 0.86, 0, 1) * 7
    return result * 0.4 + buzz * band(spikes * (1 + noise(length, seed)), 700, 5200) * slowly(length, seed, 1, 0.12, 2, loops)


def boards(length, seed, many=2600):
    """Small hard wheels on concrete: hundreds of tiny knocks a second, which make the wood above them ring."""
    random = np.random.default_rng(seed)
    knocks = np.zeros(round(length * RATE))
    at = random.integers(0, len(knocks), int(length * many))
    np.add.at(knocks, at, random.normal(0, 1, len(at)) * (0.35 + random.pareto(5, len(at))))
    knocks = knocks * slowly(length, seed + 1, 1, 0.3, 7)
    wood = sum(volume * band(knocks, pitch * 0.9, pitch * 1.12, 1) for pitch, volume in ((230, 1.4), (410, 1.6), (690, 1.3), (1150, 0.9)))
    return wood + 0.5 * band(knocks, 1500, 6500, 1)


def cymbal(length, which=0):
    """One stroke on a real cymbal: the first is loud, and the others are not."""
    start = (7.2, 28.95, 23.6, 39.5)[which]
    return hit("Cymbal_sounds.ogg", start, start + 0.15 + length)[:int(length * RATE)]


def crowd(name, start, length, **more):
    return rec(name, start, start + length, stereo=True, fade=0.05, **more)


def wood(which):
    """One of five knocks on a wooden pole."""
    start, end = ((0.085, 0.35), (0.703, 0.95), (1.267, 1.65), (1.881, 2.2), (3.143, 3.34))[which % 5]
    return hit("Hitting_wooden_pole.ogg", start, end)


def book(which):
    """A heavy book falls flat on a table."""
    start, end = ((5.92, 6.2), (2.44, 2.58))[int(which) % 2]
    return hit("Hardcover_books_dropped.ogg", start, end)


def bell(start=46.355, length=1.6):
    """A brass bell, struck once."""
    return hit("Striking_a_bell_15cm_large.ogg", start - 0.02, start + length)


def coin(which):
    """One coin that falls into a tin."""
    start, end = ((0.232, 0.52), (1.265, 1.62), (2.702, 3.0), (4.838, 5.13), (5.432, 5.75), (6.912, 7.2))[which % 6]
    return high(hit("Coins_dropped_in_metallic_moneybox.ogg", start, end, quiet=(1.75, 2.1)), 420)


def jingle(which):
    """One movement of a hand full of coins."""
    start = (0.36, 0.54, 0.73, 0.95, 1.14, 1.54, 2.46, 2.84, 3.18, 3.53)[which % 10]
    return high(hit("Bag_of_coins.ogg", start, start + 0.17, quiet=(1.8, 2.2)), 700)


def tin(length, seed, much=1.0):
    """Radio noise from a real receiver, through a small loudspeaker."""
    start = np.random.default_rng(seed).uniform(0.3, 12.5 - length)
    return band(static(start, length), 380, 3600, 2) * much


def static(start, length):
    """Radio noise as it was, without the station that whistles in it."""
    whole = flat(rec("Radio_short_wave_frequency.ogg", 0.1, 13.0))
    part = whole[round(start * RATE):round(start * RATE) + round(length * RATE)]
    return ends(part / abs(part).max())


# The places

def Garage(tape):
    tape.wide(round_and_round("Rain_on_a_veranda_and_t.ogg", 15.0, PLACE, 0.8), round_and_round("Rain_on_a_veranda_and_t.ogg", 16.0, PLACE, 0.8), -7)
    tape.add(turning(round_and_round("Gutter.ogg", 20.0, PLACE, stereo=True), lambda sound: high(sound, 160)), -1)
    tape.add(hum(PLACE, 3, loops=True), -30, 0, 0.35)
    tape.each(lambda sound: lift(sound, 230, 3)).room("garage", -14)


def Skatepark(tape):
    night = turning(round_and_round("Country_night_noise.ogg", 15.2, PLACE, 1.0), lambda sound: high(sound, 260))
    tape.wide(night, np.roll(night, int(5.3 * RATE)), 0)
    for at, start, side, seed in ((2.6, 0.9, -0.8, 3), (8.3, -0.9, 0.7, 4)):  # others ride somewhere behind
        ride = along(low(boards(2.6, seed), 1300), (0, 0), (1.1, 1), (2.6, 0))
        tape.add(ride, -31, at, (start, -start)).add(low(wood(seed), 1500), -27, at + 1.5, side * 0.4).add(low(wood(seed + 1), 1300), -25, at + 1.95, side * 0.5)
    tape.add(low(crowd("Festival_concert_people_crowd.ogg", 20, 6.0), 700) * slowly(6.0, 5, 0.5, 0.3)[:, None], -34, 4.0, -0.4)
    tape.room("street", -9)


def Bar(tape):
    # Through the wall one hears that they talk, but no word. Elsewhere in this recording there is music.
    inside = turning(crumbs(rec("Restaurant_ambience.ogg", 64.5, 71.5, stereo=True), PLACE, 3) * slowly(PLACE, 21, 1, 0.3, 0.8, True)[:, None], lambda sound: lift(low(sound, 480, 3), 700, -2))
    tape.add(inside, 2, 0, 0.25)
    tape.add(turning(crumbs(rec("Restaurant_ambience.ogg", 39.0, 51.0, stereo=True), PLACE, 4, 0.3, 2), lambda sound: low(high(sound, 1500), 3600)), -13, 0, 0.3)  # glasses
    idle = round_and_round("Scirocco_r_0.ogg", 2.45, PLACE / 14, 0.2)
    tape.add(turning(np.resize(np.tile(idle, 15), round(PLACE * RATE)), lambda sound: low(sound, 300)) * slowly(PLACE, 6, 1, 0.12, 1, True), -11, 0, -0.35)
    neon = turning(round_and_round("Aggressive_electric_buzzing.ogg", 1.0, PLACE / 3, 0.4), lambda sound: band(sound, 600, 5000))
    tape.add(np.resize(neon, round(PLACE * RATE)) * slowly(PLACE, 8, 0.8, 0.3, 1.5, True).clip(0.1), -27, 0, 0.55)
    tape.room("street", -14)


def Docks(tape):
    tape.wide(round_and_round("Boat_by_a_wharf_2.ogg", 6, PLACE), round_and_round("Boat_by_a_wharf_2.ogg", 62, PLACE), 0)
    tape.each(lambda sound: lift(high(sound, 160), 230, -5))  # the deep part would sound like an engine
    slap = turning(round_and_round("Water_over_rocks_as_tide_recedes.ogg", 4.5, PLACE, 1.0), lambda sound: high(sound, 160))
    tape.add(slap * slowly(PLACE, 4, 0.8, 0.3, 0.3, True).clip(0.3), 0, 0, -0.15)
    tape.add(low(high(rec("Gull_1.ogg", 5.9, 13.4, quiet=(3.5, 4.6)), 600), 4200), -19, 4.4, (-0.7, -0.4))
    tape.add(low(high(rec("Gulls_above_the_street_at_dawn.ogg", 22, 27), 700), 4200), -22, 0.5, 0.7)
    for at, volume in ((1.9, -31), (3.3, -36), (9.4, -33)):  # a bell on a buoy
        tape.add(low(faster(bell(), 1.12), 2400), volume, at, 0.6)
    tape.room("harbour", -11)


def Cathedral(tape):
    time = times(PLACE)
    for side, seed in ((-0.8, 1), (0.8, 2)):  # air in a room as high as a tower
        raw = noise(2 * PLACE, seed)
        air = low(high(raw, 70), 900, 1)[len(time):]
        tape.add(air * slowly(PLACE, seed, 1, 0.25, 0.3, True) * 0.12, -4, 0, side)
        tape.add(sweep(noise(PLACE, seed + 5), (380, 560, 430, 610, 380), 0.12) * slowly(PLACE, seed + 5, 0.5, 0.4, 0.4, True).clip(0), -14, 0, side * 0.6)  # wind in the windows
    for at, start, volume in ((0.8, 46.9, -17), (7.4, 56.0, -19)):  # the bell in the tower
        tape.add(faster(rec("Gong_or_bell_vibrant.ogg", start, start + 6.5, fade=0.005), 1.35), volume, at, 0.25)
    bells = turning(round_and_round("Churchbells.ogg", 12, PLACE, stereo=True), lambda sound: low(high(sound, 170), 1500))
    tape.add(bells * slowly(PLACE, 9, 0.8, 0.25, 0.3, True).clip(0.2)[:, None], -7, 0, 0.3)  # the others answer it, outside
    # Somebody walks about, far down the nave.
    for step in range(7):
        tape.add(low(wood(step + step // 3), 1900), -37 + (step % 2), 2.6 + step * 0.61 + 0.03 * (step % 3), -0.5 + step * 0.08)
    tape.room("nave", -4)


def Bus(tape):
    # Two moments of a long ride. The engine is as it was. What the passengers say is private, so above the engine there are only crumbs of it.
    sides = []
    for start, seed in ((55.5, 5), (62.5, 6)):
        engine = turning(round_and_round("Bus_drive_ambience_with_talk.ogg", start, PLACE, 1.2), lambda sound: low(high(sound, 45), 170, 4))
        whole = rec("Bus_drive_ambience_with_talk.ogg", start - 1.2, start + PLACE)
        whole *= 0.1 / np.sqrt((whole ** 2).mean())
        above = low(high(whole, 170, 4), 1300)
        sides.append(engine + crumbs(above, PLACE, seed) * slowly(PLACE, seed + 8, 1, 0.3, 0.8, True) * np.sqrt((above ** 2).mean()) / 0.1)
    tape.wide(*sides).each(lambda sound: lift(sound, 110, -3))
    for turn in range(8):  # both axles over each joint of the road
        for late, volume, pitch in ((0, -21, 74), (0.21, -23, 66)):
            tape.add(low(drum(pitch, 0.4, turn, 0.16, 0.4), 700), volume + (turn * 7 % 3), 0.4 + turn * PLACE / 8 + late + 0.02 * (turn * 5 % 3), -0.2)
    for at, start, side in ((2.9, 0.55, -0.7), (6.6, 3.9, 0.5), (10.4, 1.7, 0.1)):  # what hangs and leans in there
        tape.add(low(high(faster(rec("Open_metallic_door.ogg", start, start + 0.5), 0.6), 200), 1400), -36, at, side)
    tape.room("van", -9)


def Festival(tape):
    tape.add(turning(round_and_round("Festival_concert_people_crowd.ogg", 20, PLACE, stereo=True), lambda sound: low(high(sound, 90), 2600, 1)), 0)
    for side, seed in ((-0.9, 1), (0.9, 2)):  # the wind over the field
        wind = sweep(noise(PLACE, seed), (240, 420, 300, 700, 380, 240), 0.4)
        tape.add(wind * slowly(PLACE, seed + 3, 0.6, 0.45, 0.45, True).clip(0), -11, 0, side)
    tape.add(low(high(crowd("Fireworks_end_of_act_applause.ogg", 17, 9.0), 500), 2400) * np.sin(np.linspace(0, np.pi, 9 * RATE))[:, None], -23, 2.5)  # somebody is happy already
    tape.room("field", -9)


def Everywhere(tape):
    tape.add(hum(PLACE, 1, 0.5, True) * slowly(PLACE, 2, 1, 0.08, 0.4, True), 0, 0, 0.1)
    night = turning(round_and_round("Country_night_noise.ogg", 15.2, PLACE, 1.0), lambda sound: high(sound, 900))
    tape.wide(night, np.roll(night, int(6.1 * RATE)), -3)
    tape.room("garage", -10)


def Ovation(tape):
    """The hum of the last scene, which has turned out to be ten thousand hands."""
    tape.add(round_and_round("Sound_Effects_-_Applause_after_a_concert.ogg", 12, PLACE, stereo=True), 0)
    tape.add(turning(np.tile(round_and_round("Fireworks_end_of_act_applause.ogg", 20.0, PLACE / 2, stereo=True), (2, 1)), lambda sound: high(sound, 300)), -7)
    tape.add(hum(PLACE, 1, 0.5, True), -19, 0, 0.1)
    tape.room("field", -13)


# What happens

def Mower(tape):
    """Somebody pulls the cord, it coughs, starts, and goes away around the corner."""
    engine = rec("Lawnmover_diesel.ogg", 3.0, 7.5)
    for at, length, volume in ((0.0, 0.3, -6), (0.42, 0.34, -3)):  # two times it does not want to
        cough = faster(engine[:round(length * RATE)], (0.9, 0.6))
        tape.add(along(cough, (0, 0), (0.05, 1), (0.16, 0.6), (seconds(cough), 0)), volume, at, -0.25)
    engine = faster(engine, (0.7, 1.12, 1.2, 1.16, 1.12, 1.08, 1.04, 1.0))
    mix = np.linspace(0, 1, len(engine)) ** 2
    engine = (engine * (1 - mix) + low(engine, 1500, 1) * mix)[:int(2.35 * RATE)]
    tape.add(along(engine, (0, 0), (0.1, 0.9), (0.4, 1), (1.1, 0.85), (1.8, 0.35), (2.35, 0)), 0, 0.85, (-0.2, 0.1, 0.6, 0.95))
    tape.room("street", -13)


def Switch(tape):
    """The amplifier is switched off, and that changes nothing."""
    click = hit("Dipswitch_on_off.ogg", 0.333, 0.40)
    tape.add(click, -5, 0.01, 0.2).add(faster(click, 0.55), -3, 0.012, 0.2).add(low(wood(1), 900), -9, 0.012, 0.2)
    tape.add(faster(hit("Dipswitch_on_off.ogg", 2.035, 2.09), 0.7), -12, 0.075, 0.2)
    tape.room("garage", -9)


def Plug(tape):
    """The plug is pulled out. The amplifier hums on, and sounds a little offended."""
    pop = hit("Clickick_switch.ogg", 0.045, 0.19)
    tape.add(faster(pop, 0.6), -4, 0.01, -0.3).add(low(drum(58, 0.3, 2, 0.14, 1), 300), 0, 0.012, -0.2)
    tape.add(high(rec("Plattenknistern_record.ogg", 13.95, 14.4), 900), -14, 0.03, -0.2)
    tape.add(along(amp(hum(1.9, 2, 0.5), 1.2, 3000), (0, 0), (0.45, 0.05), (0.8, 1), (1.2, 0.85), (1.9, 0)), -9, 0.1, 0.25)
    tape.room("garage", -9)


def Spark(tape):
    """That is probably fine."""
    burst = rec("Zzrrrp_sizzle.ogg", 0.12, 0.72)
    tape.add(along(burst, (0, 0.6), (0.08, 1), (0.2, 0.25), (0.26, 0.9), (0.4, 0.4), (0.6, 0)), 0, 0.0, 0.3)
    tape.add(rec("Zzrrrp_sizzle.ogg", 0.95, 2.0), -11, 0.42, 0.3)
    tape.add(high(low(drum(140, 0.2, 7, 0.06), 1500), 90), -5, 0.0, 0.3)
    tape.room("garage", -8)


def Knock(tape):
    """Keith is at the door."""
    knocks = rec("Knocking_on_wood_or_door.ogg", 4.39, 5.5, quiet=(5.7, 6.1))
    tape.add(lift(lift(knocks, 900, 6), 2400, 7), 0, 0.0, 0.15)
    for at, which in ((0.018, 0), (0.243, 3), (0.458, 3)):  # the knuckles
        tape.add(high(wood(which), 700), -17, at, 0.15)
    tape.room("street", -13)


def Frame(tape):
    """A nail goes into the wall, and the picture is hung up."""
    for step, (at, volume) in enumerate(((0.0, -3), (0.24, -1), (0.47, 0))):
        tape.add(faster(high(wood(3 if step != 1 else 0), 250), 0.82 + 0.05 * step), volume, at, 0.35)
        tape.add(rings(0.16, ((2150 + 190 * step, 0.5, 0.09), (3870 + 340 * step, 0.4, 0.07), (6100 + 200 * step, 0.25, 0.05)), step, 1.5), -11, at, 0.35)  # the nail is shorter each time, so it is higher
    for at, volume in ((0.98, -9), (1.07, -16), (1.13, -22)):  # the frame finds its place
        tape.add(low(faster(wood(1), 0.7), 1600), volume, at, 0.35)
    tape.add(high(faster(rec("Ting.ogg", 0.3, 0.8), 2.3), 900), -27, 0.99, 0.35)
    tape.room("garage", -9)


def Skateboard(tape):
    """One comes from the left, jumps, lands and rolls away."""
    roll = faster(rec("Rolling_toy_rattle_on_floor.ogg", 8.65, 12.2), 1.5)
    tape.add(along(plus(high(roll[:round(0.95 * RATE)], 160), 0.5 * high(boards(0.95, 1), 500)), (0, 0), (0.75, 0.75), (0.93, 1), (0.95, 0)), 0, 0.0, (-1, -0.15))
    tape.add(faster(wood(0), 0.85), 1, 0.94, -0.1).add(high(boards(0.05, 5, 4000), 800), -8, 0.93, -0.1)
    tape.add(faster(wood(2), 0.75), 2, 1.44, 0.1).add(faster(wood(3), 0.95), -2, 1.475, 0.14).add(book(1), -4, 1.442, 0.1)
    tape.add(along(plus(high(roll[round(1.1 * RATE):round(2.2 * RATE)], 160), 0.5 * high(boards(1.1, 2), 500)), (0, 1), (0.25, 0.7), (1.1, 0)), 0, 1.48, (0.15, 1))
    tape.room("street", -14)


def SmallCheer(tape):
    """Forty of them, outside. Then Keith shuts the door on it."""
    cheer = high(crowd("277021_sandermotions_applause-2.wav", 1.0, 3.1), 180)
    whistles = high(crowd("Fireworks_end_of_act_applause.ogg", 18.0, 3.1), 600)
    both = cheer + 0.8 * whistles
    open_for = 1.95
    size = int(open_for * RATE)
    tape.add(along(both[:size], (0, 0), (0.25, 0.9), (0.7, 1), (1.6, 0.8), (1.95, 0.8)), 0)
    door = hit("Closing_an_old_door.ogg", 3.87, 4.25, quiet=(2.2, 2.8))
    tape.add(door, -3, open_for - 0.02, 0.2).add(low(drum(72, 0.3, 5, 0.16, 0.6), 350), -3, open_for - 0.015, 0.2)
    tape.add(along(low(both[size:], 420, 3), (0, 1), (0.9, 0)), 0, open_for)
    tape.room("street", -14)


def HumWithBeat(tape):
    """The hum plays the first rhythm of its life."""
    for at, length in MOTIF:
        note = along(amp(hum(length + 0.12, 4, 0.6), 2.6, 3200), (0, 0), (0.012, 1), (length * 0.5, 0.75), (length * 0.72, 0.3), (length * 0.8, 0.02), (length, 0))
        tape.add(note, -6, at, 0.25).add(low(drum(55, 0.35, 3, 0.2, 0.7), 260), -3, at, 0.2)
    tape.room("garage", -8)


def Van(tape):
    """An old engine does not want to, and then it does."""
    start = faster(rec("Scirocco_r_0.ogg", 1.98, 4.4), 1.15)
    size = seconds(start)
    tape.add(along(lift(start, 1200, 4), (0, 0.9), (1.2, 1), (size - 0.5, 0.8), (size, 0)), 0, 0.0, -0.1)
    for at in (1.62, 1.69):  # and something falls off in the back
        tape.add(high(hit("Metal_drop_thump.ogg", 0.36, 0.66), 150), -9, at, 0.4)
    tape.room("van", -14)


def Indicator(tape):
    """Left. Always left."""
    for step in range(4):
        click = hit("Dipswitch_on_off.ogg", *((0.333, 0.39) if step % 2 == 0 else (2.035, 2.08)))
        tape.add(faster(click, 0.5 if step % 2 == 0 else 0.4), -step * 0.8, 0.01 + step * 0.33, -0.6)
        tape.add(low(wood(3), 1500), -9 - step * 0.8, 0.011 + step * 0.33, -0.55)
    tape.room("van", -5)


def Tyres(tape):
    """All the way around, to the left."""
    squeal = rec("Rubber_squeaking.ogg", 4.32, 5.24)
    squeal = faster(squeal, (0.30, 0.36, 0.34, 0.40, 0.36, 0.42))
    squeal = lift(high(squeal, 330), 900, 5)
    length = min(seconds(squeal), 1.6)
    squeal = along(squeal[:int(length * RATE)], (0, 0), (0.12, 1), (length * 0.8, 0.8), (length, 0))
    round_ = -np.sin(np.linspace(0, 2 * np.pi * 1.25, 60))
    tape.add(squeal, 0, 0, round_ * 0.9)
    motor = low(rec("Scirocco_r_0.ogg", 3.55, 5.0), 700)
    tape.add(along(faster(motor, (0.7, 0.75, 0.8, 0.7))[:int(length * RATE)], (0, 0), (0.2, 1), (1.2, 0.7), (length, 0)), -6, 0, round_ * 0.7)
    tape.room("street", -8)


def Coins(tape):
    """Paid in cash. All of it falls on the bar."""
    tape.add(high(rec("Coins_dropped_on_wooden_floor.ogg", 0.86, 2.0, quiet=(4.5, 5.5)), 240), 0, 0, 0.1)
    for at, which in ((0.03, 0), (0.15, 3), (0.24, 2), (0.42, 1)):
        tape.add(low(wood(which), 2200), -17, at, 0.1)
    for step, at in enumerate((0.0, 0.07, 0.17, 0.25, 0.36, 0.5)):
        tape.add(jingle(step), -5 - step * 0.7, at, -0.1 + 0.08 * step)
    tape.add(high(hit("Coin_dropped_on_wooden_floor.ogg", 0.862, 1.7, quiet=(1.9, 2.2)), 240), -7, 0.72, 0.4)  # one of them spins
    tape.room("bar", -11)


def Nachos(tape):
    """The other half of the pay."""
    first = rec("Eating_potato_snacks.ogg", 1.59, 1.72)
    tape.add(rec("Eating_potato_snacks.ogg", 3.47, 3.75), 0, 0.0, 0.1).add(first, -2, 0.02, 0.1)
    for at, start, volume in ((0.40, 1.76, -5), (0.66, 2.03, -8)):
        tape.add(low(rec("Eating_potato_snacks.ogg", start, start + 0.2), 5000), volume, at, 0.1)
    tape.each(lambda sound: lift(high(sound, 170), 2600, 3)).room("bar", -15)


def Radio(tape):
    """Somebody looks for a station on a radio that is not there. It goes off. And then it says one more thing."""
    noise_ = static(1.0, 1.5)
    time = times(1.5)
    dial = sweep(noise_, (900, 2400, 1300, 1900, 700, 1500), 0.45) + 0.35 * band(noise_, 400, 3200)
    whistle = np.sin(2 * np.pi * np.cumsum(np.interp(time, (0, 0.35, 0.6, 0.95, 1.2, 1.5), (2600, 500, 1500, 240, 900, 310))) / RATE) * np.interp(time, (0, 0.2, 0.4, 0.6, 0.9, 1.1, 1.5), (0, 0.5, 0.15, 0.4, 0.6, 0.1, 0.3))
    voice = band(ends(crumbs(rec("Restaurant_ambience.ogg", 46.0, 51.0), 1.5, 5, 0.12, 2) * 5), 500, 1500) * slowly(1.5, 4, 0.6, 0.5, 6).clip(0)
    whole = np.tanh(1.6 * (dial * 1.2 + 0.07 * whistle + 0.35 * voice * (time > 0.7)))
    tape.add(along(whole, (0, 0), (0.03, 1), (1.44, 0.9), (1.45, 0)), -4, 0, 0.35)
    tape.add(faster(hit("Dipswitch_on_off.ogg", 0.333, 0.39), 0.7), -9, 1.44, 0.35)
    for at, length in ((2.55, 0.11), (2.72, 0.24)):
        tape.add(ends(tin(length, 5), 0.004, 0.02), -13, at, 0.35)
    tape.each(lambda sound: band(sound, 300, 4200)).room("van", -7)


def HandBell(tape):
    """The bell that ended so many evenings."""
    ringing = high(rec("Old_school_bell_4.ogg", 1.40, 3.85, stereo=True, quiet=(0.05, 0.5), much=2.0), 700)
    tape.add(along(ringing, (0, 1), (1.6, 0.9), (2.45, 0)), 0, 0, -0.1)
    tape.add(high(bell(46.355, 1.2), 900), -14, 0.0, -0.1)
    tape.room("bar", -13)


def Onions(tape):
    """A knife that is in a hurry."""
    starts = (17.225, 17.72, 18.213, 18.70, 19.175, 19.64, 20.108, 20.572)
    for step, at in enumerate((0.0, 0.13, 0.25, 0.375, 0.49, 0.62, 0.735, 0.95)):
        cut = high(hit("Chopping_leeks.ogg", starts[step], starts[step] + 0.11, quiet=(37.5, 40)), 130)
        tape.add(faster(cut, 1 + 0.03 * (step % 3)), (0, -3, -1, -4, -2, -3, -1, 1)[step], at, -0.2 + 0.03 * step)
        tape.add(low(wood(1), 800), -20, at, -0.2)
    tape.room("bar", -18)


def Sniff(tape):
    """And then they cry."""
    sighs = [high(rec("Four_sighs.ogg", start, end, quiet=(4, 6)), 350) for start, end in ((1.2, 1.95), (7.45, 8.1), (13.3, 14.2))]
    for which, turned, speed, at, volume, side in ((1, True, 1.9, 0.0, -5, -0.3), (1, True, 1.65, 0.36, -3, -0.3), (0, False, 1.25, 0.78, 0, 0.35)):
        one = faster(sighs[which][::-1] if turned else sighs[which], speed)
        tape.add(ends(one, 0.02, 0.03), volume, at, side)
    tape.room("bar", -15)


def Container(tape):
    """A door of steel closes behind the star."""
    creak = rec("Open_metallic_door.ogg", 1.95, 2.8, quiet=(5.2, 5.6))
    tape.add(along(faster(creak, (0.55, 0.62, 0.8)), (0, 0), (0.2, 0.7), (0.9, 1), (1.05, 0)), -9, 0.0, -0.4)
    slam = 1.02
    tape.add(hit("Metal_cabinet_door_jarring.ogg", 3.51, 3.95), -1, slam, 0).add(faster(hit("Metal_cabinet_door_jarring.ogg", 8.79, 9.2), 0.45), 1, slam, 0)
    tape.add(rings(1.6, ((71, 1.0, 0.9), (113, 0.8, 1.1), (169, 0.6, 1.2), (241, 0.5, 1.0), (333, 0.35, 0.9), (467, 0.25, 0.7), (702, 0.15, 0.5), (1010, 0.1, 0.4)), 5, 1.0), -4, slam, 0)
    tape.add(low(drum(52, 0.6, 5, 0.35, 0.8), 260), 2, slam, 0).add(faster(book(0), 0.6), -1, slam, 0)
    tape.add(hit("Rusty_metal_door_clasp.ogg", 14.64, 14.85), -4, 1.56, 0.2)
    tape.room("harbour", -10)


def ShipHorns(tape):
    """All ships at once."""
    horn = rec("Cruise_ship_Albatros_ship_horn.ogg", 5.55, 8.6)
    for speed, side, late, volume in ((1.0, 0.1, 0.0, 0), (0.667, -0.8, 0.02, 1), (0.84, 0.8, 0.035, -2), (1.335, -0.35, 0.05, -7), (0.5, 0.45, 0.03, 0)):
        one = faster(horn, (speed * 0.965, speed, speed, speed, speed, speed * 0.99))[:int(1.55 * RATE)]
        tape.add(along(one, (0, 0), (0.09, 0.8), (0.3, 1), (1.3, 1), (1.55, 0)), volume, late, side)
    tape.each(lambda sound: low(lift(sound, 160, -3), 3800)).room("harbour", -8)


def HardHat(tape):
    """That is basically a hug."""
    for at, volume, which in ((0.0, 0, 1), (0.19, -1.5, 1)):
        tape.add(faster(high(wood(which), 260), 1.28), volume, at, 0.15)
        tape.add(rings(0.2, ((735, 0.8, 0.11), (1190, 0.6, 0.09), (1820, 0.35, 0.06), (2710, 0.2, 0.04)), which + int(at * 100), 0.8), -5, at, 0.15)
    tape.room("street", -14)


def Hammers(tape):
    """The dock crew builds a chimney."""
    plan = ((0.0, 0, -0.5, 1.0, 30.185), (0.26, -4, 0.55, 1.27, 32.28), (0.45, 0, -0.5, 1.0, 34.905), (0.70, -5, 0.55, 1.27, 33.98), (0.88, 1, -0.5, 1.0, 30.185), (1.12, -4, 0.55, 1.27, 42.137), (1.28, 0, -0.5, 1.0, 43.345))
    for step, (at, volume, side, high_, start) in enumerate(plan):
        blow = high(hit("Metal_pot_and_lid_percu.ogg", start, start + 0.45), 260)
        tape.add(faster(blow, high_ * (1.05 + 0.02 * (step % 3))), volume, at, side)
        tape.add(rings(0.35, tuple((pitch * high_, volume_, fade) for pitch, volume_, fade in ((1430, 0.5, 0.3), (2875, 0.45, 0.25), (4390, 0.3, 0.2), (6240, 0.2, 0.15))), step, 1.2), -9 + volume, at, side)
    tape.add(high(rec("Tools_Ratchet.ogg", 1.25, 1.65), 700), -9, 1.42, 0.1)  # and the last bolt
    tape.room("harbour", -13)


def Chimney(tape):
    """It has a chimney. The chimney works."""
    tape.add(high(rec("Steam_engine.ogg", 11.64, 12.22, fade=0.03), 170), -2, 0.0, 0.2)
    for at, volume in ((0.05, -9), (0.35, -7)):
        puff = noise(0.32, int(at * 100) + 5)
        puff = sweep(puff, (1500, 700, 420), 0.7) * np.minimum(1, times(0.32) / 0.012) * np.exp(-times(0.32) / 0.075)
        tape.add(puff, volume, at, 0.2).add(low(drum(66, 0.3, 4, 0.13, 0.5), 260), volume - 7, at, 0.2)
    time = times(0.6)  # and the whistle on top of it
    steam = np.interp(time, (0, 0.06, 0.38, 0.6), (0, 1, 1, 0))
    whistle = sum(volume * np.sin(2 * np.pi * np.cumsum(pitch * (0.93 + 0.07 * steam) * (1 + 0.004 * np.sin(2 * np.pi * 17 * time + pitch))) / RATE) for pitch, volume in ((587, 0.8), (740, 0.7), (880, 0.6), (1174, 0.2), (1480, 0.15), (1766, 0.1)))
    air = band(noise(0.6, 9), 900, 5000)
    tape.add(steam * (whistle * 0.28 + air * 0.55 + 0.5 * air * whistle), -5, 0.62, 0.2)
    tape.room("harbour", -10)


def Telephone(tape):
    """It rings, and is picked up in the middle of the second time."""
    random = np.random.default_rng(3)
    one = high(bell(46.355, 1.1), 250)
    gongs = (faster(one, 2.45), faster(one, 2.95))
    for start, count in ((0.0, 19), (1.18, 7)):
        for turn in range(count):
            at = start + turn * 0.0425 + random.uniform(-0.0015, 0.0015)
            tape.add(dies(gongs[turn % 2], 0.16), -7 + random.uniform(-1.5, 0.5), at, 0.3)
            tape.add(high(wood(3), 1200)[:900], -30, at, 0.3)
    size = int(1.5 * RATE)
    tape.sound[size:] *= np.exp(-np.arange(len(tape.sound) - size) / RATE / 0.03)[:, None]  # a hand is on it
    tape.add(faster(high(wood(1), 200), 0.9), -13, 1.5, 0.3).add(hit("Clickick_switch.ogg", 0.045, 0.19), -17, 1.56, 0.3)
    tape.room("nave", -13)


def StaticTune(tape):
    """The static plays the first line of a song. The last note comes late, and is in tune."""
    bed = static(3.0, 3.0)
    tape.add(along(band(bed, 500, 4200), (0, 0), (0.15, 1), (1.1, 0.8), (1.75, 0.45), (2.3, 0.15), (3.0, 0)), -15, 0, 0.0)
    notes = ((0.15, 0.34, 164.8, 1.03), (0.52, 0.16, 196.0, 0.975), (0.74, 0.16, 220.0, 1.02), (0.96, 0.48, 196.0, 0.97), (1.78, 1.0, 246.9, 1.0))
    for step, (at, length, pitch, wrong) in enumerate(notes):
        source = static(2.0 + step, length + 0.2)
        voice = np.zeros(len(source))
        for part in range(1, 13):  # noise in the shape of a string
            here = pitch * wrong * part
            sharp = 26 if step < 4 else 70
            voice += band(source, here * (1 - 0.5 / sharp), here * (1 + 0.5 / sharp), 1) * (1.6 if part < 4 else 1.0) / part ** 0.35
        voice = voice / abs(voice).max()
        note = amp(string(pitch * wrong, length + 0.2, step, 1.1, ring=2.5), 2.5)
        voice = np.tanh(1.5 * voice) + (0.22 if step < 4 else 0.5) * note
        tape.add(along(voice, (0, 0), (0.02, 1), (length * 0.8, 0.8), (length + 0.2, 0)), -4 if step < 4 else -2, at, (-0.3, 0.2, -0.1, 0.3, 0)[step])
    tape.room("nave", -9)


def ChoirAndBrakes(tape):
    """An old bus brakes, and sixty singers know that note."""
    squeal = rec("Shrieking_squeaking.ogg", 5.95, 6.55, quiet=(4, 5.5))
    steady = faster(squeal, (0.62, 0.66, 0.655, 0.65, 0.65))
    steady = steady[:int(0.95 * RATE)]
    tape.add(along(steady, (0, 0), (0.12, 0.7), (0.6, 1), (0.95, 0)), -7, 0.0, 0.4)
    air = band(noise(0.45, 3), 1200, 7500)
    tape.add(along(air * np.exp(-times(0.45) / 0.12), (0, 0), (0.015, 1), (0.45, 0.6)), -15, 0.98, 0.4)
    # The squeal is close to a B. They sing an E chord under it.
    random = np.random.default_rng(6)
    for pitch, many in ((164.8, 5), (246.9, 5), (329.6, 5), (415.3, 4), (493.9, 5), (659.3, 3)):
        for one in range(many):
            voice = singer(pitch, 2.0, int(pitch) * 10 + one)
            voice = along(voice, (0, 0), (random.uniform(0.12, 0.3), 1), (1.0, 0.95), (1.75, 0))
            tape.add(voice, -21, 0.72 + random.uniform(0, 0.09), random.uniform(-0.95, 0.95))
    tape.room("nave", -7)


def Billboard(tape):
    """The lamps go on, one after another. Then somebody asks them to turn it down."""
    for at, volume, side in ((0.0, -1, 0.1), (0.3, 0, 0.35), (0.58, 0, 0.6)):
        tape.add(faster(hit("Metal_cabinet_door_jarring.ogg", 3.51, 3.75), 0.75), volume - 9, at, side)
        tape.add(hit("Dipswitch_on_off.ogg", 0.333, 0.39), -5, at, side)
    lamps = band(rec("Aggressive_electric_buzzing.ogg", 1.0, 3.3), 150, 9000)
    tape.add(along(lamps, (0, 0), (0.02, 0.5), (0.3, 0.5), (0.31, 0.8), (0.58, 0.8), (0.6, 1), (1.7, 1), (1.72, 0.45), (1.98, 0.45), (2.0, 0.15), (2.24, 0.15), (2.27, 0)), -1, 0.0, 0.35)
    for at in (1.71, 1.99, 2.26):  # a knob that goes from click to click
        tape.add(faster(hit("Dipswitch_on_off.ogg", 2.035, 2.08), 0.6), -8, at, 0.35)
    tape.room("street", -12)


def _signal(pitch, seconds_, seed):
    """Radio noise that has learned to speak like a guitar."""
    source = tin(seconds_ + 0.1, seed)
    throat = sweep(source, (700, 1500, 1100), 0.3)
    note = amp(string(pitch, seconds_ + 0.1, seed, 1.0, ring=2), 3)
    note = note / max(abs(note).max(), 1e-9)
    return along(1.2 * throat / max(abs(throat).max(), 1e-9) * (0.65 + 0.35 * note) + 0.3 * note, (0, 0), (0.008, 1), (seconds_ * 0.8, 0.85), (seconds_, 0.2), (seconds_ + 0.1, 0))


def Reply(tape):
    """The rhythm that the hum had in the skatepark, from outside."""
    for step, (at, length) in enumerate(MOTIF):
        tape.add(_signal(110, length, step + 1), 0, at, (-0.5, 0.0, 0.2, 0.5)[step])
    tape.room("space", -14)


def FarReply(tape):
    """The same from very far and very big, by somebody who has practised for seventy years. The last note is bent until it fits."""
    for step, (at, length) in enumerate(MOTIF):
        last = step == 3
        length = length + (1.1 if last else 0.25)
        bend = ((0, 0.92), (0.35, 0.925), (0.75, 1.0), (3, 1.0)) if last else ((0, 1), (3, 1))
        chord = sum(string(pitch, length, step * 5 + number, 1.0, ring=5, bend=bend) for number, pitch in enumerate((55, 82.4, 110)))
        tape.add(along(amp(chord, 1.6, 2400), (0, 1), (length * 0.7, 0.8), (length, 0)), -2, at, (-0.4, -0.1, 0.1, 0.3)[step])
        tape.add(low(drum(41, 0.8, step, 0.6, 0.5), 220), -2, at, 0)
    tape.each(lambda sound: low(sound, 1900, 1)).room("space", -3)


def Helicopter(tape):
    """It lands the band. The van sulks."""
    near = rec("Helicopter_over_a_lake.ogg", 9.6, 13.6)
    time = times(4.0)
    turns = 11.2 * time
    chop = 0.42 + 0.9 * np.exp(-((turns % 1) / 0.16)) + 0.25 * np.exp(-(((turns + 0.5) % 1) / 0.12))
    whole = low(near, 260) * chop[:len(near)] * 1.5 + high(near, 260) * (0.55 + 0.45 * chop[:len(near)])
    whole = along(whole, (0, 0), (0.7, 0.45), (1.6, 1), (2.2, 0.85), (3.2, 0.25), (4.0, 0))
    far = low(whole, 600)
    mix = np.interp(time, (0, 1.5, 2.3, 4), (0.9, 0.1, 0.2, 1))[:len(near)]
    tape.add(whole * (1 - mix) + far * mix, 0, 0, (0.95, 0.7, 0.1, -0.6, -0.95))
    tape.room("field", -13)


def Pen(tape):
    """You kept the pen."""
    for at, start, volume in ((0.0, 13.76, 0), (0.17, 13.76, -2), (0.62, 17.74, -1)):
        click = high(hit("Retractable_pen_clickin.ogg", start, start + 0.13, quiet=(20.9, 21.2)), 350)
        tape.add(faster(click, 1.0 if at < 0.1 else 1.13), volume, at, 0.15)
    tape.room("garage", -14)


def _till(tape, at, side=0.2):
    """An old cash register: the key, the bell, and the drawer with all that is in it."""
    tape.add(hit("Rusty_metal_door_clasp.ogg", 10.715, 10.86), -5, at, side)
    tape.add(hit("Rusty_metal_door_clasp.ogg", 14.64, 14.8), -8, at + 0.085, side)
    tape.add(dies(high(faster(bell(46.355, 1.6), 1.88), 500), 0.4), 5, at + 0.11, side)
    tape.add(high(rec("Wooden_desk_drawer.ogg", 2.35, 2.78), 90), -3, at + 0.13, side).add(faster(hit("Metal_cabinet_door_jarring.ogg", 3.51, 3.75), 1.2), -11, at + 0.33, side)
    for step, which in enumerate((1, 5, 7)):
        tape.add(jingle(which), -4 - 2 * step, at + 0.34 + 0.085 * step, side)


def Till(tape):
    """Goldie paid for it."""
    _till(tape, 0.0)
    tape.room("garage", -13)


def CrowdRises(tape):
    """More and more people see that it begins."""
    rise = crowd("Applause_ii.ogg", 1.0, 3.2)
    people = crowd("Fireworks_end_of_act_applause.ogg", 21.5, 3.2)
    many = crowd("Sound_Effects_-_Applause_after_a_concert.ogg", 8, 3.2)
    shape = ((0, 0.05), (0.4, 0.25), (1.1, 0.85), (1.5, 1), (1.8, 0.8), (2.4, 0.08), (2.7, 0))  # at the end they hold their breath
    tape.add(along(high(people, 220), *shape), -3).add(along(many, *shape), -8).add(along(rise, *shape), -9)
    talk = high(crowd("Festival_concert_people_crowd.ogg", 30, 3.2), 200)
    tape.add(along(talk, *shape), 4)
    tape.room("field", -8)


def Silence(tape):
    """The static that has been there since the garage. It stops."""
    grow = tin(1.15, 7) + 0.5 * high(tin(1.15, 9), 1200)
    beat = 0.55 + 0.45 * (np.sin(2 * np.pi * 7.5 * times(1.15)) > -0.2)
    tape.add(along(grow * low(beat, 60), (0, 0), (0.05, 0.6), (1.12, 1), (1.125, 0)), -2, 0, 0)
    tape.add(high(rec("Plattenknistern_record.ogg", 13.95, 14.4), 700), -9, 1.12, 0)


def Arrival(tape):
    """Something is there. It is so deep that it is hardly a sound."""
    time = times(2.9)
    deep = sum(volume * np.sin(2 * np.pi * np.cumsum(pitch * (1 + 0.012 * np.exp(-time / 0.8))) / RATE + pitch) for pitch, volume in ((41.2, 0.9), (41.6, 0.7), (61.9, 0.55), (82.6, 0.5), (123.8, 0.38), (165.5, 0.26), (247.8, 0.14), (331, 0.07)))
    tape.add(along(deep, (0, 0), (0.05, 0.8), (0.5, 1), (1.6, 0.6), (2.9, 0)), -9)
    tape.add(low(drum(38, 1.2, 4, 0.9, 0.5), 200), 0, 0.02).add(faster(rec("Gong_or_bell_vibrant.ogg", 14.15, 16.4), 0.8), -6, 0.02)
    for side, seed in ((-0.9, 1), (0.9, 2)):
        tape.add(along(sweep(noise(2.9, seed), (260, 420, 300, 200), 0.16), (0, 0), (0.8, 1), (2.9, 0)), -12, 0, side)
    tape.room("space", -7)


def LastChord(tape):
    """The chord that the last boss heard."""
    for side, seed, detune in ((-0.75, 1, 1.0), (0.75, 40, 1.0035)):
        strings = np.zeros(int(3.3 * RATE))
        for number, pitch in enumerate((82.4, 123.5, 164.8, 207.7, 246.9, 329.6)):
            one = later(string(pitch * detune, 3.3 - number * 0.011, seed + number, 1.15, ring=6), number * 0.011)[:len(strings)]
            strings[:len(one)] += one * (1 if number < 3 else 0.7)
        tape.add(along(amp(strings, 6), (0, 1), (1.9, 0.9), (3.3, 0)), -2, 0, side)
    tape.add(ends(cymbal(2.4), 0, 0.8), -12, 0.0, 0.2).add(drum(56, 0.6, 2, 0.35), -3, 0, 0)
    tape.room("stage", -8)


def TuningUp(tape):
    """A thousand worlds tune up. None of them is good at it."""
    random = np.random.default_rng(12)
    strings = (82.4, 110, 146.8, 196, 246.9, 329.6)
    for step in range(13):
        at = 0.02 + step * 0.17 + random.uniform(0, 0.08)
        goal = strings[(step * 5 + 1) % 6]
        length = random.uniform(0.7, 1.1)
        wrong = 1 + random.choice((-1, 1), p=(0.75, 0.25)) * random.uniform(0.03, 0.075)
        over = 1 + (1 - wrong) * random.uniform(0.1, 0.35)  # turns the peg a little too far, and back
        bend = ((0, wrong), (0.16, wrong), (0.42, over), (0.6, 1.0), (2, 1.0))
        note = string(goal, length, step, random.uniform(0.75, 1.1), pick=random.uniform(0.08, 0.3), ring=2.6, bend=bend)
        if step % 3 != 1:
            note = amp(note, random.uniform(1.0, 4.0), random.uniform(2200, 4200)) * 0.6
        far = random.uniform(0, 1)
        note = low(note, 5000 - 3600 * far)
        tape.add(along(note, (0, 1), (length * 0.8, 0.6), (length, 0)), -7 - 8 * far, at, random.uniform(-0.95, 0.95))
    tape.room("space", -10)


def Stamp(tape):
    """The complaint is stamped: ink first, and then with feeling."""
    for at, volume in ((0.0, -7), (0.34, 0)):
        tape.add(book(at > 0), volume, at, 0.1).add(low(drum(84, 0.3, 3, 0.11, 0.8), 500), volume - 3, at, 0.1)
        tape.add(low(faster(wood(3), 0.75), 2600), volume - 9, at, 0.1).add(band(noise(0.06, 4), 500, 4000) * np.exp(-times(0.06) / 0.008), volume - 4, at, 0.1)
    tape.add(hit("Rusty_metal_door_clasp.ogg", 14.64, 14.75), -22, 0.4, 0.1)
    tape.room("garage", -11)


def Applause(tape):
    """The hum swells, and is applause."""
    hands = crowd("277021_sandermotions_applause-2.wav", 0.9, 3.3)
    many = crowd("Sound_Effects_-_Applause_after_a_concert.ogg", 20, 3.3)
    people = crowd("Fireworks_end_of_act_applause.ogg", 23.0, 3.3)
    shape = ((0, 0), (0.5, 0.12), (1.2, 0.7), (1.9, 1), (2.5, 0.8), (3.3, 0))
    tape.add(along(amp(hum(1.7, 1, 0.8), 1.8), (0, 0), (0.5, 1), (0.9, 0.7), (1.7, 0)), -10, 0, 0.1)
    tape.add(along(hands, *shape), 0).add(along(many, *shape), -1).add(along(high(people, 300), *shape), -3)
    tape.room("field", -10)


# What every scene has: the gear of a band, in the same room. They come often, so they are short and dark.

def Title(tape):
    """The band is there: a deep drum, a cymbal that is hardly touched, and a string that is held down."""
    chug = sum(string(pitch, 0.5, number, 0.9, ring=0.32) for number, pitch in enumerate((41.2, 82.4, 123.5)))
    tape.add(amp(chug, 1.6, 2600), -7, 0.0, 0.1).add(drum(58, 0.9, 1, 0.5), 0, 0.0, 0)
    tape.add(low(ends(cymbal(1.3, 2), 0, 0.9), 7000), -17, 0.0, -0.3)
    tape.room("stage", -8)


def Line(tape):
    """A fingertip on a string that is held down. It is hardly there."""
    note = string(147, 0.12, 3, 0.8, pick=0.3, ring=0.11)
    tape.add(low(note, 1500), 0, 0.004, -0.15).add(low(wood(1), 1100)[:4000], -14, 0.004, -0.15)
    tape.room("garage", -11)


def Count(tape):
    """The fans fall into the jar one by one. First in a hurry, then slower, and the last one is on time."""
    random = np.random.default_rng(4)
    many = 15
    for step in range(many):
        at = 1.22 * (step / (many - 1)) ** 1.75
        one = coin(step * 5 + step // 6) if step % 3 != 1 else jingle(step)
        tape.add(low(faster(one, 0.94 + 0.16 * step / many + random.uniform(-0.03, 0.03)), 6500), -7 + 5 * step / many + random.uniform(-1.5, 1), 0.002 + at, 0.35 + random.uniform(-0.12, 0.12))
    tape.room("garage", -12)


def Next(tape):
    """Who waits next: the drum of the title, twice as big, with a choked cymbal."""
    tape.add(drum(49, 1.1, 2, 0.6), 0, 0.0, 0).add(drum(74, 0.6, 5, 0.3), -5, 0.0, 0.1)
    chord = sum(string(pitch, 0.9, 20 + number, 1.0, ring=0.8) for number, pitch in enumerate((41.2, 61.7, 82.4)))
    tape.add(along(amp(chord, 2.2, 3000), (0, 1), (0.5, 0.6), (0.9, 0)), -6, 0.0, -0.1)
    tape.add(along(cymbal(0.9, 1), (0, 1), (0.42, 0.8), (0.52, 0.05), (0.9, 0)), -11, 0.0, 0.25)
    tape.room("stage", -8)


# Rewards: the same coins, drums and strings, and good news.

def Star(tape):
    """A star lands: a dark drum, and a guitar that is held down with the palm. No bells and no tune, or it sounds like a toy."""
    chug = sum(string(pitch, 0.4, 30 + number, 0.8, ring=0.2) for number, pitch in enumerate((82.4, 123.5, 164.8)))
    tape.add(drum(74, 0.45, 6, 0.16), 0, 0.0, 0).add(along(amp(chug, 1.5, 2400), (0, 1), (0.16, 0.5), (0.34, 0)), -7, 0.0, 0.1)
    tape.add(low(ends(cymbal(0.35, 1), 0, 0.28), 5000), -19, 0.0, -0.2)
    tape.room("stage", -13)


def LastStar(tape):
    """The fifth one: the same drum, bigger, and now the chord may ring, with a cymbal behind it."""
    tape.add(drum(58, 0.9, 7, 0.4), 0, 0.0, 0).add(drum(74, 0.45, 6, 0.16), -4, 0.0, 0)
    for side, seed, detune in ((-0.6, 34, 1.0), (0.6, 70, 1.004)):
        chord = sum(string(pitch * detune, 1.5, seed + number, 0.9, ring=2.2) for number, pitch in enumerate((82.4, 123.5, 164.8)))
        tape.add(along(amp(chord, 1.4, 3000), (0, 1), (0.4, 0.7), (1.45, 0)), -9, 0.0, side)
    tape.add(low(along(cymbal(1.5, 0), (0, 1), (0.5, 0.6), (1.5, 0)), 8000), -13, 0.0, 0.1)
    tape.room("stage", -11)


def Trophy(tape):
    """It comes out into the light: a hit of the whole band, and a cymbal."""
    tape.add(drum(52, 0.9, 7, 0.5), 0, 0.0, 0).add(drum(96, 0.4, 8, 0.2), -4, 0.0, 0.1)
    for side, seed, detune in ((-0.7, 3, 1.0), (0.7, 60, 1.004)):
        chord = sum(string(pitch * detune, 1.3, seed + number, 1.1, ring=3) for number, pitch in enumerate((82.4, 123.5, 164.8, 246.9, 329.6)))
        tape.add(along(amp(chord, 1.2), (0, 1), (0.45, 0.8), (1.25, 0)), -8, 0.0, side)
    tape.add(along(cymbal(1.3, 0), (0, 1), (0.6, 0.8), (1.3, 0)), -9, 0.0, 0.2)
    tape.add(dies(faster(bell(46.355, 1.6), 1.68), 0.3), -14, 0.03, 0)
    tape.room("stage", -10)


def Sold(tape):
    """The cash register, and then the stamp."""
    _till(tape, 0.0, 0.15)
    at = 0.78
    tape.add(book(1), 3, at, 0).add(low(drum(84, 0.3, 3, 0.12, 0.8), 500), 1, at, 0)
    tape.add(low(faster(wood(3), 0.75), 2600), -6, at, 0).add(band(noise(0.06, 4), 500, 4000) * np.exp(-times(0.06) / 0.008), -2, at, 0)
    tape.room("garage", -12)


def Tips(tape):
    """The tips of a song fall into the jar: as in CoinCount, but for 0.8 seconds, and with a last one."""
    tape.add(ends(high(rec("Shaking_coins_in_palm.ogg", 0.36, 1.1), 900), 0.01, 0.15), -19)
    random = np.random.default_rng(9)
    for step in range(7):
        at = step * 0.13 + random.uniform(-0.012, 0.012) * (step > 0)
        tape.add(faster(coin(step * 5 + step // 6), random.uniform(0.95, 1.12)), random.uniform(-6, -1) - (3 if step % 3 else 0), at, random.uniform(-0.2, 0.25))
    tape.room("garage", -16)


def CoinCount(tape):
    """Coins go into the jar or out of it, for as long as it takes."""
    tape.add(turning(round_and_round("Shaking_coins_in_palm.ogg", 0.36, 1.56, 0.2), lambda sound: high(sound, 900)), -6)
    random = np.random.default_rng(9)
    for step in range(12):
        at = step * 0.13 + random.uniform(-0.012, 0.012)
        tape.add(faster(coin(step * 5 + step // 6), random.uniform(0.95, 1.12)), random.uniform(-6, -1) - (3 if step % 3 else 0), at + 0.02, random.uniform(-0.2, 0.25))
    tape.room("garage", -16)


# How long each is, and how loud: in LUFS, of the loudest 0.4 seconds, or of all of it if it goes on and on.

LOOPS = {"Garage": -38, "Skatepark": -39, "Bar": -38, "Docks": -38, "Cathedral": -38, "Bus": -38, "Festival": -37, "Everywhere": -39, "Ovation": -33, "CoinCount": -25}

EFFECTS = {
    "Mower": (3.2, -21), "Switch": (0.5, -27), "Plug": (2.3, -22), "Spark": (1.7, -22), "Knock": (1.3, -21), "Frame": (1.6, -22), "Skateboard": (2.7, -20.5), "SmallCheer": (2.9, -21),
    "HumWithBeat": (2.1, -21), "Van": (2.2, -21), "Indicator": (1.35, -25), "Tyres": (1.95, -21), "Coins": (1.5, -21), "Nachos": (1.1, -21), "Radio": (3.1, -22), "HandBell": (2.6, -22),
    "Onions": (1.4, -21), "Sniff": (1.4, -23), "Container": (2.9, -19.5), "ShipHorns": (2.7, -19), "HardHat": (0.7, -23), "Hammers": (2.4, -22), "Chimney": (1.6, -21), "Telephone": (2.4, -21.5),
    "StaticTune": (3.4, -21), "ChoirAndBrakes": (2.95, -20.5), "Billboard": (2.6, -21.5), "Reply": (2.4, -21.5), "FarReply": (3.3, -20), "Helicopter": (3.8, -20), "Pen": (0.9, -25), "Till": (1.4, -22),
    "CrowdRises": (2.8, -19), "Silence": (1.3, -22), "Arrival": (2.9, -21), "LastChord": (3.4, -18.5), "TuningUp": (3.2, -21.5), "Stamp": (0.9, -21), "Applause": (3.2, -19),
    "Title": (1.8, -21), "Line": (0.3, -35), "Count": (1.6, -25), "Next": (1.7, -19),
    "Star": (0.8, -24), "LastStar": (1.7, -22), "Trophy": (1.6, -19), "Sold": (1.5, -20), "Tips": (1.3, -23.5),
}


def make(name):
    """The finished sound."""
    if name in LOOPS:
        tape = Tape(1.56 if name == "CoinCount" else PLACE, True)
        globals()[name](tape)
        return tape.done(LOOPS[name])
    length, loud = EFFECTS[name]
    tape = Tape(length)
    globals()[name](tape)
    return tape.done(loud, last=min(0.6, length * 0.3))


NAMES = list(LOOPS) + list(EFFECTS)
