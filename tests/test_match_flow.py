"""A whole match through the server (server/match.py), the way the games drive it: countdown, start, turns
(orders, actions, end of turn) and every way it can end: murder, arrest on the last turn, final deduction
(right, wrong, a teammate who accused wrong), surrender. Only the network is faked."""
import asyncio
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import match

M = match
S, D, W, I = M.ROLE_CRIMINAL, M.ROLE_DETECTIVE, M.ROLE_WATSON, M.ROLE_IRENE
STAGE = {"matchItemCount": 42, "foodCount": 17, "weaponCount": 15}


class FakeStore:
    def __init__(self):
        self.users = {}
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


LOOP = asyncio.new_event_loop()


def run(coro):
    return LOOP.run_until_complete(coro)


def pawn(pid, grid, room, weapon=False, blind=False):
    return {"pawnId": pid, "gridId": grid, "roomId": room, "isHaveWeapon": weapon, "isBlind": blind}


def ref(turn, pawns, **extra):
    """A turn summary as the plugin sends it (reference_data)."""
    d = {"turn": turn, "pawns": pawns}
    d.update(extra)
    return d


# Six characters spread over the mansion: nobody shares a room (room 9, where the murders are, is empty)
APART = [pawn(i, 100 + i * 10, i) for i in range(6)]


class Match:
    """A room of people (player id -> role) taken through the countdown to the start of the match."""

    def __init__(self, roles, killer=0, target=1):
        h = M.Hub(types.SimpleNamespace(s=FakeStore()))
        self.hub = h
        self.s = {pid: session(pid) for pid in roles}
        owner = next(iter(roles))
        r = self.room = M.Room(h, "000001", self.s[owner])
        h.rooms[r.id] = r
        r.settings.update({"capacity": len(roles), "irene_count": list(roles.values()).count(I),
                           "watson_count": list(roles.values()).count(W)})
        for pid, role in roles.items():
            r.members[pid] = {"name": pid, "role": role, "match_count": 0}
            self.s[pid].room = r
            r.sessions[pid] = self.s[pid]
        r.killer, r.target = killer, target
        self.sent = []          # (command, data, who it went to: None = everyone)

        async def control(cmd, data=None):
            self.sent.append((cmd, data, None))
        r.control = control

        async def control_to(pids, cmd, data=None):
            self.sent.append((cmd, data, set(pids)))
        r.control_to = control_to
        r.bot_announce = self._quiet
        self.results = []
        real = r.conclude

        def conclude(winner, extra=None, quitter=None, draws=None):
            self.results.append((winner, quitter, set(draws or ())))
            real(winner, extra, quitter, draws)
        r.conclude = conclude
        with mock.patch.object(M, "COUNTDOWN_SECONDS", 0), \
                mock.patch.object(M.matchlog, "MatchLog", lambda *a, **k: None):
            run(r.p_StartCountDown(self.s[owner], {}))
            run(r.countdown_task)
        for pid in roles:
            run(r.p_PrepareMatchData(self.s[pid], {"additional_data": dict(STAGE)}))

    @staticmethod
    async def _quiet(delay=None):
        pass

    def last(self, cmd):
        return [d for c, d, _ in self.sent if c == cmd][-1]

    def has(self, cmd):
        return any(c == cmd for c, _, _ in self.sent)

    def command(self, summary):
        for pid, s in self.s.items():
            run(self.room.p_SetCommandPhase(s, {"reference_data": summary}))

    def act(self, orders=None):
        """Everyone sends their orders ({player: [order, ...]}); returns what the game gets for each role."""
        orders = orders or {}
        for pid, s in self.s.items():
            run(self.room.p_SetActionPhase(s, {"payload": {"list": orders.get(pid, [])}}))
        return self.last("StartActionPhase")["Data"]

    def turn_end(self, summary):
        for pid, s in self.s.items():
            run(self.room.p_SetTurnEnd(s, {"reference_data": summary}))

    def turn(self, n, end, orders=None):
        self.command(ref(n, APART))
        data = self.act(orders)
        self.turn_end(end)
        return data

    def accuse(self, accusations):
        for s in self.s.values():
            run(self.room.p_SetSelectionPhase(s, {}))
        for pid, killer in accusations.items():
            run(self.room.p_SetAnswerPhase(self.s[pid], {"killer": killer}))


