"""Players' mods and models on a standalone server: each player's go once they are gone (server.py _mods_kept and
_mods_cleanup), and a player's new offer replaces the one they made before (modroom.py, modelroom.py)."""
import io
import os
import shutil
import tempfile
import time
import types
import unittest

import _paths  # noqa: F401
import modelpack
import modelroom
import modpack
import modroom
import server
from PIL import Image

GONE = server.IDLE_RESET + 1


def room(members, phase="playing", recorded=False):
    return types.SimpleNamespace(members={p: {} for p in members}, phase=phase, recorded=recorded)


def app(rooms=(), connected=(), seen=None, last_seen_ago=GONE):
    hub = types.SimpleNamespace(sessions=[types.SimpleNamespace(player_id=p) for p in connected],
                                rooms={str(i): r for i, r in enumerate(rooms)},
                                seen={p: time.time() - ago for p, ago in (seen or {}).items()})
    return {"hub": hub, "last_seen": [time.time() - last_seen_ago]}


class ModsKept(unittest.TestCase):
    def test_gone_with_no_seat(self):
        self.assertFalse(server._mods_kept(app(seen={"a": GONE}), "a"))

    def test_connected(self):
        self.assertTrue(server._mods_kept(app(connected=["a"]), "a"))

    def test_left_recently(self):
        self.assertTrue(server._mods_kept(app(seen={"a": 5}), "a"))

    def test_others_connected_do_not_keep_them(self):
        self.assertFalse(server._mods_kept(app(connected=["b"], seen={"a": GONE}), "a"))

    def test_seat_in_a_match_going(self):
        self.assertTrue(server._mods_kept(app([room(["a", "b"])], seen={"a": GONE}), "a"))

    def test_seat_in_a_match_over(self):
        self.assertFalse(server._mods_kept(app([room(["a"], phase="ended")], seen={"a": GONE}), "a"))
        self.assertFalse(server._mods_kept(app([room(["a"], recorded=True)], seen={"a": GONE}), "a"))

    def test_older_launcher_offer_stays_while_anyone_is_around(self):
        self.assertTrue(server._mods_kept(app(connected=["b"]), ""))
        self.assertTrue(server._mods_kept(app(last_seen_ago=5), ""))
        self.assertFalse(server._mods_kept(app(), ""))


def pack_of(tmp, *names):
    """A pack with one mod per name, each with one stamp."""
    folders = []
    for n in names:
        d = os.path.join(tmp, "src", n, "stamps")
        os.makedirs(d, exist_ok=True)
        buf = io.BytesIO()
        Image.new("RGBA", (64, 64), (len(n) * 40 % 255, 0, 0, 255)).save(buf, "PNG")
        with open(os.path.join(d, "s.png"), "wb") as f:
            f.write(buf.getvalue())
        folders.append(os.path.dirname(d))
    return modpack.pack(modpack.room_set([modpack.load_mod(f, "owner") for f in folders]))


class ModRoomPlayers(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.room = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True)

    def tearDown(self):
        shutil.rmtree(self.tmp, ignore_errors=True)

    def uids(self):
        return sorted(m["name"] for m in self.room.rs["mods"])

    def test_drop_only_that_player(self):
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1"), "Ann", "pa"), "accepted")
        self.assertEqual(self.room.offer(pack_of(self.tmp, "b1"), "Ben", "pb"), "accepted")
        self.assertEqual(self.room.owners(), {"pa", "pb"})
        self.assertEqual(self.room.drop_players({"pa"}), ["Ann"])
        self.assertEqual(self.uids(), ["b1"])
        self.assertEqual(self.room.drop_players({"pa"}), [])

    def test_new_offer_replaces_the_old_one(self):
        self.room.offer(pack_of(self.tmp, "a1"), "Ann", "pa")
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1", "a2"), "Ann", "pa"), "accepted")
        self.assertEqual(self.uids(), ["a1", "a2"])
        self.assertEqual(len(self.room.accepted), 1)
        self.room.offer(pack_of(self.tmp, "a2"), "Ann", "pa")
        self.assertEqual(self.uids(), ["a2"])

    def test_replaced_offer_stays_accepted_when_the_host_decides(self):
        self.room.auto_accept = False
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1"), "Ann", "pa"), "pending")
        self.room.answer(self.room.pending_list()[0]["id"], True)
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1", "a2"), "Ann", "pa"), "accepted")
        self.assertEqual(self.uids(), ["a1", "a2"])


class ModelRoomPlayers(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.room = modelroom.ModelRoom(offers_dir=os.path.join(self.tmp, "offers"))

    def tearDown(self):
        shutil.rmtree(self.tmp, ignore_errors=True)

    def accept(self, oid, pid, shas):
        have = {}
        for s in shas:
            path = self.room.upload_path(s)
            open(path, "wb").close()
            have[s] = path
        ms = dict(modelpack.empty(), files={s: {} for s in shas})
        self.room.accepted[oid] = {"player": pid.upper(), "pid": pid, "ms": ms, "have": have}
        return have

    def test_drop_keeps_files_another_offer_uses(self):
        a = self.accept("a", "pa", ["1", "2"])
        self.accept("b", "pb", ["2"])
        self.assertEqual(self.room.drop_players({"pa"}), ["PA"])
        self.assertFalse(os.path.exists(a["1"]))
        self.assertTrue(os.path.exists(a["2"]))
        self.assertEqual(self.room.owners(), {"pb"})


if __name__ == "__main__":
    unittest.main()
