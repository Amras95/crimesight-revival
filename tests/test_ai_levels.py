"""What sets the AI's difficulty levels apart (server/ai.py), checked in simulated matches on 2026-12-07."""
import random
import unittest

import _paths  # noqa: F401
import ai
from test_ai_orders import SCENE, ref, view


def pawn(r, q):
    return next(p for p in r["pawns"] if p["pawnId"] == q)


def square(p, x, z):
    return next(g for g in p["gridList"] if g["gridId"] == x * 10 + z)


class Evidence(unittest.TestCase):
    def test_an_unlikely_approach_says_more(self):
        # 0 at (5, 5), the possible target 1 at (1, 1): walking, only (3, 3) brings 0 close to her
        far = ref({0: (5, 5), 1: (1, 1), 2: (0, 5), 3: (5, 0), 4: (0, 4), 5: (4, 0)})
        p = pawn(far, 0)
        close = ai.approach_evidence(p, square(p, 3, 3), [1], 0)
        away = ai.approach_evidence(p, square(p, 5, 4), [1], 0)
        self.assertGreater(close, 1)
        self.assertLess(away, 0)
        # three squares from her, most squares it can walk to get close: approaching says little
        near = ref({0: (5, 2), 1: (2, 2), 2: (0, 5), 3: (5, 5), 4: (0, 0), 5: (4, 5)})
        q = pawn(near, 0)
        self.assertLess(ai.approach_evidence(q, square(q, 4, 2), [1], 0), close / 3)

    def test_the_expert_weighs_the_evidence_more(self):
        r = ref(SCENE)
        mem = ai.new_memory()
        mem["evidence"] = {2: 1.0}
        v = view(r, boxes=False)
        self.assertGreater(ai.suspicion_hard(v, mem, 2), ai.suspicion(v, mem, 2))
        self.assertGreater(ai.suspicion_expert(v, mem, 2), ai.suspicion_hard(v, mem, 2))


class Watson(unittest.TestCase):
    def test_hard_watson_probes_a_possible_killer(self):
        # 3 is already ruled out, 4 was caught with Moriarty's hand: neither is worth a probe
        r = ref(SCENE, flags={3: {"isKillerCandidate": 0}})
        mem = ai.new_memory()
        mem["moriarty"].add(4)
        for diff in ("hard", "expert", "nightmare"):
            got = set()
            for seed in range(30):
                orders = ai.plan_watson(view(r, boxes=False), 3, diff, random.Random(seed), memory=mem)
                self.assertEqual(len(orders), 1)
                got.add(orders[0]["pawnId"])
            self.assertTrue(got <= {0, 1, 2, 5}, (diff, got))
            self.assertGreater(len(got), 2, diff)      # a random one, so Moriarty can't foresee it

    def test_watson_still_fixes_the_fuse_box_first(self):
        for diff in ("hard", "expert", "nightmare"):
            orders = ai.plan_watson(view(ref(SCENE, dark=True)), 3, diff, random.Random(1), memory=ai.new_memory())
            self.assertEqual(orders[0]["type"], ai.REPAIR, diff)


class Killer(unittest.TestCase):
    # armed killer 0 two squares from target 1, who has company (2): it can't stand on her square unseen
    def test_normal_sometimes_lets_its_killer_act_alone(self):
        idle = 0
        for seed in range(40):
            orders, _ = ai.plan_moriarty(view(ref(SCENE, armed={0}), boxes=False), 0, 0, 1, 2, "normal",
                                         random.Random(seed), memory=ai.new_memory())
            idle += not any(o["pawnId"] == 0 for o in orders)
        self.assertTrue(5 < idle < 35, idle)

    def test_hard_keeps_its_killer_out_of_a_clash(self):
        real = ai.predict_sherlock
        try:
            for predicted in (True, False):
                ai.predict_sherlock = lambda v, m, rng, p=predicted: {0: v.here(0)} if p else {}
                ordered = 0
                for seed in range(40):
                    # unarmed: it would send the killer for a weapon
                    orders, _ = ai.plan_moriarty(view(ref(SCENE), boxes=False), 0, 0, 1, 2, "hard",
                                                 random.Random(seed), memory=ai.new_memory())
                    ordered += any(o["pawnId"] == 0 for o in orders)
                if predicted:
                    self.assertEqual(ordered, 0)
                else:
                    self.assertGreater(ordered, 20)
        finally:
            ai.predict_sherlock = real


if __name__ == "__main__":
    unittest.main()
