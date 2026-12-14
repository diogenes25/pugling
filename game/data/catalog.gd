class_name Catalog
extends Object
## The lists the game picks from. A new map, tower type or enemy is a resource under data/ plus its entry here.

## The maps, in the order of the map chooser.
const LEVELS: Array[LevelDef] = [
	preload("res://data/lichtung.tres"),
	preload("res://data/flussfurt.tres"),
	preload("res://data/burgberg.tres"),
	preload("res://data/schlucht.tres"),
]

## The tower every spot gets: it starts as a wooden tower and grows through its ranks.
const TOWER: TowerKind = preload("res://data/tower.tres")

## What a tower can buy with the run's skeleton coins (B-1042), in the order the buttons show them.
const UPGRADES: Array[TowerUpgrade] = [
	preload("res://data/upgrade_range.tres"),
	preload("res://data/upgrade_rapid.tres"),
	preload("res://data/upgrade_double.tres"),
]

## The castle as a tower: arrows without end, fire arrows later, its model stays the castle.
const CASTLE_TOWER: TowerKind = preload("res://data/castle_tower.tres")

## The bolt of the hero's crossbow: flies straight where he aims, two hit points (see Balance.HERO_CHARGES).
const HERO_BOLT: ProjectileKind = preload("res://data/hero_bolt.tres")

## The hero's skins; the first one is the free knight every child has. The server keeps what a skin costs and who
## owns it, by [member HeroSkin.id].
const SKINS: Array[HeroSkin] = [
	preload("res://data/skin_knight.tres"),
	preload("res://data/skin_red.tres"),
	preload("res://data/skin_gold.tres"),
	preload("res://data/skin_shadow.tres"),
]

## The common skeleton: quick and weak, worth points only.
const MINION: EnemyKind = preload("res://data/minion.tres")

## The armoured skeleton: slower, takes twice the hits, and carries a word.
const WARRIOR: EnemyKind = preload("res://data/warrior.tres")

## The runner: tiny, very quick and gone with one hit - it tests whether the towers still have shots.
const RUNNER: EnemyKind = preload("res://data/runner.tres")

## The shield bearer: a word carrier whose armour takes one off every hit, so strong towers matter.
const SHIELD: EnemyKind = preload("res://data/shield.tres")

## The healer: mends the enemies around it, so it is worth shooting first.
const HEALER: EnemyKind = preload("res://data/healer.tres")

## The giant that closes every fifth wave: slow, very tough, drops three words.
const BOSS: EnemyKind = preload("res://data/boss.tres")


## The skin with the given id, or the free knight when the id is unknown. (It lives here and not on [HeroSkin]: a
## resource script that names the catalog which preloads its own resources does not finish loading.)
static func skin(id: String) -> HeroSkin:
	for candidate: HeroSkin in SKINS:
		if candidate.id == id:
			return candidate
	return SKINS[0]