class Start(unittest.TestCase):
    def test_roles_are_kept_and_the_match_starts(self):
        m = Match({"mo": S, "sh": D})
        self.assertEqual(m.room.members["mo"]["role"], S)
        self.assertEqual(m.room.members["sh"]["role"], D)
        self.assertTrue(m.has("StartMatch"))
        self.assertEqual(m.room.phase, "playing")
        self.assertIn(m.room.current_stage, M.STAGES)

    def test_one_item_per_piece_of_furniture(self):
        r = Match({"mo": S, "sh": D}).room
        self.assertEqual(sorted(r.object_items.values()), list(range(42)))
        self.assertEqual(r.food_items, set(range(17)))
        self.assertEqual(r.weapon_items, set(range(17, 32)))

    def test_what_each_role_knows(self):
        m = Match({"mo": S, "sh": D, "ir": I, "wa": W})
        got = {next(iter(to)): d for c, d, to in m.sent if c == "RoleData"}
        self.assertEqual(len(got["mo"]["weaponList"]), 15)        # Moriarty: every weapon and all the food
        self.assertEqual(len(got["mo"]["foodList"]), 17)
        for pid in ("sh", "ir", "wa"):                              # the rest: 2 food spots and no weapons
            self.assertEqual(got[pid]["weaponList"], [])
            self.assertEqual(len(got[pid]["foodList"]), M.FOOD_OPEN_COUNT)

    def test_every_role_picked_is_kept(self):
        m = Match({"mo": S, "sh": D, "ir": I, "wa": W})
        self.assertEqual({p: mb["role"] for p, mb in m.room.members.items()}, {"mo": S, "sh": D, "ir": I, "wa": W})

    def test_two_players_asking_for_moriarty(self):
        m = Match({"a": S, "b": S, "c": D})
        roles = sorted(mb["role"] for mb in m.room.members.values())
        self.assertEqual(roles.count(S), 1)


class Turns(unittest.TestCase):
    def test_a_turn_goes_through_every_phase(self):
        m = Match({"mo": S, "sh": D})
        m.command(ref(1, APART))
        self.assertEqual(m.last("StartCommandPhase")["Turn"], 1)
        data = m.act({"sh": [{"pawnId": 2, "type": 1, "grid": 150, "targetId": -1}]})
        self.assertEqual(set(data), {"detective", "criminal", "irene", "watson"})
        moved = [c for c in data["detective"]["commandList"] if c["pawnId"] == 2]
        self.assertEqual(moved[0]["grid"], 150)
        m.turn_end(ref(1, APART))
        self.assertEqual(m.last("StartTransitionPhase")["Turn"], 1)
        self.assertEqual(m.results, [])

    def test_everyone_is_waited_for(self):
        m = Match({"mo": S, "sh": D})
        run(m.room.p_SetCommandPhase(m.s["mo"], {"reference_data": ref(1, APART)}))
        self.assertFalse(m.has("StartCommandPhase"))
        run(m.room.p_SetCommandPhase(m.s["sh"], {"reference_data": ref(1, APART)}))
        self.assertTrue(m.has("StartCommandPhase"))

    def test_furniture_searched_twice_in_one_turn_gives_the_same_item(self):
        m = Match({"mo": S, "sh": D})
        search = {"type": M.INSTRUCT_SEARCH, "grid": 100, "targetId": 7}
        data = m.turn(1, ref(1, APART), {"mo": [dict(search, pawnId=0)], "sh": [dict(search, pawnId=2)]})
        items = {c["pawnId"]: c["itemId"] for c in data["detective"]["commandList"] if c["pawnId"] in (0, 2)}
        self.assertEqual(items[0], m.room.object_items[7])
        self.assertEqual(items[2], items[0])
        data = m.turn(2, ref(2, APART), {"sh": [dict(search, pawnId=3)]})
        later = [c for c in data["detective"]["commandList"] if c["pawnId"] == 3][0]
        self.assertEqual(later["itemId"], -1)                       # searched before: nothing left


