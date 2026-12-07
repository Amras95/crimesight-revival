"""The AI's special orders (server/ai.py): when each side uses them and that they are built right."""
import random
import unittest

import _paths  # noqa: F401
import ai
import match

M = match
BOX, BOX_SQ = 50, 33          # a found fuse box (furniture 50) on square x3 z3
DIFFS = ("normal", "hard", "expert", "nightmare")


def room_of(x, z):
    return (x // 3) * 2 + z // 3          # four 3x3 rooms


def ref(pos, armed=(), dark=False, turn=3, reach=3, furniture=None, flags=None):
    """Turn data like the game's: pos = {character: (x, z)} on a 6x6 floor; each character reaches every square
    up to 'reach' away. furniture = {square: furniture id}. flags: {character: {flag: value}}."""
    furniture = {BOX_SQ: BOX} if furniture is None else furniture
    ids = sorted(pos)

    def d(a, b):
        return max(abs(a[0] - b[0]), abs(a[1] - b[1]))

    def grid(x, z):
        g = {"gridId": x * 10 + z, "roomId": room_of(x, z), "pawnDistance": [d((x, z), pos[q]) for q in ids]}
        if x * 10 + z in furniture:
            g["searchObjects"] = [{"index": 0, "id": furniture[x * 10 + z]}]
        return g
    pawns = []
    for q in ids:
        x, z = pos[q]
        p = {"pawnId": q, "uniqId": 100 + q, "gridId": x * 10 + z, "roomId": room_of(x, z),
             "isHaveWeapon": int(q in armed), "isTargetCandidate": 1, "isKillerCandidate": 1,
             "gridList": [grid(a, b) for a in range(6) for b in range(6) if d((a, b), (x, z)) <= reach],
             "pawnList": [{"pawnId": o, "distance": d(pos[o], (x, z))} for o in ids if o != q]}
        p.update((flags or {}).get(q, {}))
        pawns.append(p)
    return {"turn": turn, "isBlack": int(dark), "pawns": pawns}


def view(r, boxes=True, max_turn=10):
    v = ai.View(r)
    v.max_turn = max_turn
    if boxes:
        v.fuseboxes = {BOX: BOX_SQ}
        v.breakable = {} if boxes == "protected" else {BOX: BOX_SQ}
    return v


# killer 0 armed, two squares from target 1, who has company (2) in her room; 4 can walk to the fuse box
SCENE = {0: (0, 3), 1: (0, 1), 2: (1, 1), 3: (5, 0), 4: (3, 5), 5: (5, 5)}


class Blackout(unittest.TestCase):
    def moriarty(self, diff, r, seed, boxes=True, max_turn=10):
        orders, _ = ai.plan_moriarty(view(r, boxes, max_turn), 0, 0, 1, 2, diff, random.Random(seed),
                                     memory=ai.new_memory())
        return orders

    def boards(self, orders):
        return [o for o in orders if o["type"] == ai.BOARD]

    def test_moriarty_breaks_the_fuse_box_when_the_dark_helps(self):
        for diff in DIFFS:
            got = 0
            for seed in range(30):
                for o in self.boards(self.moriarty(diff, ref(SCENE, armed={0}), seed)):
                    got += 1
                    self.assertEqual((o["grid"], o["targetId"], o["isRun"]), (BOX_SQ, BOX, 0))
                    self.assertNotIn(o["pawnId"], (0, 1))      # never the killer or the target
            self.assertGreater(got, 10, diff)

    def test_no_blackout_without_a_reason(self):
        cases = {
            "already dark": dict(r=ref(SCENE, armed={0}, dark=True)),
            "unarmed killer": dict(r=ref(SCENE)),
            "no fuse box found": dict(r=ref(SCENE, armed={0}), boxes=False),
            "the fuse box is protected": dict(r=ref(SCENE, armed={0}), boxes="protected"),
            "last turn": dict(r=ref(SCENE, armed={0}, turn=10)),
            "target alone": dict(r=ref({0: (0, 3), 1: (0, 1), 2: (5, 0), 3: (5, 1), 4: (3, 5), 5: (5, 5)},
                                       armed={0}, reach=2)),
            "dark doesn't affect the target": dict(r=ref(SCENE, armed={0}, flags={1: {"isNoBlack": 1}})),
        }
        for name, kw in cases.items():
            for diff in DIFFS + ("easy",):
                for seed in range(10):
                    self.assertFalse(self.boards(self.moriarty(diff, seed=seed, **kw)), (name, diff))

    def test_one_fuse_box_one_breaker(self):
        # Moriarty plans first, then Irene with the same view: never two characters on the same fuse box
        for diff in DIFFS:
            for seed in range(20):
                v = view(ref(SCENE, armed={0}))
                rng = random.Random(seed)
                orders, _ = ai.plan_moriarty(v, 0, 0, 1, 2, diff, rng, memory=ai.new_memory())
                orders += ai.plan_irene(v, 1, 0, 1, diff, rng, taken={o["pawnId"] for o in orders},
                                        memory=ai.new_memory())
                self.assertLessEqual(len(self.boards(orders)), 1, (diff, seed))

    def test_easy_moriarty_never_breaks_it(self):
        for seed in range(30):
            self.assertFalse(self.boards(self.moriarty("easy", ref(SCENE, armed={0}), seed)))

    def test_irene_breaks_it_when_there_is_no_witness_to_lure(self):
        # the target's companion (2) is taken by Moriarty this turn: Irene goes for the fuse box
        for diff in ("normal", "hard", "expert", "nightmare"):
            got = 0
            for seed in range(20):
                orders = ai.plan_irene(view(ref(SCENE, armed={0})), 1, 0, 1, diff, random.Random(seed),
                                       taken={0, 2}, memory=ai.new_memory())
                got += sum(1 for o in orders if o["type"] == ai.BOARD and o["targetId"] == BOX)
            self.assertGreater(got, 5, diff)


class Repair(unittest.TestCase):
    def sherlock(self, diff, r, seed, boxes=True):
        return ai.plan_sherlock(view(r, boxes), 0, 3, diff, random.Random(seed), memory=ai.new_memory())

    def test_sherlock_fixes_it_in_the_dark(self):
        for diff in DIFFS:
            for seed in range(10):
                fix = [o for o in self.sherlock(diff, ref(SCENE, dark=True), seed) if o["type"] == ai.REPAIR]
                self.assertEqual(len(fix), 1, diff)
                self.assertEqual((fix[0]["grid"], fix[0]["targetId"]), (BOX_SQ, BOX))

    def test_trusted_ones_go_first(self):
        r = ref(SCENE, dark=True, flags={3: {"isKillerCandidate": 0}})
        for seed in range(10):
            fix = [o for o in self.sherlock("hard", r, seed) if o["type"] == ai.REPAIR]
            self.assertEqual(fix[0]["pawnId"], 3)

    def test_no_repair_with_light_without_a_fuse_box_or_on_easy(self):
        for seed in range(10):
            for diff in DIFFS:
                self.assertFalse([o for o in self.sherlock(diff, ref(SCENE), seed) if o["type"] == ai.REPAIR])
                self.assertFalse([o for o in self.sherlock(diff, ref(SCENE, dark=True), seed, boxes=False)
                                  if o["type"] == ai.REPAIR])
            self.assertFalse([o for o in self.sherlock("easy", ref(SCENE, dark=True), seed) if o["type"] == ai.REPAIR])


def items(**kinds):
    """itemList with items of those types: items(potion=7, food=3)."""
    types = {"food": ai.ITEM_FOOD, "potion": ai.ITEM_POTION, "spray": ai.ITEM_SPRAY}
    return {"itemList": [{"itemType": types[k], "itemId": v} for k, v in kinds.items()]}


class Care(unittest.TestCase):
    def sherlock(self, diff, r, seed, n=3):
        return ai.plan_sherlock(view(r, boxes=False), 0, n, diff, random.Random(seed), memory=ai.new_memory())

    def check(self, o, kind, patient, item, r):
        dest = next(p["gridId"] for p in r["pawns"] if p["pawnId"] == patient)
        self.assertEqual((o["type"], o["targetId"], o["itemId"], o["grid"]), (kind, 100 + patient, item, dest))

    def test_sherlock_heals_an_injured_target(self):
        r = ref(SCENE, flags={1: {"injureCount": 1}, 2: items(potion=7)})
        for diff in DIFFS:
            for seed in range(10):
                heal = [o for o in self.sherlock(diff, r, seed) if o["type"] == ai.POTION]
                self.assertEqual(len(heal), 1, diff)
                self.check(heal[0], ai.POTION, 1, 7, r)
                self.assertEqual(heal[0]["pawnId"], 2)

    def test_the_patient_is_told_to_stay(self):
        r = ref(SCENE, flags={1: {"injureCount": 1}, 2: items(potion=7)})
        for diff in DIFFS:
            stay = [o for o in self.sherlock(diff, r, 1) if o["pawnId"] == 1]
            self.assertEqual([(o["type"], o["grid"]) for o in stay], [(ai.MOVE, 1)], diff)

    def test_one_heals_itself(self):
        r = ref(SCENE, flags={3: dict(items(potion=7), injureCount=2)})
        heal = [o for o in self.sherlock("hard", r, 1) if o["type"] == ai.POTION]
        self.assertEqual(heal[0]["pawnId"], 3)
        self.check(heal[0], ai.POTION, 3, 7, r)

    def test_care_only_reaches_a_patient_who_stays(self):
        # the hungry act late in the turn: food sent to where they are going arrives before them
        r = ref(SCENE, flags={1: {"isHungry": 1}, 2: items(food=3)})
        v = view(r, boxes=False)
        here = v.here(1)["gridId"]
        away = next(g["gridId"] for g in v.grids(1) if g["gridId"] != here)
        rng = random.Random(1)
        self.assertEqual(ai.care_orders(v, 0, ai.FEED, [1], [2], [], {1: {"gridId": away}}, 3, rng), [])
        got = ai.care_orders(v, 0, ai.FEED, [1], [2], [1], {}, 3, rng)
        self.assertEqual([(o["pawnId"], o["type"], o["grid"]) for o in got], [(2, ai.FEED, here), (1, ai.MOVE, here)])

    def test_sherlock_feeds_a_hungry_one_without_food(self):
        r = ref(SCENE, flags={1: {"isHungry": 1}, 2: items(food=3)})
        for diff in DIFFS:
            feed = [o for o in self.sherlock(diff, r, 2) if o["type"] == ai.FEED]
            self.check(feed[0], ai.FEED, 1, 3, r)
        r = ref(SCENE, flags={1: dict(items(food=4), isHungry=1), 2: items(food=3)})
        self.assertFalse([o for o in self.sherlock("hard", r, 2) if o["type"] == ai.FEED])   # carries its own

    def test_sherlock_does_not_heal_a_suspect(self):
        r = ref(SCENE, flags={4: {"injureCount": 1}, 2: items(potion=7)})
        mem = ai.new_memory()
        mem["moriarty"].add(4)
        for diff in DIFFS:
            orders = ai.plan_sherlock(view(r, boxes=False), 0, 3, diff, random.Random(1), memory=mem)
            self.assertFalse([o for o in orders if o["type"] == ai.POTION], diff)

    def test_nobody_can_reach_nobody_is_healed(self):
        r = ref(SCENE, reach=1, flags={1: {"injureCount": 1}, 5: items(potion=7)})
        self.assertFalse([o for o in self.sherlock("hard", r, 1) if o["type"] == ai.POTION])

    def test_moriarty_heals_its_killer(self):
        # armed killer far from the target, only walking to it (it waits for the care); 4 carries the medicine
        pos = {0: (4, 4), 1: (0, 0), 2: (1, 1), 3: (5, 0), 4: (3, 5), 5: (0, 5)}
        r = ref(pos, armed={0}, flags={0: {"injureCount": 1}, 4: items(potion=9)})
        for diff in DIFFS:
            got = 0
            for seed in range(40):
                # a suspected killer: Sherlock won't heal it (unsuspected, Hard and above leave it to Sherlock)
                mem = ai.new_memory()
                mem["moved"][0], mem["ran"][0] = 4, 2
                orders, _ = ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, diff, random.Random(seed), memory=mem)
                for o in orders:
                    if o["type"] == ai.POTION:
                        got += 1
                        self.assertEqual((o["pawnId"], o["targetId"], o["itemId"]), (4, 100, 9))
                        killer = next((k for k in orders if k["pawnId"] == 0), None)
                        self.assertEqual(o["grid"], killer["grid"] if killer else 44)
            self.assertGreater(got, 1, diff)     # Hard and above often spend the orders elsewhere (framing, prediction)

    def test_moriarty_never_heals_others(self):
        r = ref(SCENE, armed={0}, flags={1: {"injureCount": 1}, 2: {"injureCount": 1}, 4: items(potion=9)})
        for diff in DIFFS + ("easy",):
            for seed in range(10):
                orders, _ = ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, diff, random.Random(seed),
                                             memory=ai.new_memory())
                self.assertFalse([o for o in orders if o["type"] == ai.POTION], diff)


