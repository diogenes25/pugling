#!/bin/bash
# The red probe for every rule test: falsifies one rule at a time, runs the tests and demands that the named case
# turns red - a case that stays green proves nothing. Every file is restored afterwards and the suite must be green.
# Usage (Git Bash, from game/):  GODOT=/path/to/godot_console.exe tests/rote_probe.sh
set -u
cd "$(dirname "$0")/.."
: "${GODOT:?set GODOT to the Godot console binary}"

# case | file | sed expression that falsifies the rule. The falsified file must still compile: with warnings as
# errors an unused variable stops the whole suite from loading, which is red in the wrong place.
PROBES='
test_a_run_starts_with_one_hundred_coins|data/balance.gd|s/PURSE_START: int = 100/PURSE_START: int = 90/
test_a_kill_brings_a_tenth_of_its_points_and_never_less_than_one_coin|core/run_purse.gd|s/return maxi(1, kind.points/return maxi(0, kind.points/
test_a_kill_brings_a_tenth_of_its_points_and_never_less_than_one_coin|data/balance.gd|s/KILL_COIN_DIVISOR: int = 10/KILL_COIN_DIVISOR: int = 5/
test_a_negative_gain_takes_nothing_away|core/run_purse.gd|s/var gain := maxi(0, amount)/var gain := amount/
test_a_purse_may_be_emptied_to_the_last_coin|core/run_purse.gd|s/return coins >= price/return coins > price/
test_a_purse_too_light_for_the_price_keeps_everything|core/run_purse.gd|s/if price < 0 or not can_afford(price):/if price < 0:/
test_an_upgrade_costs_sixty_coins_and_the_tower_holds_it|data/balance.gd|s/UPGRADE_PRICE: int = 60/UPGRADE_PRICE: int = 50/
test_a_purse_under_the_price_buys_nothing_and_loses_nothing|core/upgrade_shop.gd|s/if not purse.can_afford(Balance.UPGRADE_PRICE):/if false:/
test_a_purse_of_exactly_the_price_buys|core/upgrade_shop.gd|s/if not purse.can_afford(Balance.UPGRADE_PRICE):/if purse.coins <= Balance.UPGRADE_PRICE:/
test_an_upgrade_is_bought_once_per_tower|core/upgrade_shop.gd|s/if bought.has(option):/if false:/
test_a_tower_holds_two_of_the_three_and_a_third_is_refused_for_free|data/balance.gd|s/MAX_UPGRADES: int = 2/MAX_UPGRADES: int = 3/
test_the_range_upgrade_stretches_the_reach_by_thirty_percent|data/upgrade_range.tres|s/range_factor = 1.3/range_factor = 1.5/
test_rapid_fire_shortens_the_pause_between_shots_to_seven_tenths|data/upgrade_rapid.tres|s/interval_factor = 0.7/interval_factor = 0.8/
test_the_double_arrow_adds_one_arrow_to_every_shot|data/upgrade_double.tres|s/extra_volley = 1/extra_volley = 2/
test_no_upgrade_makes_a_shot_cheaper_in_ammunition|core/upgrade_shop.gd|s/return Balance.shot_cost(wave) \* (1 + arrows(0, bought))/return Balance.shot_cost(wave)/
test_a_tower_reads_its_reach_and_pause_from_its_upgrades|combat/tower.gd|s/return UpgradeShop.interval(current().shot_interval, bought)/return current().shot_interval/
test_the_double_arrow_never_stretches_a_run_past_the_ammunition_the_words_bring|tests/test_balance.gd|s/ammo\[tower\].use(Balance.shot_cost(number) \* arrows)/ammo[tower].use(Balance.shot_cost(number))/
test_a_store_grows_by_one_free_place_and_keeps_its_held_books_on_their_places|core/word_store.gd|s/^\tplaces += 1$/\tplaces += 2/
test_a_store_stops_growing_at_six_places_where_the_ring_still_fits_its_circle|data/balance.gd|s/STORE_MAX_SLOTS: int = 6/STORE_MAX_SLOTS: int = 7/
test_a_tap_shows_the_end_value_at_once|core/count_up.gd|s/if skipped or elapsed >= DURATION:/if elapsed >= DURATION:/
test_it_is_between_zero_and_the_target_half_way|core/count_up.gd|s/return int(round(target \* (1.0 - (1.0 - t) \* (1.0 - t))))/return int(round(target * t * 0.0))/
test_it_never_overshoots|core/count_up.gd|s/elapsed >= DURATION:/false:/
test_the_last_round_of_ammunition_pays_no_extra_arrow|core/upgrade_shop.gd|s|(ammo_left - Balance.shot_cost(wave)) / Balance.shot_cost(wave)|ammo_left / Balance.shot_cost(wave)|
test_the_first_mode_takes_the_skeleton_furthest_along_the_road|core/target_mode.gd|s/^\treturn a.remaining < b.remaining$/\treturn a.remaining > b.remaining/
test_the_last_mode_takes_the_skeleton_that_has_just_come|core/target_mode.gd|s/return a.remaining > b.remaining$/return a.remaining < b.remaining/
test_the_nearest_mode_takes_the_skeleton_closest_to_the_tower|core/target_mode.gd|s/return a.distance < b.distance/return a.distance > b.distance/
test_the_strongest_mode_takes_the_most_hit_points|core/target_mode.gd|s/return a.hp > b.hp/return a.hp < b.hp/
test_a_tie_goes_to_the_skeleton_furthest_along|core/target_mode.gd|s/if a.distance != b.distance:/if true:/
test_the_button_cycles_through_the_four_modes_and_back|core/target_mode.gd|s/% TITLES.size()/% 3/
test_the_game_double_asks_level_plus_two_words_and_five_points_for_each|autoload/fake_api.gd|s/^\treturn level + 2$/\treturn level * 0 + 4/
test_every_rank_stays_reachable_when_each_rise_costs_a_word_more|autoload/fake_api.gd|s/^\treturn level + 2$/\treturn level * 0 + 1/
test_the_game_double_asks_level_plus_two_words_and_five_points_for_each|autoload/fake_api.gd|s/^\treturn words_needed(level) \* 5$/\treturn words_needed(level) * 0 + 20/
test_a_tower_starts_with_sixteen_shots_and_a_wrong_word_costs_three|data/balance.gd|s/START_AMMO: int = 16/START_AMMO: int = 15/
test_a_correct_word_adds_eight_shots_plus_two_per_value_point|core/tower_ammo.gd|s/Balance.REFILL_PER_VALUE \* value/Balance.REFILL_PER_VALUE/
test_a_run_fed_with_every_word_keeps_its_towers_stocked_for_twenty_waves|data/balance.gd|s/REFILL_AMMO: int = 8/REFILL_AMMO: int = 2/
test_a_run_without_words_clears_the_first_wave_and_runs_dry_in_the_second|data/balance.gd|s/START_AMMO: int = 16/START_AMMO: int = 30/
test_the_words_of_the_first_wave_outweigh_the_shots_of_the_second|data/balance.gd|s/REFILL_PER_VALUE: int = 2/REFILL_PER_VALUE: int = 0/
test_a_penalty_never_drives_the_ammo_below_zero|core/tower_ammo.gd|s/count = maxi(0, count - Balance.WRONG_PENALTY)/count = count - Balance.WRONG_PENALTY/
test_three_shots_or_fewer_count_as_low|core/tower_ammo.gd|s/count <= Balance.WRONG_PENALTY/count < Balance.WRONG_PENALTY/
test_only_correct_words_count_towards_the_goal|core/run_tally.gd|s/if was_correct:/if was_correct or true:/
test_the_castle_falls_with_the_tenth_skeleton|core/run_tally.gd|s/return lives <= 0/return lives <= 1/
test_the_summary_keeps_the_words_the_run_reports_are_read_by|core/run_tally.gd|s/Heldentreffer %d/Treffer des Helden %d/
test_a_hero_alone_cannot_hold_the_waves_even_walking_along_every_skeleton|data/balance.gd|s/HERO_SWING_INTERVAL: float = 1.6/HERO_SWING_INTERVAL: float = 0.7/
test_a_hero_alone_cannot_hold_the_waves_even_walking_along_every_skeleton|data/balance.gd|s/HERO_MELEE_DAMAGE: int = 2/HERO_MELEE_DAMAGE: int = 3/
test_a_repair_gives_lives_back_but_never_more_than_ten|core/run_tally.gd|s/lives = mini(Balance.CASTLE_LIVES, lives + amount)/lives = lives + amount/
test_the_first_wave_starts_after_two_seconds|data/balance.gd|s/FIRST_SPAWN_DELAY: float = 2.0/FIRST_SPAWN_DELAY: float = 1.0/
test_a_wave_grows_by_two_minions_and_a_carrier_every_second_wave|data/balance.gd|s/WAVE_MINIONS_GROWTH: int = 2/WAVE_MINIONS_GROWTH: int = 3/
test_carriers_march_spread_among_the_minions|core/wave_plan.gd|s/(result.size() + 1) % every == 0/(result.size() + 1) % (every * 100) == 0/
test_every_fifth_wave_ends_with_a_boss|data/balance.gd|s/BOSS_EVERY: int = 5/BOSS_EVERY: int = 4/
test_the_next_wave_waits_until_the_field_is_clear_and_rests_five_seconds|data/balance.gd|s/WAVE_REST: float = 5.0/WAVE_REST: float = 4.0/
test_enemies_follow_closer_from_wave_to_wave_down_to_a_floor|data/balance.gd|s/WAVE_INTERVAL_FLOOR: float = 0.25/WAVE_INTERVAL_FLOOR: float = 0.2/
test_enemies_get_faster_and_tougher_with_the_wave|data/balance.gd|s/MAX_SPEED_RAMP: float = 0.8/MAX_SPEED_RAMP: float = 1.0/
test_several_paths_take_turns|core/wave_plan.gd|s/spawn.path = spawned % _paths/spawn.path = 0/
test_a_tower_gains_its_second_level_at_four_value_points|data/balance.gd|s/LEVEL_STEP: int = 4/LEVEL_STEP: int = 3/
test_every_level_costs_one_step_more_than_the_one_before|core/tower_level.gd|s|current \* (current + 1) / 2|current|
test_a_new_word_lifts_a_tower_faster_than_a_well_learned_one|core/tower_level.gd|s/^\tpower += value$/\tpower += 1 + value * 0/
test_one_big_word_can_lift_a_tower_two_levels_and_reports_it_once|core/tower_level.gd|s/^\twhile total() >= _threshold(level):$/\tif total() >= _threshold(level):/
test_every_level_adds_one_damage|core/tower_level.gd|s/^\treturn level - 1$/\treturn level/
test_the_progress_runs_from_the_last_threshold_to_the_next|core/tower_level.gd|s/var from := 0 if level == 1 else _threshold(level - 1)/var from := 0 * level/
test_a_kill_pays_what_the_enemy_is_worth|core/run_score.gd|s/_kill_points += kind.points/_kill_points += 10 + kind.points * 0/
test_a_new_word_pays_three_times_a_well_learned_one|core/run_score.gd|s/_word_points += Balance.WORD_POINTS \* value/_word_points += Balance.WORD_POINTS + value * 0/
test_a_tower_level_pays_a_hundred_times_the_level|core/run_score.gd|s/_level_points += Balance.LEVEL_POINTS \* level/_level_points += Balance.LEVEL_POINTS + level * 0/
test_a_cleared_wave_pays_a_hundred_times_its_number_and_reports_the_bonus|core/run_score.gd|s/var bonus := Balance.WAVE_POINTS \* number/var bonus := Balance.WAVE_POINTS + number * 0/
test_the_summary_lines_add_up_to_the_total|core/run_score.gd|s/Line.new("Turm-Aufstiege", tower_levels, _level_points)/Line.new("Turm-Aufstiege", tower_levels, 0 * _level_points)/
test_every_token_drops_once_until_it_comes_back|core/token_pool.gd|s/^\t_out\[id\] = true$/\tpass/
test_returning_a_token_twice_does_not_double_it|core/token_pool.gd|/^func give_back/,/^func consume/ s/if not _out.erase(id):/if not _out.erase(id) and false:/
test_drops_come_from_the_first_eight_of_the_queue|data/balance.gd|s/DROP_WINDOW: int = 8/DROP_WINDOW: int = 40/
test_a_wrongly_given_token_goes_back_to_its_old_place|core/token_pool.gd|s/_rank\[_queue\[at\]\] < _rank\[id\]/false/
test_a_correctly_given_token_queues_up_again_behind_all_others|core/token_pool.gd|/^func consume/,$ s/^\t_rank\[id\] = _next_rank$/\tpass/
test_a_drop_comes_from_the_groups_the_towers_ask_for|core/token_pool.gd|s/\tif not fitting.is_empty():/\tif fitting.size() > 999:/
test_drops_from_the_asked_groups_fit_a_tower_more_often_than_drops_from_the_front|core/token_pool.gd|s/\tif not fitting.is_empty():/\tif fitting.size() > 999:/
test_without_a_waiting_word_of_the_asked_groups_the_drop_comes_from_the_front|core/token_pool.gd|s/var index := _random.randi_range(0, mini(Balance.DROP_WINDOW, _queue.size()) - 1)/var index := _queue.size() - 1/
test_a_run_names_the_group_of_every_meaning|data/tower_run.gd|s|target.group = run.towers.size() / run.token_group|target.group = 0 * run.towers.size() / run.token_group|
test_golden_sparks_pay_twenty_each_and_show_as_their_own_line|data/balance.gd|s/SPARK_POINTS: int = 20/SPARK_POINTS: int = 25/
test_a_dropped_word_lasts_thirty_seconds|data/balance.gd|s/TOKEN_LIFETIME: float = 30.0/TOKEN_LIFETIME: float = 31.0/
test_a_laid_word_lasts_sixty_seconds|data/balance.gd|s/LAID_LIFETIME: float = 60.0/LAID_LIFETIME: float = 90.0/
test_a_stored_word_never_expires_and_never_blinks|words/word_book.gd|s/\t\t\treturn INF/\t\t\treturn 300.0/
test_dropped_and_laid_words_blink_during_their_last_five_seconds|words/word_book.gd|s/return age > lifetime_of(keep) - Balance.TOKEN_BLINK_WARNING/return age > Balance.TOKEN_LIFETIME - Balance.TOKEN_BLINK_WARNING/
test_a_run_starts_with_four_store_places|data/balance.gd|s/STORE_SLOTS: int = 4/STORE_SLOTS: int = 8/
test_a_full_store_takes_nothing_more_and_a_freed_place_takes_again|core/word_store.gd|s/return at.distance_to(center) <= Balance.STORE_RADIUS and _held.has(null)/return at.distance_to(center) <= Balance.STORE_RADIUS/
test_a_full_store_takes_nothing_more_and_a_freed_place_takes_again|core/word_store.gd|s/_held\[book.slot\] = null/pass/
test_the_places_stand_evenly_on_a_ring_around_the_tent_whatever_their_number|core/word_store.gd|s/return maxf(RING_MIN, gap \/ (2.0 \* sin(PI \/ slots)))/return RING_MIN + gap * 0.0/
test_every_map_has_its_store_on_the_free_spot_nearest_to_its_middle|data/lichtung.tres|s/^store_spot = Vector2(22.5, 15.5)/store_spot = Vector2(20.5, 15.5)/
test_every_map_has_its_store_on_the_free_spot_nearest_to_its_middle|data/schlucht.tres|s/^store_spot = Vector2(24, 20.5)/store_spot = Vector2(16.5, 25)/
test_a_store_spot_on_or_beside_a_road_is_not_free|world/store_place.gd|s/< Balance.STORE_RADIUS + ROAD_CLEARANCE:/< 0.0:/
test_five_kills_add_one_point_of_power|data/balance.gd|s/KILLS_PER_POWER: int = 5/KILLS_PER_POWER: int = 4/
test_kills_alone_never_open_the_stone_tower|data/rank_stone.tres|s/^min_words = 2/min_words = 0/
test_a_rank_needs_its_level_and_its_correct_words|data/tower_kind.gd|s/ and level.words >= ranks\[i\].min_words//
test_a_rank_needs_its_level_and_its_correct_words|data/rank_master.tres|s/^from_level = 8/from_level = 7/
test_the_ranks_shoot_arrows_then_stones_then_fire_then_fire_that_burns_around|data/rank_catapult.tres|s/^shot_interval = 1.5/shot_interval = 1.0/
test_the_ranks_shoot_arrows_then_stones_then_fire_then_fire_that_burns_around|data/master_boulder.tres|s/^splash = 2.0/splash = 0.0/
test_the_castle_never_spends_or_loses_a_shot|core/tower_ammo.gd|/^func use/,/^func refill_size/ s/\tif not unlimited:/\tif true:/
test_the_castle_never_spends_or_loses_a_shot|core/tower_ammo.gd|s/return not unlimited and count <= 0/return count <= 0/
test_the_castle_needs_twice_the_power_for_every_level|data/balance.gd|s/CASTLE_LEVEL_FACTOR: int = 2/CASTLE_LEVEL_FACTOR: int = 1/
test_a_wrong_word_takes_back_progress_but_never_a_level|core/tower_level.gd|s/var lost := mini(value, total() - _threshold(level - 1))/var lost := value/
test_the_castle_shoots_arrows_then_fire_arrows_then_two_at_once|data/castle_double.tres|s/^volley = 2/volley = 1/
test_the_castle_alone_falls_early_and_does_not_carry_the_hero_further|data/castle_arrows.tres|s/^shot_interval = 2.0/shot_interval = 1.2/
test_the_next_step_is_the_first_one_not_reached_yet|core/trophy_path.gd|s/if total < step.trophies:/if total <= step.trophies:/
test_reached_counts_the_steps_at_or_below_the_total|core/trophy_path.gd|s/if total >= step.trophies:/if total > step.trophies:/
test_the_progress_runs_from_the_last_reached_step_to_the_next|core/trophy_path.gd|s/var from := 0 if done == 0 else steps\[done - 1\].trophies/var from := 0 * done/
test_every_hero_level_costs_one_step_more_than_the_one_before|data/balance.gd|s/HERO_LEVEL_STEP: int = 30/HERO_LEVEL_STEP: int = 25/
test_the_level_follows_the_trophies|core/hero_level.gd|s/while trophies >= needed(level + 1):/while trophies > needed(level + 1):/
test_the_way_to_the_next_level_runs_from_zero_to_one|core/hero_level.gd|s/return float(trophies - needed(level)) \//return float(trophies) \//
test_a_higher_level_swings_a_little_quicker_down_to_a_floor|data/balance.gd|s/HERO_RELOAD_FLOOR: float = 0.8/HERO_RELOAD_FLOOR: float = 0.7/
test_every_fourth_level_adds_one_damage_to_the_heros_stroke|data/balance.gd|s/HERO_DAMAGE_EVERY: int = 4/HERO_DAMAGE_EVERY: int = 3/
test_armour_swallows_its_share_of_every_hit_but_never_all_of_it|core/enemy_rules.gd|s/return maxi(1, damage - armor)/return maxi(0, damage - armor)/
test_a_healer_never_mends_beyond_the_hit_points_an_enemy_came_with|core/enemy_rules.gd|s/return mini(max_hp, hp + amount)/return hp + amount/
test_runners_take_every_third_small_place_from_the_third_wave_on|data/balance.gd|s/RUNNER_FROM: int = 3/RUNNER_FROM: int = 2/
test_every_third_carrier_bears_a_shield_from_the_fourth_wave_on_and_still_carries_a_word|data/shield.tres|s/^drops = 1/drops = 0/
test_a_healer_marches_in_the_middle_from_the_sixth_wave_on_up_to_three|core/wave_plan.gd|s|result.insert(result.size() / 2, healer)|result.insert(0, healer)|
test_a_plan_without_special_kinds_sends_none|core/wave_plan.gd|s/if runner != null and number >= Balance.RUNNER_FROM/if number >= Balance.RUNNER_FROM/
test_the_special_enemies_do_not_starve_a_fed_run|data/shield.tres|s/^armor = 1/armor = 9/
test_a_started_cooldown_holds_until_its_time_has_passed|core/cooldown.gd|s/_left = seconds/_left = seconds * 0.0/
test_no_exported_packed_array_defaults_to_an_array_literal|data/level_def.gd|s/tower_spots: PackedVector2Array = PackedVector2Array()/tower_spots: PackedVector2Array = []/
test_every_point_across_the_screen_belongs_to_exactly_one_stick|ui/touch_stick.gd|s/const LEFT_SHARE: float = AimStick.RIGHT_FROM/const LEFT_SHARE: float = 0.45/
test_a_new_finger_on_the_right_takes_over_a_hanging_one|ui/aim_stick.gd|s/^\t\t\tvar took_over := _finger >= 0$/\t\t\tif _finger >= 0:\n\t\t\t\treturn "belegt"\n\t\t\tvar took_over := false/
test_a_thumb_just_beside_a_button_aims|ui/aim_stick.gd|s/if button.has_point(point):/if button.grow(8).has_point(point):/
test_the_bottom_buttons_leave_one_button_width_free_beside_the_aim_corner|ui/aim_stick.gd|s/return screen_width - CORNER - button_width/return screen_width - CORNER - button_width * 0/
test_a_turned_away_finger_names_its_reason|ui/aim_stick.gd|s/return "Knopf"/return "Taste"/
test_a_canceled_touch_fires_nothing_and_frees_the_stick|ui/aim_stick.gd|s/elif touch.index == _finger and touch.canceled:/elif touch.index == _finger and touch.canceled and false:/
test_a_tap_on_a_button_in_the_left_half_does_not_walk|ui/touch_stick.gd|s/and not (blocked.is_valid() and blocked.call(touch.position)):/and not (false and blocked.call(touch.position)):/
test_a_run_starts_with_one_word_and_steps_up_at_fifty_two_hundred_and_five_hundred|data/balance.gd|s/CARRY_STEPS: Array\[int\] = \[50, 200, 500\]/CARRY_STEPS: Array[int] = [50, 250, 500]/
test_he_never_carries_more_than_four_words|core/carry_strength.gd|s/return 1 + Balance.CARRY_STEPS.size()/return 2 + Balance.CARRY_STEPS.size()/
test_adding_kill_points_reports_each_new_step_once|core/carry_strength.gd|s/return words() > before/return words() >= before/
test_the_progress_runs_from_the_last_step_to_the_next|core/carry_strength.gd|s/var from := 0 if words() == 1 else Balance.CARRY_STEPS\[words() - 2\]/var from := 0/
test_the_same_material_and_colour_share_one_tinted_copy|world/models.gd|s/^\tif not _tints.has(key):$/\tif not _tints.has(key) or true:/
test_a_colour_brighter_than_white_gets_its_own_copy|world/models.gd|s/var_to_str(color)\]/color.to_html()]/
test_a_sign_on_a_free_spot_stays_where_it_belongs|ui/label_layout.gd|s/^\tvar spot := start$/\tvar spot := Rect2(start.position + Vector2(0, -STEP), start.size)/
test_at_the_same_distance_above_and_below_a_sign_moves_up|ui/label_layout.gd|s/\[Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT\]/[Vector2.DOWN, Vector2.UP, Vector2.LEFT, Vector2.RIGHT]/
test_two_signs_on_one_spot_end_up_apart_the_later_one_on_the_nearer_side|ui/label_layout.gd|s/var moved := Rect2(start.position + way \* shift, start.size)/var moved := Rect2(start.position + way * (REACH - shift), start.size)/
test_a_sign_never_lands_on_what_is_blocked|ui/label_layout.gd|s/^\t\tif padded.intersects(other):$/\t\tif padded.intersects(other) and other.size.x > 1000:/
test_a_sign_under_the_top_edge_moves_down_instead|ui/label_layout.gd|s/^\treturn _screen.encloses(rect)$/\treturn _screen.encloses(rect) or true/
test_a_sign_sticking_out_of_the_screen_is_pulled_back|ui/label_layout.gd|s/^\tvar start := _inside(rect)$/\tvar start := rect/
test_a_sign_with_no_free_spot_in_reach_stays_put_and_counts_as_overlap|ui/label_layout.gd|s/if (_signs\[i\] or _signs\[j\]) and/if (_signs[i] and _signs[j]) and/
test_blocked_rects_on_each_other_are_no_overlap_of_the_signs|ui/label_layout.gd|s/if (_signs\[i\] or _signs\[j\]) and/if (_signs[i] or _signs[j] or i >= 0) and/
test_a_sign_caught_between_the_top_edge_and_a_tall_list_moves_sideways|ui/label_layout.gd|s/\[Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT\]/[Vector2.UP, Vector2.DOWN]/
test_the_signs_are_the_placed_rects_without_the_blocked_ones|ui/label_layout.gd|s/^\t\tif _signs\[i\]:$/\t\tif _signs[i] or i >= 0:/
'

