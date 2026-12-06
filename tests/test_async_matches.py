"""Async matches (server/match.py): the match waits for everyone's orders, there or not, with no AI playing for
someone away and no seat expiring; ASYNC_DEADLINE ends a match nobody moves."""
import asyncio
import time
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import match

M = match


class FakeStore:
    def __init__(self):
        self.users = {}
        self.sessions = {}
        self.path = "db.json"

    def user(self, pid):
        return self.users.setdefault(pid, {"name": pid, "match_count": 0})

    def save(self):
        pass


def session(pid):
    s = types.SimpleNamespace(player_id=pid, name=pid, subs={}, room=None, replay=None, remote="",
                              ws=types.SimpleNamespace(closed=False))
    s.sub_for = lambda topic: None

    async def send(msg):
        pass
    s.send = send
    return s


def hub(enabled=True):
    h = M.Hub(types.SimpleNamespace(s=FakeStore()))
    h.async_enabled = enabled
    return h


LOOP = asyncio.new_event_loop()


def run(coro):
    return LOOP.run_until_complete(coro)


def room_in_match(h, roles, here=None, is_async=True):
    """A room mid-match (command phase, turn 3) with these people (player id -> role); `here`: who is connected."""
    owner = session(next(iter(roles)))
    r = M.Room(h, "000001", owner)
    h.rooms[r.id] = r
    r.settings.update({"capacity": len(roles), "async": is_async})
    for pid, role in roles.items():
        r.members[pid] = {"name": pid, "role": role, "match_count": 0}
        if here is None or pid in here:
            s = session(pid)
            s.room = r
            r.sessions[pid] = s
        else:
            r.members[pid]["suspended"] = True
    r.phase, r.turn, r.taking_orders = "command", 3, True
    r.sent = []

    async def control(cmd, data=None):
        r.sent.append(cmd)
    r.control = control

    async def control_to(pids, cmd, data=None):
        r.sent.append(cmd)
    r.control_to = control_to
    r.build_action_data = lambda payloads: {"orders": sorted(payloads)}
    r.log_call = lambda *a: None
    r.conclude = lambda winner, extra=None, quitter=None, draws=None: setattr(r, "result", (winner, quitter))
    return r


def orders():
    return {"payload": {"list": []}}


class Creating(unittest.TestCase):
    def create(self, h, pid="ashen", want=True, capacity=2):
        sess = session(pid)
        r = M.Room(h, h._new_room_id(), sess)
        h.rooms[r.id] = r
        r.join(sess)
        r.sent = []

        async def control_to(pids, cmd, data=None):
            r.sent.append((cmd, data))
        r.control_to = control_to

        async def control(cmd, data=None):
            pass
        r.control = control
        h.ensure_async_watch = lambda: None
        run(r.p_CreateRoom(sess, {"capacity": capacity, "async": want}))
        return r

    def test_toggle_makes_an_async_room(self):
        self.assertTrue(self.create(hub()).is_async)

    def test_ordinary_room_by_default(self):
        self.assertFalse(self.create(hub(), want=False).is_async)

    def test_server_without_async_makes_an_ordinary_room(self):
        r = self.create(hub(enabled=False))
        self.assertFalse(r.is_async)
        self.assertEqual(r.sent[0][1]["Reason"], "server")

    def test_limit_per_player(self):
        h = hub()
        for _ in range(M.ASYNC_MAX_MATCHES):
            self.assertTrue(self.create(h).is_async)
        r = self.create(h)
        self.assertFalse(r.is_async)
        self.assertEqual(r.sent[0][1]["Reason"], "limit")

    def test_solo_room_is_never_async(self):
        self.assertFalse(self.create(hub(), capacity=1).is_async)

    def test_settings_window_cannot_change_it(self):
        r = self.create(hub())
        run(r.p_ChangeSettings(session("ashen"), {"async": False, "max_turn": 12}))
        self.assertTrue(r.is_async)