class Spray(unittest.TestCase):
    def sprays(self, orders):
        return [o for o in orders if o["type"] == ai.SPRAY]

    def test_sherlock_sprays_a_clear_armed_suspect_next_to_a_target(self):
        # 4 is armed, very suspicious and two squares from 5; 3 carries a spray
        pos = {0: (0, 0), 1: (0, 1), 2: (1, 1), 3: (4, 2), 4: (3, 4), 5: (5, 5)}
        r = ref(pos, armed={4}, flags={3: dict(items(spray=8))})
        for diff in DIFFS:
            mem = ai.new_memory()
            mem["moriarty"].add(4)
            mem["moved"][4], mem["ran"][4] = 4, 2
            got = self.sprays(ai.plan_sherlock(view(r, boxes=False), 0, 3, diff, random.Random(1), memory=mem))
            self.assertEqual(len(got), 1, diff)
            o = got[0]
            self.assertEqual((o["pawnId"], o["itemId"], o["targetId"], o["target"]), (3, 8, -1, 34))
            # sprayed from a square next to the suspect's, in the same room, never standing in the gas
            self.assertTrue(ai.next_to(o["grid"], 34) and o["grid"] != 34, o["grid"])
            self.assertEqual(room_of(*divmod(o["grid"], 10)), room_of(3, 4))

    def test_sherlock_never_gasses_a_possible_target(self):
        # the suspect shares its square with possible target 5
        pos = {0: (0, 0), 1: (0, 1), 2: (1, 1), 3: (4, 2), 4: (3, 4), 5: (3, 4)}
        r = ref(pos, armed={4}, flags={3: dict(items(spray=8))})
        for diff in DIFFS:
            mem = ai.new_memory()
            mem["moriarty"].add(4)
            mem["moved"][4], mem["ran"][4] = 4, 2
            got = self.sprays(ai.plan_sherlock(view(r, boxes=False), 0, 3, diff, random.Random(1), memory=mem))
            self.assertFalse(got, diff)

    def test_sherlock_leaves_the_unsuspected_alone(self):
        pos = {0: (0, 0), 1: (0, 1), 2: (1, 1), 3: (4, 2), 4: (3, 4), 5: (5, 5)}
        r = ref(pos, armed={4}, flags={3: dict(items(spray=8))})
        for diff in DIFFS + ("easy",):
            got = self.sprays(ai.plan_sherlock(view(r, boxes=False), 0, 3, diff, random.Random(1),
                                               memory=ai.new_memory()))
            self.assertFalse(got, diff)

    def test_moriarty_gasses_the_witness_before_the_killer_arrives(self):
        # target 1 with 2 in room 0; armed killer 0 next door at (3, 1); 4 carries a spray and reaches room 0
        pos = {0: (3, 1), 1: (0, 1), 2: (1, 1), 3: (5, 5), 4: (3, 3), 5: (5, 0)}
        r = ref(pos, armed={0}, flags={4: dict(items(spray=8))})
        for diff in DIFFS:
            got = 0
            for seed in range(40):     # Hard and above often lure the witness instead, or Sherlock would order 4
                orders, _ = ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, diff, random.Random(seed),
                                             memory=ai.new_memory())
                for o in self.sprays(orders):
                    got += 1
                    # the witness's square (11), never the target's (1), sprayed from next to it
                    self.assertEqual((o["pawnId"], o["itemId"], o["target"]), (4, 8, 11))
                    self.assertTrue(ai.next_to(o["grid"], 11) and o["grid"] != 11, o["grid"])
                    self.assertEqual(room_of(*divmod(o["grid"], 10)), 0)
            self.assertGreater(got, 4, diff)

    def test_moriarty_gasses_the_witness_it_can_blind_first(self):
        # two witnesses with target 1 in room 0: 5 (hungry: one more stack makes it blind) on 22, 2 on 11
        pos = {0: (3, 1), 1: (0, 1), 2: (1, 1), 3: (5, 5), 4: (3, 3), 5: (2, 2)}
        r = ref(pos, armed={0}, flags={4: dict(items(spray=8)), 5: {"isHungry": 1, "hungryCount": 1}})
        got = [o["target"] for seed in range(20) for o in self.sprays(
            ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, "normal", random.Random(seed),
                             memory=ai.new_memory())[0])]
        self.assertTrue(got)
        self.assertEqual(set(got), {22})

    def test_moriarty_does_not_spray_its_own_killer(self):
        # the killer is already in the target's room: no spray (it would only get in its own way)
        pos = {0: (2, 2), 1: (0, 1), 2: (1, 1), 3: (5, 5), 4: (3, 3), 5: (5, 0)}
        r = ref(pos, armed={0}, flags={4: dict(items(spray=8))})
        for diff in DIFFS + ("easy",):
            for seed in range(10):
                orders, _ = ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, diff, random.Random(seed),
                                             memory=ai.new_memory())
                self.assertFalse(self.sprays(orders), diff)


