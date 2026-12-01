"""Who wins a character several players ordered (Room.build_action_data in server/match.py)."""
import random
import unittest

import _paths  # noqa: F401
import match

M = match


def room(**roles):
    """A room with just its people (player id -> role); everything but the order merging is stubbed out."""
    r = object.__new__(M.Room)          # no server needed
    r.members = {pid: {"role": role} for pid, role in roles.items()}
    r.id, r.turn, r.killer, r.target = "test", 1, 0, 1
    r.bot_orders = {}
    r.ghost_moriarty = lambda: []
    r.resolve_item = dict
    r.npc_orders = lambda by_pawn: []
    r.score_actions = lambda commands, owner: None
    r.remember = lambda commands, by_sherlock: None
    r.log_call = lambda *a: None
    r.roll_hazard = lambda kind: -1
    return r


def order(pawn, grid):
    return {"payload": {"list": [{"pawnId": pawn, "type": 1, "grid": grid, "targetId": -1}]}}


def result(r, payloads, pawn=3):
    """The order that runs on the character, as Sherlock sees it."""
    cmds = r.build_action_data(payloads)[M.ROLE_KEY[M.ROLE_DETECTIVE]]["commandList"]
    return next(c for c in cmds if c["pawnId"] == pawn)


class OrderPriority(unittest.TestCase):
    def setUp(self):
        random.seed(1)

    def test_irene_and_sherlock_are_drawn(self):
        r = room(irene=M.ROLE_IRENE, sherlock=M.ROLE_DETECTIVE)
        wins = {"irene": 0, "sherlock": 0}
        for _ in range(200):
            c = result(r, {"irene": order(3, 11), "sherlock": order(3, 22)})
            wins["irene" if c["grid"] == 11 else "sherlock"] += 1
            self.assertFalse(c["isBatting"])        # Irene's win never shows; Sherlock's own order isn't a clash
        self.assertGreater(wins["irene"], 50)
        self.assertGreater(wins["sherlock"], 50)

    def test_irene_and_watson_are_drawn(self):
        r = room(irene=M.ROLE_IRENE, watson=M.ROLE_WATSON)
        grids = {result(r, {"irene": order(3, 11), "watson": order(3, 22)})["grid"] for _ in range(100)}
        self.assertEqual(grids, {11, 22})

    def test_moriarty_beats_everyone_and_shows_against_sherlock(self):
        r = room(moriarty=M.ROLE_CRIMINAL, irene=M.ROLE_IRENE, sherlock=M.ROLE_DETECTIVE)
        for _ in range(50):
            c = result(r, {"moriarty": order(3, 33), "irene": order(3, 11), "sherlock": order(3, 22)})
            self.assertEqual(c["grid"], 33)
            self.assertTrue(c["isBatting"])

    def test_moriarty_over_irene_alone_does_not_show(self):
        r = room(moriarty=M.ROLE_CRIMINAL, irene=M.ROLE_IRENE)
        c = result(r, {"moriarty": order(3, 33), "irene": order(3, 11)})
        self.assertEqual(c["grid"], 33)
        self.assertFalse(c["isBatting"])

    def test_same_order_as_sherlock_does_not_show(self):
        r = room(moriarty=M.ROLE_CRIMINAL, sherlock=M.ROLE_DETECTIVE)
        self.assertFalse(result(r, {"moriarty": order(3, 22), "sherlock": order(3, 22)})["isBatting"])


if __name__ == "__main__":
    unittest.main()