class Waiting(unittest.TestCase):
    def test_orders_wait_for_someone_away(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        run(r.p_SetActionPhase(r.sessions["a"], orders()))
        self.assertNotIn("StartActionPhase", r.sent)
        self.assertEqual(r.async_status("a"), "waiting")
        self.assertEqual(r.async_status("b"), "your_turn")
        # b comes back and gives theirs
        s = session("b")
        r.members["b"].pop("suspended")
        r.sessions["b"] = s
        run(r.p_SetActionPhase(s, orders()))
        self.assertIn("StartActionPhase", r.sent)

    def test_ordinary_match_does_not_wait(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"}, is_async=False)
        run(r.p_SetActionPhase(r.sessions["a"], orders()))
        self.assertIn("StartActionPhase", r.sent)

    def test_first_orders_stay(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        first = {"payload": {"list": [{"pawnId": 1}]}}
        run(r.p_SetActionPhase(r.sessions["a"], first))
        run(r.p_SetActionPhase(r.sessions["a"], orders()))
        self.assertIs(r.pending["action"]["a"], first)

    def test_stepping_away_keeps_the_seat_with_no_ai(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL})
        r.record_quitter = lambda *a, **k: self.fail("no loss is saved")
        run(r.leave(r.sessions["b"], disconnected=True))
        m = r.members["b"]
        self.assertTrue(m.get("suspended"))
        self.assertFalse(m.get("bot") or m.get("covering") or m.get("replaced"))
        self.assertNotIn("kept_until", m)
        self.assertNotIn("b", r.sessions)

    def test_leaving_on_purpose_also_keeps_the_seat(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL})
        run(r.leave(r.sessions["b"]))       # GOODBYE / LeaveRoom: not a forfeit in an async match
        self.assertTrue(r.members["b"].get("suspended"))
        self.assertFalse(r.recorded)

    def test_leave_for_now_button(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL})
        run(r.p_Abandon(r.sessions["b"], {"message": '{"csr_leave":"1"}'}))
        self.assertTrue(r.members["b"].get("suspended"))
        self.assertFalse(r.recorded)
        self.assertNotIn("Abandon", r.sent)

    def test_leave_for_now_does_nothing_in_an_ordinary_match(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, is_async=False)
        run(r.p_Abandon(r.sessions["b"], {"message": '{"csr_leave":"1"}'}))
        self.assertIn("b", r.sessions)
        self.assertFalse(r.recorded)

    def test_nobody_there_plays_nothing_out(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here=set())
        r.pending["turnend"] = {}
        run(r.check_phase_complete())
        self.assertNotIn("StartTransitionPhase", r.sent)

    def test_turn_played_out_by_whoever_is_there(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        r.taking_orders, r.acting = False, True
        r.score_turn_end = lambda ref: None
        r.detect_kill = lambda ref: False
        r.is_danger = lambda: False
        run(r.p_SetTurnEnd(r.sessions["a"], {}))
        self.assertIn("StartTransitionPhase", r.sent)

    def test_dropped_seats_are_not_rejoin_prompts(self):
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        r.members["b"]["kept_until"] = time.time() + 999
        self.assertEqual(h.suspended_room("b"), "")
        self.assertEqual(h.async_rooms("b"), [r])

    def test_rematch_without_the_creator_who_stepped_away(self):
        # "a" created the room and stepped away with nobody else there, so they are still its owner
        r = room_in_match(hub(), {"a": M.ROLE_CRIMINAL, "b": M.ROLE_DETECTIVE}, here={"b"})
        r.phase = "ended"
        res = run(r.p_Rematch(r.sessions["b"], {}))
        self.assertEqual(res["resultCode"], 200)
        self.assertEqual(r.owner, "b")
        self.assertNotIn("a", r.members)


class Deduction(unittest.TestCase):
    def test_waits_for_sherlock_away_with_no_ai(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"b"})
        r.phase = "lobby"       # start_selection skips a room already in the deduction
        run(r.start_selection())
        self.assertIsNone(r.selection_task)
        self.assertEqual(r.owes("a"), "accusation")
        self.assertIsNone(r.owes("b"))
        self.assertFalse(r._complete("answer"))


class Deadline(unittest.TestCase):
    def test_late_side_forfeits(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        run(r.p_SetActionPhase(r.sessions["a"], orders()))
        run(r.async_expire())
        self.assertEqual(r.result, ("sherlock", {"b"}))

    def test_both_sides_late_is_no_result(self):
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here=set())
        run(r.async_expire())
        self.assertFalse(hasattr(r, "result"))
        self.assertTrue(r.recorded)
        self.assertNotIn(r.id, h.rooms)

    def test_phase_starts_reset_the_clock(self):
        r = room_in_match(hub(), {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL})
        r.async_since = 0
        r.hub.emit = lambda *a, **k: asyncio.sleep(0)
        run(M.Room.control(r, "StartCommandPhase", {}))
        self.assertGreater(r.async_since, time.time() - 5)


class RoomList(unittest.TestCase):
    def test_only_its_players_see_it_with_their_status(self):
        import server
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        api = object.__new__(server.Api)
        api.s, api.hub = h.api.s, h
        api.ws_url = lambda: "ws://x"
        h.api.s.sessions = {"sb": "b", "sc": "c"}
        run(r.p_SetActionPhase(r.sessions["a"], orders()))
        rows = api.match_ListRooms({}, "sb")["rooms"]
        self.assertEqual([x["id"] for x in rows], [r.id])
        status, _, players = rows[0]["owner_name"].partition("|")
        self.assertEqual(status, "csr_async:your_turn")
        import json
        more = json.loads(players)
        self.assertEqual([(p["name"], p["role"], p["owes"], p["you"]) for p in more["players"]],
                         [("a", "detective", "", False), ("b", "criminal", "orders", True)])
        self.assertGreater(more["left"], M.ASYNC_DEADLINE - 60)
        self.assertEqual(api.match_ListRooms({}, "sc")["rooms"], [])

    def test_async_room_waiting_for_players_is_marked(self):
        import server
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE})
        r.phase = "lobby"
        r.settings.update({"capacity": 2, "private": False})
        api = object.__new__(server.Api)
        api.s, api.hub = h.api.s, h
        api.ws_url = lambda: "ws://x"
        h.api.s.sessions = {"sc": "c"}
        rows = api.match_ListRooms({}, "sc")["rooms"]
        self.assertEqual([(x["id"], x["owner_name"]) for x in rows], [(r.id, "csr_async:lobby")])


