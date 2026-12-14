class_name RunPurse
extends RefCounted
## The skeleton coins of one run (B-1042): a currency that lives and dies with the run - it starts at
## [constant Balance.PURSE_START], kills and correct words fill it, upgrades empty it. The server never sees it and it
## never reaches the coins and gems of the account.

## What the run holds now.
var coins: int = Balance.PURSE_START

## Everything the run earned, the start purse not counted.
var earned: int = 0

## Everything the run spent.
var spent: int = 0


## The coins a defeated enemy of this kind brings: its points over [constant Balance.KILL_COIN_DIVISOR], at least one.
@warning_ignore("integer_division")
static func kill_coins(kind: EnemyKind) -> int:
	return maxi(1, kind.points / Balance.KILL_COIN_DIVISOR)


## Puts [param amount] coins into the purse; returns the amount.
func earn(amount: int) -> int:
	var gain := maxi(0, amount)
	coins += gain
	earned += gain
	return gain


## Whether the purse holds [param price] coins.
func can_afford(price: int) -> bool:
	return coins >= price


## Takes [param price] coins out; false, and nothing taken, when the purse holds less.
func spend(price: int) -> bool:
	if price < 0 or not can_afford(price):
		return false
	coins -= price
	spent += price
	return true
