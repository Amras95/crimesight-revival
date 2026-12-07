"""What the Nightmare AI learns from saved matches (server/profiles.py)."""
import unittest

import _paths  # noqa: F401
import profiles

ME = "p1"


def record(turns, role="criminal"):
    """A saved match with that many turns, where ME played that role."""
    return {"killer": 2, "target": 3, "players": [{"id": ME, "role": role, "bot": False}],
            "turns": [{"turn": t, "pawns": [[q, 0, 17, 0, 1, 1] for q in range(6)], "orders": []}
                      for t in range(1, turns + 1)],
            "accusations": [], "winner": "sherlock"}


class Profiles(unittest.TestCase):
    def test_matches_left_on_the_first_turns_dont_count(self):
        recs = [record(1) for _ in range(5)] + [record(2)]
        self.assertIsNone(profiles.build(recs, ME)["as_moriarty"])
        prof = profiles.build(recs + [record(profiles.MIN_TURNS)] * profiles.MIN_MATCHES, ME)["as_moriarty"]
        self.assertEqual(prof["matches"], profiles.MIN_MATCHES)

    def test_both_roles(self):
        recs = [record(5, "detective")] * profiles.MIN_MATCHES
        prof = profiles.build(recs, ME)
        self.assertIsNone(prof["as_moriarty"])
        self.assertEqual(prof["as_sherlock"]["matches"], profiles.MIN_MATCHES)


if __name__ == "__main__":
    unittest.main()