class News(unittest.TestCase):
    """What the plugin shows on the home screen (Hub.async_news, asked through ListRooms)."""

    def test_matches_waiting_for_you(self):
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        run(r.p_SetActionPhase(r.sessions["a"], orders()))
        self.assertEqual(h.async_news("b")["waiting"], 1)
        self.assertEqual(h.async_news("a")["waiting"], 0)

    def test_result_kept_for_whoever_was_away(self):
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        r.hub.api.s.save = lambda: None
        del r.conclude                          # the real one, which writes the results
        r.mlog = None
        run(r.p_SetActionPhase(r.sessions["a"], orders()))
        with mock.patch.object(M.stats, "record_match", return_value=0):
            run(r.async_expire())               # b didn't send their orders in time
        self.assertEqual(h.async_ended.get("a"), None)          # a was there: they saw the end
        self.assertEqual(h.async_news("b")["ended"], [{"room": r.id, "outcome": "abandon", "reason": "deadline"}])
        self.assertEqual(h.async_news("b")["ended"], [])        # given once

    def test_no_result_kept_too(self):
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here=set())
        run(r.async_expire())
        self.assertEqual(h.async_news("a")["ended"], [{"room": r.id, "outcome": "none", "reason": "deadline"}])

    def test_asked_through_the_room_list(self):
        import server
        h = hub()
        api = object.__new__(server.Api)
        api.s, api.hub = h.api.s, h
        h.api.s.sessions = {"sa": "a"}
        h.async_ended["a"] = [{"room": "000001", "outcome": "win", "reason": "deduction"}]
        got = api.match_ListRooms({"id": server.ASYNC_NEWS}, "sa")
        self.assertEqual(got["rooms"], [])
        self.assertEqual(got["csr_async"]["ended"][0]["outcome"], "win")


class Count(unittest.TestCase):
    def test_how_many_async_matches_you_have(self):
        """The room creation window greys out its Async match option at the limit."""
        import server
        h = hub()
        room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here=set())
        api = object.__new__(server.Api)
        api.s, api.hub = h.api.s, h
        h.api.s.sessions = {"sa": "a", "sc": "c"}
        got = api.match_ListRooms({"id": server.ASYNC_COUNT}, "sa")
        self.assertEqual(got, {"rooms": [], "csr_async_count": {"mine": 1, "max": M.ASYNC_MAX_MATCHES}})
        self.assertEqual(api.match_ListRooms({"id": server.ASYNC_COUNT}, "sc")["csr_async_count"]["mine"], 0)


class ForfeitFromList(unittest.TestCase):
    def room(self, roles, here=frozenset()):
        h = hub()
        r = room_in_match(h, roles, here=set(here))
        for pid, role in roles.items():
            if pid.startswith("ai"):
                r.members[pid].update({"bot": True})
                r.members[pid].pop("suspended", None)
        r.forfeited = []

        async def forfeit(pid, message="", reason="", quitters=None):
            r.forfeited.append(pid)
            r.phase = "ended"
            h.async_ended.setdefault(pid, []).append({"room": r.id, "outcome": "abandon", "reason": "abandon"})
        r.forfeit = forfeit
        return h, r

    def test_forfeits_a_match_you_are_away_from(self):
        h, r = self.room({"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL})
        self.assertEqual(run(h.async_forfeit("a", r.id)), "ok")
        self.assertEqual(r.forfeited, ["a"])
        self.assertNotIn("a", h.async_ended)            # no notice about it later

    def test_not_with_a_person_on_your_side(self):
        h, r = self.room({"a": M.ROLE_DETECTIVE, "w": M.ROLE_WATSON, "b": M.ROLE_CRIMINAL, "ai1": M.ROLE_IRENE})
        self.assertEqual(run(h.async_forfeit("a", r.id)), "teammate")
        self.assertEqual(r.forfeited, [])

    def test_an_ai_teammate_is_fine(self):
        h, r = self.room({"a": M.ROLE_DETECTIVE, "ai1": M.ROLE_WATSON, "b": M.ROLE_CRIMINAL, "ai2": M.ROLE_IRENE})
        self.assertEqual(run(h.async_forfeit("a", r.id)), "ok")

    def test_not_someone_elses_match(self):
        h, r = self.room({"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL})
        self.assertEqual(run(h.async_forfeit("c", r.id)), "gone")
        self.assertEqual(run(h.async_forfeit("a", "999999")), "gone")

    def test_through_the_room_list_request(self):
        import server
        h, r = self.room({"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL})
        api = object.__new__(server.Api)
        api.s, api.hub = h.api.s, h
        h.api.s.sessions = {"sa": "a"}
        got = run(api.match_ListRooms({"id": server.ASYNC_FORFEIT + r.id}, "sa"))
        self.assertEqual(got, {"rooms": [], "csr_forfeit": "ok"})


if __name__ == "__main__":
    unittest.main()