class House(unittest.TestCase):
    """Gas leaks, dogs, items on the floor and secret passages (the plugin's csrObjects)."""
    TYPES = [1] * 5 + [2] * 5 + [4, 5, 9]          # item 0-4 food, 5-9 weapons, 10 medicine, 11 spray, 12 note

    def scene(self, armed=(), flags=None, **objs):
        r = ref(SCENE, armed=armed, flags=flags)
        r["csrObjects"] = {"gas": [], "dogs": [], "byways": [], "drops": [], **objs}
        r["itemTypes"] = self.TYPES
        return r

    def sherlock(self, diff, r, seed=1, mem=None):
        return ai.plan_sherlock(view(r, boxes=False), 0, 3, diff, random.Random(seed), memory=mem or ai.new_memory())

    def of(self, orders, kind):
        return [o for o in orders if o["type"] == kind]

    def test_sherlock_fixes_a_gas_leak(self):
        r = self.scene(gas=[[70, 44, 1, 1]])     # a live leak, as the game sends it (isDone is already 1)
        for diff in DIFFS:
            fix = self.of(self.sherlock(diff, r), ai.GASPIPE)
            self.assertEqual([(o["grid"], o["targetId"]) for o in fix], [(44, 70)], diff)
        self.assertFalse(self.of(self.sherlock("easy", r), ai.GASPIPE))
        # switched off: not there yet, or fixed
        self.assertFalse(self.of(self.sherlock("hard", self.scene(gas=[[70, 44, 0, 1]])), ai.GASPIPE))

    def test_a_trusted_armed_one_attacks_a_dog(self):
        r = self.scene(armed={3}, flags={3: {"isKillerCandidate": 0}}, dogs=[[80, 52, 0]])
        for diff in DIFFS:
            hit = self.of(self.sherlock(diff, r), ai.ATTACK)
            self.assertEqual([(o["pawnId"], o["grid"], o["targetId"]) for o in hit], [(3, 52, 80)], diff)
        self.assertFalse(self.of(self.sherlock("hard", self.scene(armed={3}, dogs=[[80, 52, 1]])), ai.ATTACK))
        mem = ai.new_memory()                     # an armed suspect isn't sent
        mem["moriarty"].add(3)
        self.assertFalse(self.of(self.sherlock("hard", self.scene(armed={3}, dogs=[[80, 52, 0]]), mem=mem), ai.ATTACK))

    def test_sherlock_picks_up_a_dropped_weapon_but_not_food(self):
        r = self.scene(drops=[[90, 12, 6]])          # a weapon one square from 1 and 2
        for diff in DIFFS:
            pick = self.of(self.sherlock(diff, r), ai.PICK)
            self.assertEqual([(o["grid"], o["targetId"]) for o in pick], [(12, 90)], diff)
        self.assertFalse(self.of(self.sherlock("hard", self.scene(drops=[[90, 12, 2]])), ai.PICK))

    def test_only_someone_with_a_free_slot_picks_up(self):
        # one weapon slot and two for other items: with the slot full, picking up only drops something else
        food = {"itemType": 1, "itemId": 0}
        full = {"itemList": [food, dict(food, itemId=1)]}
        for armed, flags, item in (({1}, {}, 6), ({2}, {}, 6), ({1, 2}, {}, 6),
                                   ((), {1: full}, 10), ((), {2: full}, 11), ((), {1: full, 2: full}, 10)):
            busy = set(armed) | set(flags)
            for diff in DIFFS:
                for seed in range(5):
                    r = self.scene(armed=armed, flags=flags, drops=[[90, 12, item]])
                    pick = self.of(self.sherlock(diff, r, seed), ai.PICK)
                    self.assertFalse([o for o in pick if o["pawnId"] in busy], (busy, item, diff, seed))
        # an armed one with one other item still has room for medicine
        r = self.scene(armed={1, 2}, flags={1: {"itemList": [food]}, 2: {"itemList": [food]}}, drops=[[90, 12, 10]])
        self.assertEqual([o["targetId"] for o in self.of(self.sherlock("hard", r), ai.PICK)], [90])

    def test_one_item_one_picker(self):
        # Sherlock plans first, then Watson with the same view: the same weapon isn't sent for twice (seen in a
        # real match, 2026-12-07)
        for diff in DIFFS:
            for seed in range(10):
                v = view(self.scene(drops=[[90, 12, 6]]), boxes=False)
                rng = random.Random(seed)
                orders = ai.plan_sherlock(v, 0, 3, diff, rng, memory=ai.new_memory())
                orders += ai.plan_watson(v, 3, diff, rng, {o["pawnId"] for o in orders}, ai.new_memory())
                self.assertLessEqual(len(self.of(orders, ai.PICK)), 1, (diff, seed))

    def test_unarmed_killer_picks_up_a_dropped_weapon(self):
        r = self.scene(drops=[[90, 14, 6]])          # next to the killer at (0, 3)
        for diff in DIFFS:
            for seed in range(5):
                orders, _ = ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, diff, random.Random(seed),
                                             memory=ai.new_memory())
                k = [o for o in orders if o["pawnId"] == 0]
                if k:
                    self.assertEqual((k[0]["type"], k[0]["grid"], k[0]["targetId"]), (ai.PICK, 14, 90), diff)

    def test_moriarty_opens_a_discovered_passage(self):
        r = self.scene(byways=[[95, 55, 1, 0]])      # next to 5, far from the target
        for diff in ("hard", "expert", "nightmare"):
            got = 0
            for seed in range(20):
                orders, _ = ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, diff, random.Random(seed),
                                             memory=ai.new_memory())
                for o in self.of(orders, ai.BYWAY):
                    got += 1
                    self.assertEqual((o["grid"], o["targetId"]), (55, 95))
            self.assertGreater(got, 2, diff)
        for state in ([95, 55, -1, 0], [95, 55, 1, 1]):   # not discovered / already open
            for seed in range(10):
                orders, _ = ai.plan_moriarty(view(self.scene(byways=[state]), boxes=False), 0, 0, 1, 2, "hard",
                                             random.Random(seed), memory=ai.new_memory())
                self.assertFalse(self.of(orders, ai.BYWAY))

    def test_a_blind_character_still_opens_the_passage(self):
        # blind characters take orders too (they just see nothing)
        r = self.scene(byways=[[95, 55, 1, 0]])
        next(p for p in r["pawns"] if p["pawnId"] == 5)["isBlind"] = 1
        got = 0
        for seed in range(20):
            orders, _ = ai.plan_moriarty(view(r, boxes=False), 0, 0, 1, 2, "hard", random.Random(seed),
                                         memory=ai.new_memory())
            got += len(self.of(orders, ai.BYWAY))
        self.assertGreater(got, 2)

    def test_without_the_plugin_data_nothing_breaks(self):
        r = ref(SCENE, armed={0})
        r["csrObjects"] = {"gas": [["x"], None], "dogs": "bad"}
        v = view(r, boxes=False)
        self.assertEqual((v.leaks, v.dogs, v.byways, v.drops), ([], [], [], []))