class Endings(unittest.TestCase):
    def test_murder(self):
        m = Match({"mo": S, "sh": D})
        alone = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9)] + APART[2:]
        m.turn(1, ref(1, alone))
        self.assertTrue(m.last("StartResultPhase")["Data"]["isKill"])
        self.assertEqual(m.results[0][0], "moriarty")
        self.assertEqual(m.room.phase, "ended")

    def test_no_murder_without_a_weapon(self):
        m = Match({"mo": S, "sh": D})
        m.turn(1, ref(1, [pawn(0, 200, 9), pawn(1, 200, 9)] + APART[2:]))
        self.assertFalse(m.has("StartResultPhase"))

    def test_a_witness_stops_the_murder(self):
        m = Match({"mo": S, "sh": D})
        seen = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9), pawn(2, 210, 9)] + APART[3:]
        m.turn(1, ref(1, seen))
        self.assertFalse(m.has("StartResultPhase"))

    def test_an_unconscious_witness_does_not_count(self):
        m = Match({"mo": S, "sh": D})
        seen = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9), pawn(2, 210, 9, blind=True)] + APART[3:]
        m.turn(1, ref(1, seen))
        self.assertTrue(m.last("StartResultPhase")["Data"]["isKill"])

    def test_in_a_blackout_only_the_same_square_sees(self):
        m = Match({"mo": S, "sh": D})
        dark = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9), pawn(2, 210, 9)] + APART[3:]
        m.turn(1, ref(1, dark, isBlack=1))
        self.assertTrue(m.last("StartResultPhase")["Data"]["isKill"])

    def test_last_turn_without_a_murder_is_an_arrest(self):
        m = Match({"mo": S, "sh": D})
        m.turn(1, ref(1, APART, isLastTurn=1))
        self.assertFalse(m.last("StartResultPhase")["Data"]["isKill"])
        self.assertEqual(m.results[0][0], "sherlock")

    def test_right_accusation_wins(self):
        m = Match({"mo": S, "sh": D})
        m.accuse({"sh": 0})
        self.assertEqual(m.results[0][0], "sherlock")
        self.assertEqual(m.last("StartAnswerPhase")["Data"]["selections"], [{"player_id": "sh", "killer": 0}])

    def test_wrong_accusation_is_a_draw(self):
        m = Match({"mo": S, "sh": D})
        m.accuse({"sh": 3})
        self.assertEqual(m.results[0][0], "draw")

    def test_a_teammate_who_accused_wrong_only_draws(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        m.accuse({"sh": 0, "wa": 4})
        winner, _, draws = m.results[0]
        self.assertEqual(winner, "sherlock")
        self.assertEqual(draws, {"wa"})

    def test_only_one_answer_per_player(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        for s in m.s.values():
            run(m.room.p_SetSelectionPhase(s, {}))
        run(m.room.p_SetAnswerPhase(m.s["sh"], {"killer": 3}))
        run(m.room.p_SetAnswerPhase(m.s["sh"], {"killer": 0}))      # a second answer is ignored
        run(m.room.p_SetAnswerPhase(m.s["wa"], {"killer": 4}))
        self.assertEqual(m.results[0][0], "draw")

    def test_surrender_alone_loses(self):
        m = Match({"mo": S, "sh": D})
        run(m.room.p_Abandon(m.s["mo"], {"message": "{}"}))
        self.assertEqual(m.results[0][:2], ("sherlock", "mo"))
        self.assertEqual(m.last("Abandon")["Data"]["csr_winner"], "sherlock")

    def test_surrender_with_a_teammate_asks_them_first(self):
        m = Match({"mo": S, "ir": I, "sh": D})
        run(m.room.p_Abandon(m.s["mo"], {"message": "{}"}))
        self.assertEqual(m.results, [])
        self.assertTrue(m.has("CsrSurrenderVote"))
        run(m.room.p_Abandon(m.s["ir"], {"message": '{"csr_vote": "yes"}'}))
        self.assertEqual(m.results[0][0], "sherlock")
        self.assertEqual(m.results[0][1], {"mo", "ir"})

    def test_the_result_goes_on_each_profile(self):
        m = Match({"mo": S, "sh": D})
        m.accuse({"sh": 0})
        users = m.hub.api.s.users
        self.assertEqual(set(users), {"mo", "sh"})
        self.assertNotEqual(users["mo"], {"name": "mo", "match_count": 0})


class Settings(unittest.TestCase):
    def room(self, **settings):
        r = M.Room(M.Hub(types.SimpleNamespace(s=FakeStore())), "000001", session("a"))
        r.settings.update(settings)
        r.clamp_turns()
        return r.settings

    def test_turn_time_10_to_999(self):
        self.assertEqual(self.room(time_limit=5)["time_limit"], 10)
        self.assertEqual(self.room(time_limit=10)["time_limit"], 10)
        self.assertEqual(self.room(time_limit=5000)["time_limit"], 999)
        self.assertEqual(self.room(time_limit="x")["time_limit"], 180)

    def test_turns_1_to_99(self):
        self.assertEqual(self.room(max_turn=0)["max_turn"], 1)
        self.assertEqual(self.room(max_turn=150)["max_turn"], 99)


if __name__ == "__main__":
    unittest.main()
