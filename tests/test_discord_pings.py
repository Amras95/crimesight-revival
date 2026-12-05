"""Discord pings for async matches (server/discordping.py): who gets pinged and when, the result pings, and the
launcher's link endpoint."""
import asyncio
import time
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import discordping
import match
from test_async_matches import hub, orders, room_in_match, run

M = match
CFG = {"webhook": "https://discord.invalid/hook", "client_id": "123", "client_secret": "s"}


def with_discord(h, linked=("a", "b")):
    """Discord on that hub; the linked players' Discord ids are "id-<player>". d.sent: (ids pinged, text)."""
    h.api.s.db = {"users": h.api.s.users}
    for pid in linked:
        h.api.s.user(pid)["discord"] = {"id": "id-" + pid, "name": pid.upper()}
    d = discordping.Discord(CFG, h.api.s)
    d.sent = []
    d.post = lambda text, ids: d.sent.append((sorted(set(ids)), text)) if ids else None
    h.discord = d
    return d


class YourTurn(unittest.TestCase):
    def setUp(self):
        self.h = hub()
        self.r = room_in_match(self.h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here={"a"})
        self.d = with_discord(self.h)
        run(self.r.p_SetActionPhase(self.r.sessions["a"], orders()))

    def test_not_right_away(self):
        self.d.check(self.h, self.r)
        self.assertEqual(self.d.sent, [])

    def test_pinged_once_per_phase(self):
        self.r.async_since = time.time() - discordping.PING_AFTER
        self.d.check(self.h, self.r)
        self.d.check(self.h, self.r)
        self.assertEqual([ids for ids, _ in self.d.sent], [["id-b"]])         # a is there and already sent theirs
        self.assertEqual(self.d.sent[0][1], f"Your turn in async match {self.r.id}: <@id-b> (2d 23h left)")
        self.r.async_since = time.time() - discordping.PING_AFTER   # the next phase
        self.d.check(self.h, self.r)
        self.assertEqual(len(self.d.sent), 2)

    def test_reminder_under_a_day(self):
        self.r.async_since = time.time() - discordping.PING_AFTER
        self.d.check(self.h, self.r)
        later = self.r.async_since + M.ASYNC_DEADLINE - 3600     # the same phase, an hour before the end
        with mock.patch("time.time", return_value=later):
            self.d.check(self.h, self.r)
            self.d.check(self.h, self.r)
        self.assertEqual(len(self.d.sent), 2)
        self.assertIn("Still your turn", self.d.sent[1][1])
        self.assertIn("(1h left)", self.d.sent[1][1])

    def test_through_the_watch_loop(self):
        self.r.async_since = time.time() - discordping.PING_AFTER
        with mock.patch.object(M, "ASYNC_CHECK", 0):
            async def once():
                self.h.ensure_async_watch()
                await asyncio.sleep(0.01)
                self.h.async_task.cancel()
            run(once())
        self.assertEqual([ids for ids, _ in self.d.sent], [["id-b"]])


class Ended(unittest.TestCase):
    def finish(self, roles, here, winner, quitter=None, draws=None):
        h = hub()
        r = room_in_match(h, roles, here=here)
        for pid in roles:
            if pid.startswith("ai"):
                r.members[pid]["bot"] = True
        del r.conclude                          # the real one, which writes the results
        r.mlog = None
        d = with_discord(h)
        with mock.patch.object(M.stats, "record_match", return_value=0):
            r.conclude(winner, quitter=quitter, draws=draws)
        return h, r, d

    def test_one_message_for_the_whole_match(self):
        h, r, d = self.finish({"a": M.ROLE_DETECTIVE, "c": M.ROLE_WATSON, "b": M.ROLE_CRIMINAL,
                               "ai1": M.ROLE_IRENE}, {"a"}, "sherlock")
        self.assertEqual(d.sent, [(["id-a", "id-b"], f"Async match {r.id}: <@id-a> and c won vs <@id-b> and ai1")])
        self.assertNotIn("a", h.async_ended)                         # a was there: no home-screen notice
        self.assertEqual(len(h.async_ended["b"]), 1)

    def test_surrender(self):
        h, r, d = self.finish({"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, set(), "sherlock", quitter="b")
        self.assertEqual(d.sent[0][1], f"Async match {r.id}: <@id-a> won, <@id-b> surrendered")

    def test_draw(self):
        h, r, d = self.finish({"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, {"a"}, "draw")
        self.assertEqual(d.sent[0][1], f"Async match {r.id}: draw, <@id-a> vs <@id-b>")

    def test_teammate_who_accused_wrong_draws(self):
        h, r, d = self.finish({"a": M.ROLE_DETECTIVE, "c": M.ROLE_WATSON, "b": M.ROLE_CRIMINAL,
                               "ai1": M.ROLE_IRENE}, {"a"}, "sherlock", draws={"c"})
        self.assertEqual(d.sent[0][1], f"Async match {r.id}: <@id-a> won vs <@id-b> and ai1, c drew")

    def test_no_result(self):
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here=set())
        d = with_discord(h)
        run(r.async_expire())
        self.assertEqual(d.sent, [(["id-a", "id-b"], f"Async match {r.id}: no result, <@id-a> and <@id-b> ran "
                                                     "out of time")])

    def test_nobody_linked_no_message(self):
        h = hub()
        r = room_in_match(h, {"a": M.ROLE_DETECTIVE, "b": M.ROLE_CRIMINAL}, here=set())
        d = with_discord(h, linked=())
        run(r.async_expire())
        self.assertEqual(d.sent, [])

    def test_names_are_plain_text(self):
        self.assertEqual(discordping._plain("**Bo_b**"), r"\*\*Bo\_b\*\*")

    def test_only_linked_players_get_pinged(self):
        d = discordping.Discord(CFG, None)
        sent = []

        async def send(content, ids):
            sent.append((content, ids))
        d._send = send

        async def go():
            d.post("hi", ["42", "42"])
            d.post("nobody", [])
            await asyncio.sleep(0)
        run(go())
        self.assertEqual(sent, [("hi", ["42"])])


class Link(unittest.TestCase):
    def call(self, h, method, body):
        import server
        req = types.SimpleNamespace(app={"hub": h}, method=method, headers={}, query=body if method == "GET" else {})

        async def js():
            return body
        req.json = js
        resp = run(server.handle_discord(req))
        import json
        return resp.status, json.loads(resp.text)

    def test_link_state_and_unlink(self):
        import server
        h = hub()
        h.api.s.db = {"users": h.api.s.users}
        h.discord = discordping.Discord(CFG, h.api.s)
        pid, _ = server.derived_ids(3, "765")

        async def link(p, code, uri):
            h.api.s.user(p)["discord"] = {"id": "42", "name": "Ashen"}
            return "Ashen"
        h.discord.link = link
        self.assertEqual(self.call(h, "GET", {"platform_id": "765"}), (200, {"linked": None}))
        self.assertEqual(self.call(h, "POST", {"platform_id": "765", "code": "c", "redirect_uri": "u"}),
                         (200, {"linked": "Ashen"}))
        self.assertEqual(h.api.s.user(pid)["discord"]["id"], "42")
        self.assertEqual(self.call(h, "POST", {"platform_id": "765", "unlink": True}), (200, {"linked": None}))

    def test_server_without_discord(self):
        self.assertEqual(self.call(hub(), "GET", {"platform_id": "765"})[0], 404)

    def test_duration(self):
        self.assertEqual(discordping.duration(2 * 86400 + 5 * 3600 + 59), "2d 5h")
        self.assertEqual(discordping.duration(10), "1h")


if __name__ == "__main__":
    unittest.main()
