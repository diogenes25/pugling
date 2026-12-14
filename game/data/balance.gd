class_name Balance
extends Object
## The game's tuning knobs in one place. Numbers that belong to one kind of thing (a tower type, an enemy type, a
## projectile, a map) live in that kind's resource under data/; everything here is a rule of the whole game.

## The hero's walking speed in units per second.
const HERO_SPEED: float = 6.5

## The hero's body radius against obstacles.
const HERO_RADIUS: float = 0.45

## Books closer than this to the hero are offered for pick-up.
const PICKUP_RADIUS: float = 2.6

## A tower closer than this to the hero accepts the carried word.
const TOWER_REACH: float = 3.6

## The hero's crossbow (wish of the father, 2026-11-28: aim and shoot like in Brawl Stars instead of chasing a
## skeleton with a slow sword). He holds HERO_CHARGES shots; an empty one refills after HERO_RELOAD seconds, one after
## the other, so he can fire a quick burst at one skeleton and then has to wait. Shots follow each other at least
## HERO_SHOT_GAP apart. A bolt flies straight in the aimed direction up to HERO_SHOT_RANGE and hits the first skeleton
## within HERO_HIT_RADIUS of its line; a tap without aiming fires at the nearest skeleton in range. Even a hero whose
## every bolt lands cannot hold the waves alone (test_balance.gd) - the towers stay the plan, the hero the way back.
## Measured 2026-11-28: with 2 damage for every bolt, 1.6 s kept the perfect hero at wave 7 like the old sword. Since
## aimed and long shots take more (see [HeroShot], wish of the father), a hero shooting from mid range would hold to
## wave 9 at 1.6 s; 2.0 s brings him back to wave 8 - one wave more than the sword, the price of rewarding good aim.
const HERO_CHARGES: int = 3
const HERO_RELOAD: float = 2.0
const HERO_SHOT_GAP: float = 0.22
const HERO_SHOT_RANGE: float = 9.0
const HERO_HIT_RADIUS: float = 0.9

## With a word in hand, the aim line that passes within GIVE_AIM_RADIUS of an asking tower (and no further than
## HERO_SHOT_RANGE) hands the word over on letting go instead of firing (see [AimLine]).
const GIVE_AIM_RADIUS: float = 1.6

## What a bolt takes (see [HeroShot]): a tap HERO_AUTO_DAMAGE, an aimed shot HERO_AIMED_DAMAGE and one more for every
## HERO_RANGE_STEP units it flew - a long shot counts most.
const HERO_AUTO_DAMAGE: int = 1
const HERO_AIMED_DAMAGE: int = 2
const HERO_RANGE_STEP: float = 3.0

## The distance the balance model lets the hero shoot from (test_balance.gd): a fair middle of his range.
const HERO_MODEL_DISTANCE: float = 4.5

## The hero's lasting level: the trophies its second level needs (see [method HeroLevel.needed]), the share of his
## reload time each level takes off down to the floor, and how many levels add one damage to his bolt.
const HERO_LEVEL_STEP: int = 30
const HERO_RELOAD_GAIN: float = 0.05
const HERO_RELOAD_FLOOR: float = 0.8
const HERO_DAMAGE_EVERY: int = 4

## The hero's carrying strength in a run (B-1623): every run starts at one word, and the points of the enemies his own
## bolts kill lift it to two, three and four words at these totals (decision of the father, 2026-12-10). Kills by
## towers and the castle do not count. The trophy level above stays beside it for reloading and damage.
const CARRY_STEPS: Array[int] = [50, 200, 500]

## Shots a tower starts with: enough for the first wave, not for the second - without words a run tips soon.
const START_AMMO: int = 16

## Playtest of 2026-11-29 (a boy played 44 waves in 52 minutes with 40 words and never came under pressure): from wave
## AMMO_COST_EVERY on, one shot of a tower costs one ammo more per that many waves, so a late tower empties faster and
## wants words more often. A tower that is level 11 hits ten times as hard as at the start, so without this the ammo
## per kill falls steadily and the need for words fades.
const AMMO_COST_EVERY: int = 15

## The castle's arrows never run out, so before this wave it would carry the first waves alone and a child could pass
## waves 1 to 3 without handing a single word over. It joins the fight from here on.
const CASTLE_FROM_WAVE: int = 3

## Shots a correct word adds, plus REFILL_PER_VALUE for every value point of the word: a new or weak word (value 3)
## stocks a tower better than a well learned one (value 1).
const REFILL_AMMO: int = 8
const REFILL_PER_VALUE: int = 2

## Shots a wrong word costs (user decision of 2026-11-26; it was 1 before).
const WRONG_PENALTY: int = 3

## Kills that add one point to a tower's power (decision of the father, 2026-11-28: kills count, but every rank also
## needs correct words - see [member TowerRank.min_words]).
const KILLS_PER_POWER: int = 5

## Skeletons that may reach the castle before it falls.
const CASTLE_LIVES: int = 10

## The castle is a tower that never runs out of arrows, so it rises this many times slower than a tower (decision of
## the father, 2026-11-28: half as fast). Its arrows are weak and slow (castle_arrows.tres): measured on the first
## map, the castle alone falls in wave 3 and together with the hero no later than the hero alone (test_balance.gd).
const CASTLE_LEVEL_FACTOR: int = 2

