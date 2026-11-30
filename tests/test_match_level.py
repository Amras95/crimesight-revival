"""The level a match is scored at (Room.level in server/match.py)."""
import unittest

import _paths  # noqa: F401
import match

M = match


def room(*members):
    """A room with just its members: (role, difficulty) for an AI, (role, None) for a person."""
    r = object.__new__(M.Room)          # no server needed: level() only looks at the members and their sides
    r.members = {}
    for i, (role, difficulty) in enumerate(members):
        m = {"role": role}
        if difficulty is not None:
            m.update(bot=True, difficulty=difficulty)
        r.members[f"bot{i}" if difficulty is not None else f"p{i}"] = m
    return r


class MatchLevel(unittest.TestCase):
    def test_solo_counts_the_opponents_not_your_partner(self):
        # solo as Watson: the AI Sherlock partner plays on Hard to help, the opponents are on Easy
        r = room((M.ROLE_WATSON, None), (M.ROLE_DETECTIVE, "hard"), (M.ROLE_CRIMINAL, "easy"), (M.ROLE_IRENE, "easy"))
        self.assertEqual(r.level(), "easy")

    def test_solo_as_irene(self):
        r = room((M.ROLE_IRENE, None), (M.ROLE_CRIMINAL, "hard"), (M.ROLE_DETECTIVE, "normal"), (M.ROLE_WATSON, "easy"))
        self.assertEqual(r.level(), "normal")

    def test_the_hardest_opponent_counts(self):
        r = room((M.ROLE_DETECTIVE, None), (M.ROLE_CRIMINAL, "easy"), (M.ROLE_IRENE, "nightmare"))
        self.assertEqual(r.level(), "nightmare")

    def test_two_people_is_online(self):
        r = room((M.ROLE_DETECTIVE, None), (M.ROLE_CRIMINAL, None), (M.ROLE_IRENE, "easy"))
        self.assertEqual(r.level(), "online")

    def test_a_person_the_ai_covers_still_counts_as_a_person(self):
        r = room((M.ROLE_DETECTIVE, None), (M.ROLE_CRIMINAL, "hard"))
        r.members["bot1"]["covering"] = True        # an AI playing for someone who dropped out
        self.assertEqual(r.level(), "online")


if __name__ == "__main__":
    unittest.main()