run_tests() {
	"$GODOT" --headless --path . --script res://tests/run_tests.gd 2>&1
}

bad=0
count=0
while IFS='|' read -r case file expr; do
	[ -z "$case" ] && continue
	# PROBE_ONLY=<regex> runs just the probes whose case name matches (for working on one rule).
	[ -n "${PROBE_ONLY:-}" ] && ! echo "$case" | grep -q -E "$PROBE_ONLY" && continue
	count=$((count + 1))
	cp "$file" "$file.probe-backup"
	sed -i "$expr" "$file"
	if cmp -s "$file" "$file.probe-backup"; then
		echo "BROKEN  $case: the probe changed nothing in $file"
		bad=$((bad + 1))
	else
		out=$(run_tests)
		red=$(echo "$out" | grep -c '^FAIL')
		if echo "$out" | grep -q "^FAIL  $case:"; then
			echo "red     $case ($red red in total)"
		else
			echo "GREEN   $case stays green against: $expr"
			bad=$((bad + 1))
		fi
	fi
	# cp gives the file a new time stamp, so nothing can mistake the restored rule for the probe.
	cp "$file.probe-backup" "$file"
	rm "$file.probe-backup"
done <<< "$PROBES"

final=$(run_tests | tail -1)
echo "$count probes, $bad without a red case; restored suite: $final"
[ "$bad" -eq 0 ] && [[ "$final" == *", 0 failed" ]]
