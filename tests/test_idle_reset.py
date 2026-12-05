"""The standalone server's idle reset (server.py _idle_due): players' mods and models go once nobody has been
connected for IDLE_RESET, but never while an async match is still going (its players are only away)."""
import time
import types
import unittest

import _paths  # noqa: F401
import server


def room(is_async, phase="playing", recorded=False):
    return types.SimpleNamespace(is_async=is_async, phase=phase, recorded=recorded)


def app(rooms=(), sessions=None, seen_ago=server.IDLE_RESET + 1):
    hub = types.SimpleNamespace(sessions=sessions or {}, rooms={str(i): r for i, r in enumerate(rooms)})
    return {"hub": hub, "last_seen": [time.time() - seen_ago]}


class IdleDue(unittest.TestCase):
    def test_nobody_and_no_async_match(self):
        self.assertTrue(server._idle_due(app([room(False)])))

    def test_someone_connected(self):
        self.assertFalse(server._idle_due(app(sessions={"s": object()})))

    def test_seen_recently(self):
        self.assertFalse(server._idle_due(app(seen_ago=5)))

    def test_async_match_going(self):
        self.assertFalse(server._idle_due(app([room(True)])))

    def test_async_room_waiting_for_players(self):
        self.assertFalse(server._idle_due(app([room(True, phase="lobby")])))

    def test_async_match_over(self):
        self.assertTrue(server._idle_due(app([room(True, phase="ended")])))
        self.assertTrue(server._idle_due(app([room(True, recorded=True)])))


if __name__ == "__main__":
    unittest.main()