class RoomSide(unittest.TestCase):
    def room(self):
        r = object.__new__(M.Room)
        r.item_types = [1, 2, 7, 7, 9]
        r.switch_items = set()
        r.searched = {10: 2, 11: 0, 12: 3}      # furniture -> item found in it
        r.furniture = {10: 44, 11: 45, 12: 46}
        r.turn_ref = {}
        return r

    def test_found_fuseboxes_are_the_plan_furniture(self):
        self.assertEqual(self.room().found_fuseboxes(), {10: 44, 12: 46})

    def test_without_item_types_the_old_guess_is_used(self):
        r = self.room()
        r.item_types, r.switch_items = [], {2}
        self.assertEqual(r.found_fuseboxes(), {10: 44})

    def test_broken_boxes_are_disabled_and_sherlocks_finds_are_protected(self):
        r = self.room()
        r.track_fusebox({"type": M.INSTRUCT_SEARCH, "targetId": 10, "itemId": 2}, "sherlock")
        r.track_fusebox({"type": M.INSTRUCT_SEARCH, "targetId": 12, "itemId": 3}, None)       # acting on its own
        self.assertEqual(r.breakable_fuseboxes(), {12: 46})
        r.track_fusebox({"type": M.INSTRUCT_BOARD, "targetId": 12}, "moriarty")
        self.assertEqual(r.found_fuseboxes(), {10: 44})                # the light comes back from the other one
        self.assertEqual(r.breakable_fuseboxes(), {})
        r.track_fusebox({"type": M.INSTRUCT_SEARCH, "targetId": 10, "itemId": 2}, "moriarty")
        self.assertEqual(r.box_finder[10], "sherlock")                 # the first finder counts
        r.track_fusebox({"type": M.INSTRUCT_REPAIR, "targetId": 10}, "sherlock")
        self.assertEqual(r.found_fuseboxes(), {})                      # used to fix the light: gone too

    def test_whoever_breaks_it_on_their_own_looks_suspicious(self):
        r = self.room()
        r.ai_mem = ai.new_memory()
        r.turn_ref = ref(SCENE)
        r.remember([{"pawnId": 4, "type": M.INSTRUCT_BOARD, "grid": BOX_SQ, "targetId": BOX}], ordered_by_sherlock=set())
        r.remember([{"pawnId": 5, "type": M.INSTRUCT_BOARD, "grid": BOX_SQ, "targetId": BOX}], ordered_by_sherlock={5})
        self.assertEqual(r.ai_mem["moved"].get(4), 2)
        self.assertNotIn(5, r.ai_mem["moved"])


