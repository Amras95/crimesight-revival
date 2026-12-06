"""Discord: the status the launcher shows while you play (sessions.presence_activity), what the server tells it about
your room (match.Room.presence, never the roles), the invites' join code (discordrpc) and the room an invite asks
the server for by its id (server.Api.match_ListRooms)."""
import os
import tempfile
import types
import unittest

import _paths  # noqa: F401
import core
import discordrpc
import i18n
import match
import server
import sessions


def room(**kw):
    r = dict(id="r1", playing=False, players=2, capacity=4, turn=0, max_turn=10)
    r.update(kw)
    return r


class Activity(unittest.TestCase):
    def setUp(self):
        i18n.set_lang("en")

    def test_menus(self):
        a = sessions.presence_activity("join", None, 100)
        self.assertEqual((a["details"], a["state"], a["timestamps"]["start"]), ("Playing online", "In the menus", 100))
        self.assertNotIn("party", a)

    def test_room_with_party(self):
        a = sessions.presence_activity("host", room(), 5, ["1.2.3.4:18080", "26.1.2.3:18080"], "", "Ashen")
        self.assertEqual((a["details"], a["state"]), ("Hosting a game", "In a room"))
        self.assertEqual(a["party"]["size"], [2, 4])
        self.assertEqual(discordrpc.parse_secret(a["secrets"]["join"]),
                         {"room": "r1", "inviter": "Ashen", "addresses": ["1.2.3.4:18080", "26.1.2.3:18080"],
                          "password": ""})

    def test_no_invites_when_full_playing_or_solo(self):
        self.assertNotIn("secrets", sessions.presence_activity("join", room(players=4), 0, ["a:1"]))
        self.assertNotIn("secrets", sessions.presence_activity("join", room(playing=True), 0, ["a:1"]))
        self.assertNotIn("secrets", sessions.presence_activity("solo", room(), 0, ["a:1"]))

    def test_match_turn(self):
        self.assertEqual(sessions.presence_activity("join", room(playing=True, turn=3), 0)["state"],
                         "In a match · Turn 3 of 10")
        self.assertEqual(sessions.presence_activity("join", room(playing=True), 0)["state"], "In a match")
        self.assertEqual(sessions.presence_activity("join", room(playing=True, turn=3, **{"async": True}), 0)["state"],
                         "In an async match")

    def test_solo_has_no_party(self):
        self.assertNotIn("party", sessions.presence_activity("solo", room(), 0))

    def test_party_differs_by_server(self):
        a = sessions.presence_activity("join", room(), 0, ["a:1"])["party"]["id"]
        b = sessions.presence_activity("join", room(), 0, ["b:1"])["party"]["id"]
        self.assertNotEqual(a, b)

    def test_every_language_has_the_texts(self):
        for lang in i18n.LANGS:
            for key in ("presence_solo", "presence_host", "presence_join", "presence_menu", "presence_room",
                        "presence_match", "presence_turn", "presence_async"):
                self.assertIn(key, i18n.S[lang], (lang, key))
            self.assertIn("{turn}", i18n.S[lang]["presence_turn"], lang)


class OwnAddresses(unittest.TestCase):
    def test_public_then_vpn_then_home_network(self):
        real = core.socket.getaddrinfo
        core.socket.getaddrinfo = lambda *a, **k: [(2, 1, 6, "", (ip, 0)) for ip in
                                                    ("192.168.0.11", "26.139.198.229", "127.0.0.1", "1.2.3.4")]
        try:
            self.assertEqual(core.own_addresses(18080, "1.2.3.4"),
                             ["1.2.3.4:18080", "26.139.198.229:18080", "192.168.0.11:18080"])
        finally:
            core.socket.getaddrinfo = real


class JoinCode(unittest.TestCase):
    def test_round_trip_with_pipes_in_password(self):
        code = discordrpc.join_secret(["151.145.39.180:18080"], "123456", "a|b", "An|n")
        self.assertEqual(discordrpc.parse_secret(code),
                         {"room": "123456", "inviter": "An n", "addresses": ["151.145.39.180:18080"], "password": "a|b"})

    def test_several_addresses_local_ones_left_out_and_only_what_fits(self):
        addrs = ["127.0.0.1:18080", "203.0.113.7:18080", "26.139.198.229:18080", "192.168.1.20:18080"]
        code = discordrpc.join_secret(addrs + ["10.%d.0.1:18080" % i for i in range(20)], "123456", "pw", "Ashen")
        got = discordrpc.parse_secret(code)["addresses"]
        self.assertEqual(got[:3], addrs[1:])
        self.assertLessEqual(len(code.encode()), discordrpc.SECRET_MAX)

    def test_no_code_for_addresses_only_this_pc_reaches(self):
        for address in ("127.0.0.1:18080", "http://127.0.0.1:18080", "localhost:18080", "[::1]:18080"):
            self.assertEqual(discordrpc.join_secret([address], "1"), "", address)
        self.assertNotEqual(discordrpc.join_secret(["26.10.20.30:18080"], "1"), "")
        self.assertNotEqual(discordrpc.join_secret(["[2001:db8::1]:18080"], "1"), "")

    def test_too_long_or_not_ours(self):
        self.assertEqual(discordrpc.join_secret(["x" * 200], "1"), "")
        self.assertIsNone(discordrpc.parse_secret("something else"))
        self.assertIsNone(discordrpc.parse_secret(""))


class RoomById(unittest.TestCase):
    """A Discord invite hands the game a room id; the game asks the server for it before offering it."""

    def setUp(self):
        self.api = server.Api(server.Store(os.path.join(tempfile.mkdtemp(), "db.json")), None)
        self.api.hub = match.Hub(self.api)
        self.room = match.Room(self.api.hub, "123456", owner=types.SimpleNamespace(player_id="own"))
        self.room.settings.update(capacity=4, private=True)
        self.api.hub.rooms[self.room.id] = self.room

    def ids(self, rid):
        return [r["id"] for r in self.api.match_ListRooms({"limit": 1, "id": rid}, "nobody")["rooms"]]

    def test_private_room_waiting_for_players(self):
        self.assertEqual(self.ids("123456"), ["123456"])

    def test_not_once_playing_or_unknown(self):
        self.room.phase = "playing"
        self.assertEqual(self.ids("123456"), [])
        self.assertEqual(self.ids("999999"), [])


class RoomPresence(unittest.TestCase):
    def make(self, phase):
        r = match.Room.__new__(match.Room)
        r.id, r.phase, r.recorded, r.turn = "r1", phase, False, 4
        r.settings = {"capacity": 4, "max_turn": 10}
        r.members = {"a": {"role": match.ROLE_CRIMINAL}, "b": {"role": match.ROLE_DETECTIVE}, "ai": {"bot": True}}
        r.sessions = {p: types.SimpleNamespace(ws=types.SimpleNamespace(closed=False), replay=None) for p in "ab"}
        return r

    def test_no_roles(self):
        p = self.make("command").presence()
        self.assertEqual(p, {"id": "r1", "playing": True, "async": False, "players": 2, "capacity": 4,
                             "turn": 4, "max_turn": 10})

    def test_lobby(self):
        p = self.make("lobby").presence()
        self.assertEqual((p["playing"], p["turn"], p["players"]), (False, 0, 2))


if __name__ == "__main__":
    unittest.main()
