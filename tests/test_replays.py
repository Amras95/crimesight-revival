"""The game's own Replay button: the server keeps each turn's orders and characters (server/match.py) and hands the
match to the Results screen when it asks (user.GetReplay), in the format ReplayManager.SuccessGetUserReplay reads."""
import time
import unittest
from unittest import mock

import _paths  # noqa: F401
import match as M
import server
from test_async_matches import FakeStore, hub, run, session


def room(h):
    """A room mid-match: Ashen is Sherlock, an AI is Moriarty."""
    r = M.Room(h, "000001", session("a"))
    h.rooms[r.id] = r
    r.members.update({"a": {"name": "Ashen", "role": M.ROLE_DETECTIVE},
                      "b": {"name": "AI", "role": M.ROLE_CRIMINAL, "bot": True, "difficulty": "normal"}})
    r.phase, r.turn, r.current_stage = "command", 1, "Stage_Yokn"
    r.killer, r.target = 4, 2
    r.object_items = {0: 7, 1: 3, 2: 12}
    r.turn_ref = {"pawns": [{"pawnId": 0, "gridId": 10, "isHungry": True, "isInjure": 2, "isBlind": False},
                            {"pawnId": 1, "gridId": 11, "isKillerCandidate": 0}]}
    return r


ORDER = {"pawnId": 0, "playerId": 0, "type": 2, "days": 1, "timeZone": 0, "grid": 12, "targetId": -1}


class Turns(unittest.TestCase):
    def test_a_turn(self):
        r = room(hub())
        r.replay_turn({"a": [ORDER]}, [dict(ORDER, isBatting=False), {"pawnId": 1, "playerId": 255, "type": 2,
                                                                       "grid": 20, "targetId": -1}])
        t = r.replay_turns[0]
        self.assertEqual(t["instruction"], [
            {"playerId": 0, "userSide": "detective", "list": [ORDER]},
            {"playerId": 1, "userSide": "criminal", "list": []}])
        self.assertEqual([c["grid"] for c in t["command"]], [12, 20])
        self.assertEqual(t["pawns"][0], {"pawnId": 0, "isHungry": 1, "isInjure": 1, "isBlind": 0, "isTired": 0,
                                         "isKillerCandidate": 1, "isTargetCandidate": 1})
        self.assertEqual(t["pawns"][1]["isKillerCandidate"], 0)

    def test_orders_of_the_turn_are_kept(self):
        r = room(hub())
        r.npc_orders = lambda by_pawn: []
        r.score_actions = lambda commands, owner: None
        r.roll_hazard = lambda kind: -1
        r.log_call = lambda *a: None
        r.build_action_data({"a": {"payload": {"list": [ORDER]}}})
        t = r.replay_turns[0]
        self.assertEqual(t["instruction"][0]["list"], [ORDER])
        self.assertEqual([c["pawnId"] for c in t["command"]], [0])

    def test_the_whole_match(self):
        r = room(hub())
        r.replay_turn({}, [])
        r.replay_turn({}, [])
        d = r.replay_data()
        self.assertEqual((d["stage"], d["killerPawnId"], d["targetPawnId"]), ("Stage_Yokn", 4, 2))
        self.assertEqual(d["itemTbl"], [7, 3, 12])
        self.assertEqual(len(d["turns"]), 2)

    def test_every_player_with_their_role(self):
        r = room(hub())
        r.members["c"] = {"name": "AI 2", "role": M.ROLE_DETECTIVE, "bot": True, "difficulty": "normal"}
        self.assertEqual(r.replay_data()["csrPlayers"], [
            {"playerId": "0", "name": "Ashen", "role": "sherlock"},
            {"playerId": "1", "name": "AI", "role": "moriarty"},
            {"playerId": "2", "name": "AI 2", "role": "sherlock"}])


class Given(unittest.TestCase):
    def test_people_get_it_not_ais(self):
        h = hub()
        r = room(h)
        r.replay_turn({}, [])
        h.keep_replay(r)
        self.assertEqual(h.replay_of("a")["killerPawnId"], 4)
        self.assertIsNone(h.replay_of("b"))

    def test_a_person_an_ai_covered_gets_it(self):
        h = hub()
        r = room(h)
        r.members["b"].update({"covering": True})
        r.replay_turn({}, [])
        h.keep_replay(r)
        self.assertIsNotNone(h.replay_of("b"))

    def test_nothing_before_the_first_turn(self):
        h = hub()
        h.keep_replay(room(h))
        self.assertIsNone(h.replay_of("a"))

    def test_kept_for_an_hour(self):
        h = hub()
        r = room(h)
        r.replay_turn({}, [])
        h.keep_replay(r)
        with mock.patch("time.time", return_value=time.time() + M.REPLAY_KEEP + 1):
            self.assertIsNone(h.replay_of("a"))
            h.keep_replay(room(h))          # old ones are dropped when the next match ends
        self.assertNotIn("a", h.replays)

    def test_the_end_of_a_match_hands_it_out(self):
        h = hub()
        r = room(h)
        r.replay_turn({}, [])
        r._record_players = lambda *a, **k: None
        r.conclude("moriarty")
        self.assertIsNotNone(h.replay_of("a"))

    def test_results_screen_asks_for_it(self):
        h = hub()
        api = server.Api(FakeStore(), None)
        api.hub = h
        api.s.sessions["ssid"] = "a"
        self.assertEqual(api.user_GetReplay({}, "ssid"), {"replay_data": []})
        r = room(h)
        r.replay_turn({}, [])
        h.keep_replay(r)
        self.assertEqual(api.user_GetReplay({}, "ssid")["replay_data"]["stage"], "Stage_Yokn")


if __name__ == "__main__":
    unittest.main()