class Search(unittest.TestCase):
    def test_sherlock_searches_while_protecting_early_on(self):
        # nobody ruled out yet, all together in one room with furniture: protecting must not take every
        # order, the detectives search too (seen in a real match on 2026-12-07, Hard never searched)
        pos = {0: (0, 0), 1: (0, 1), 2: (1, 0), 3: (1, 1), 4: (2, 2), 5: (2, 0)}
        furn = {2: 10, 12: 11, 21: 12, 22: 13}
        for diff in DIFFS:
            got = 0
            for seed in range(10):
                orders = ai.plan_sherlock(view(ref(pos, furniture=furn), boxes=False), 0, 3, diff,
                                          random.Random(seed), memory=ai.new_memory())
                got += sum(1 for o in orders if o["type"] == ai.SEARCH)
            self.assertGreater(got, 10, diff)

    def test_no_search_for_what_there_is_no_room_for(self):
        # Moriarty's side knows what the furniture holds: an armed character doesn't search a weapon out, nor one
        # with two other items food (it would drop something; seen in real matches, 2026-12-07)
        food = {"itemType": 1, "itemId": 0}
        furn = {33: 20, 34: 21}                      # next to character 4 at (3, 5)
        for armed, flags, known in (({4}, {}, "weapon_objects"),
                                    ((), {4: {"itemList": [food, dict(food, itemId=1)]}}, "food_objects")):
            for seed in range(20):
                v = view(ref(SCENE, armed=armed, flags=flags, furniture=furn), boxes=False)
                getattr(v, known).add(20)
                o = ai.search_or_move(v, 0, 4, v.grids(4), random.Random(seed))
                self.assertNotEqual((o["type"], o["targetId"]), (ai.SEARCH, 20), (known, seed))
            v = view(ref(SCENE, furniture=furn), boxes=False)  # with room, it may
            v.weapon_objects.add(20)
            self.assertIn(20, {ai.search_or_move(v, 0, 4, v.grids(4), random.Random(s))["targetId"] for s in range(20)})

    def test_killer_food(self):
        # hungry with food on it, it eats its own: it doesn't rush for more, but armed it sometimes takes a second
        # while it has room (a spare, and one less for the others); with no room, never
        food = {"itemType": 1, "itemId": 0}
        furn = {4: 20}                                # next to the killer at (0, 3)
        counts = []
        for items, ever in (([], True), ([food], True), ([food, dict(food, itemId=1)], False)):
            got = 0
            for seed in range(40):
                v = view(ref(SCENE, armed={0}, furniture=furn, flags={0: {"isHungry": 1, "itemList": items}}),
                         boxes=False)
                v.food_objects.add(20)
                orders, _ = ai.plan_moriarty(v, 0, 0, 1, 2, "hard", random.Random(seed), memory=ai.new_memory())
                got += any(o["pawnId"] == 0 and o["type"] == ai.SEARCH and o["targetId"] == 20 for o in orders)
            self.assertEqual(got > 0, ever, len(items))
            counts.append(got)
        self.assertGreater(counts[0], counts[1])  # hungry without food: food first; with one, only sometimes


if __name__ == "__main__":
    unittest.main()
