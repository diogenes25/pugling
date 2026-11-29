class_name HeroShot
extends RefCounted
## What a bolt of the hero's crossbow takes (wish of the father, 2026-11-28): an aimed shot more than a tap that aims
## for him, and the further an aimed bolt flew, the more - a long shot is harder and counts more. Even the shortest
## aimed shot beats the tap.


## Hit points a bolt takes: [param aimed] by the thumb or a tap, after flying [param flown] units, from a hero of
## [param level] (see [method HeroLevel.damage_bonus]).
static func damage(aimed: bool, flown: float, level: int) -> int:
	var base := Balance.HERO_AIMED_DAMAGE if aimed else Balance.HERO_AUTO_DAMAGE
	return base + (range_bonus(flown) if aimed else 0) + HeroLevel.damage_bonus(level)


## Extra hit points an aimed bolt earns by its flight: one more for every [constant Balance.HERO_RANGE_STEP] units.
static func range_bonus(flown: float) -> int:
	return int(floor(flown / Balance.HERO_RANGE_STEP))


## A hit that earned at least one point by its flight: the game cheers it as a long shot.
static func long_shot(aimed: bool, flown: float) -> bool:
	return aimed and range_bonus(flown) > 0