## Seconds a book lies on the field before it goes back into the pool, by how it got there: dropped by a carrier and
## untouched, or laid down by the hero anywhere - longer than dropped, shorter than it was (decision of the father,
## 2026-12-10, B-1621: 60 s instead of 90). A word in the store never goes (see [method WordBook.lifetime_of]).
const TOKEN_LIFETIME: float = 30.0
const LAID_LIFETIME: float = 60.0

## The store in the middle of the map: a word laid down within STORE_RADIUS of its spot is stored on one of the
## store's places; a full store takes nothing, the word is then only laid down. STORE_SLOTS is the number a run starts
## with (B-1621: four, safe instead of many); the store itself carries its number, which B-1624 may raise.
const STORE_RADIUS: float = 2.5
const STORE_SLOTS: int = 4

## The store grows in the run for skeleton coins (B-1624): one place per purchase, up to STORE_MAX_SLOTS - at six places
## the ring (radius 2.4) still lies inside STORE_RADIUS, at seven (2.77) it would not.
const STORE_MAX_SLOTS: int = 6
const STORE_PLACE_PRICE: int = 80

## A book blinks during its last seconds on the field.
const TOKEN_BLINK_WARNING: float = 5.0

## Seconds before the first wave.
const FIRST_SPAWN_DELAY: float = 2.0

## Seconds between a cleared wave and the next one.
const WAVE_REST: float = 5.0

## Small enemies of the first wave, and how many more each further wave brings, up to MAX_MINIONS.
const WAVE_MINIONS: int = 5
const WAVE_MINIONS_GROWTH: int = 2
const MAX_MINIONS: int = 50

## Word carriers of the first wave; every second wave brings one more, up to MAX_CARRIERS. Each drops a word, so
## they are what a run lives on: their words have to outweigh the shots the wave costs.
const WAVE_CARRIERS: int = 4
const MAX_CARRIERS: int = 14

## The runs that explain the basics in their first waves' banners (B-1050); later runs show the plain notes.
const INTRO_RUNS: int = 2

## The special enemies join later, so the first waves stay simple. From RUNNER_FROM on every RUNNER_EVERY-th small
## enemy is a runner, from SHIELD_FROM on every SHIELD_EVERY-th carrier bears a shield, and from HEALER_FROM on a
## healer marches in the middle - one more every HEALER_MORE_EVERY waves, at most MAX_HEALERS.
const RUNNER_FROM: int = 3
const RUNNER_EVERY: int = 3
const SHIELD_FROM: int = 4
const SHIELD_EVERY: int = 3
const HEALER_FROM: int = 6
const HEALER_MORE_EVERY: int = 6
const MAX_HEALERS: int = 3

## Every n-th wave ends with a boss.
const BOSS_EVERY: int = 5

## Within a wave the enemies follow each other at the map's interval times WAVE_INTERVAL_START, shrinking by
## WAVE_INTERVAL_RAMP per wave down to the floor factor.
const WAVE_INTERVAL_START: float = 0.6
const WAVE_INTERVAL_RAMP: float = 0.03
const WAVE_INTERVAL_FLOOR: float = 0.25

## Enemies get faster by this per wave, by at most MAX_SPEED_RAMP.
const WAVE_SPEED_RAMP: float = 0.06
const MAX_SPEED_RAMP: float = 1.6

## The token group a server that does not name one is assumed to use (see [member TowerRun.token_group]).
const DEFAULT_TOKEN_GROUP: int = 6

## Drops come from this many tokens at the front of the pool's queue (of the asked groups first, see [TokenPool]).
const DROP_WINDOW: int = 8

## With this many words lying on the field outside the store, a carrier drops golden sparks and SPARK_POINTS instead
## of another word: the field stays clear, and the player is not buried under words he cannot use yet.
const MAX_LOOSE_WORDS: int = 6
const SPARK_POINTS: int = 20

## The summed word value a tower needs for its second level; see [method TowerLevel.needed].
const LEVEL_STEP: int = 4

## The value of a word the server did not rate (an older server): the middle of 1 (well learned) to 3 (new).
const DEFAULT_WORD_VALUE: int = 2

## Points: per value point of a correct word, per level a tower reaches (times the level), per cleared wave (times
## its number).
const WORD_POINTS: int = 50
const LEVEL_POINTS: int = 100
const WAVE_POINTS: int = 100

## The skeleton coins of a run (B-1042, decisions of the father 2026-12-14): every run starts with PURSE_START, a
## correct word brings WORD_COINS and a kill the enemy's points divided by KILL_COIN_DIVISOR (at least one coin). The
## coins stay in the run - the server never hears of them - and buy tower upgrades at UPGRADE_PRICE each.
const PURSE_START: int = 100
const WORD_COINS: int = 10
const KILL_COIN_DIVISOR: int = 10
const UPGRADE_PRICE: int = 60

## A tower holds at most this many of the upgrades (decision 6, B-1042): two of three, so nobody builds everything.
const MAX_UPGRADES: int = 2

## A run needs this many correct words before its points can stand as a record (B-1043): a run of shooting alone
## must not be celebrated.
const RECORD_MIN_WORDS: int = 5

## A cleared wave repairs this many of the castle's lives.
const WAVE_REPAIR: int = 1

## The app reports the foreground play time about this often (B-851: the server clamps each beat).
const BEAT_INTERVAL: float = 15.0


## What one shot of a tower costs in ammo during [param wave] (1 up to [constant AMMO_COST_EVERY] - 1, then more).
@warning_ignore("integer_division")
static func shot_cost(wave: int) -> int:
	return 1 + maxi(0, wave) / AMMO_COST_EVERY
