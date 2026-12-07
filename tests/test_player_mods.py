"""Players' mods and models on a standalone server: each player's go once they are gone (server.py _mods_kept and
_mods_cleanup), and a player's new offer replaces the one they made before (modroom.py, modelroom.py)."""
import hashlib
import io
import os
import shutil
import tempfile
import time
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import modelpack
import modelroom
import modpack
import modroom
import server
import sessions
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

    def test_host_question_has_a_shorter_grace(self):
        self.assertTrue(server._mods_kept(app(seen={"a": 5}), "a", server.GUEST_GONE))
        self.assertFalse(server._mods_kept(app(seen={"a": server.GUEST_GONE + 1}), "a", server.GUEST_GONE))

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


class EditedMods(unittest.TestCase):
    """An edited mod keeps its id (it depends on its folder only): its contents tell it from the room's version."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        pack_of(self.tmp, "a1")
        self.folder = os.path.join(self.tmp, "src", "a1")

    def own(self, text):
        modpack.set_text(self.folder, "s", text)
        return modpack.room_set([modpack.load_mod(self.folder, "owner")])

    def test_a_new_message_changes_the_digest_not_the_id(self):
        old, new = self.own("hello"), self.own("bye")
        self.assertEqual(list(modpack.mod_digests(old)), list(modpack.mod_digests(new)))
        self.assertNotEqual(modpack.mod_digests(old), modpack.mod_digests(new))
        self.assertEqual(modpack.mod_digests(new), modpack.mod_digests(self.own("bye")))

    def test_the_servers_summary_has_the_same_digest(self):
        room = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True)
        own = self.own("hello")
        room.offer(modpack.pack(own), "Ann", "pa")
        self.assertEqual({m["uid"]: m["hash"] for m in modpack.summary(room.rs)["mods"]}, modpack.mod_digests(own))

    def test_the_edited_version_replaces_the_one_in_the_room(self):
        room = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True)
        room.offer(modpack.pack(self.own("hello")), "Ann", "pa")
        self.assertEqual(room.offer(modpack.pack(self.own("bye")), "Ann", "pa"), "accepted")
        self.assertEqual([s["text"] for s in room.rs["stamps"]], ["bye"])

    def test_launcher_sees_what_to_offer(self):
        old, new = self.own("hello"), self.own("bye")
        uid = next(iter(modpack.mod_digests(new)))
        self.assertEqual(sessions._own_changed(new, modpack.mod_digests(old)), [uid])     # changed
        self.assertEqual(sessions._own_changed(new, modpack.mod_digests(new)), [])        # the same
        self.assertEqual(sessions._own_changed(new, {}), [uid])                           # not in the room
        self.assertEqual(sessions._own_changed(new, {uid: ""}), [])                       # older server: can't tell


class RoomModelsAsk(unittest.TestCase):
    """Joining a room with 3D models asks only when some of their files aren't on this PC yet."""
    INFO = {"hash": "h", "models": 2, "anims": 1, "bytes": 9_000_000}

    def models(self, missing):
        ms = {"files": {"a": {"size": 4_000_000}, "b": {"size": 5_000_000}}}
        with mock.patch.object(core, "room_model_list", return_value=ms),                 mock.patch.object(core, "models_missing", return_value=missing):
            return sessions._room_model_list("http://x", "", self.INFO)

    def asked(self, models):
        shown = []
        ctx = types.SimpleNamespace(confirm_mods=lambda info: shown.append(info) or True, log=lambda *a: None)
        with mock.patch.object(core, "my_room_set", return_value=modpack.room_set([])):
            sessions._room_mods(ctx, {}, "http://x", "", None, models)
        return shown

    def test_all_on_this_pc_no_question(self):
        self.assertEqual(self.models([])["missing"], 0)
        self.assertEqual(self.asked(self.models([])), [])

    def test_asks_with_the_size_of_what_downloads(self):
        [shown] = self.asked(self.models(["b"]))
        self.assertIn("5.0", shown["mods"][0]["text"])

    def test_files_on_this_pc_are_told_by_contents_not_name(self):
        tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, tmp, True)
        kept, other = b"kept model", b"same name, other model"
        with open(os.path.join(tmp, hashlib.sha256(kept).hexdigest() + ".glb"), "wb") as f:
            f.write(kept)
        with open(os.path.join(tmp, hashlib.sha256(other).hexdigest() + ".glb"), "wb") as f:
            f.write(b"a file with that name but other contents")
        ms = {"files": {hashlib.sha256(kept).hexdigest(): {}, hashlib.sha256(other).hexdigest(): {}}}
        with mock.patch.object(core, "temp_models_dir", return_value=tmp),                 mock.patch.object(core, "my_model_set", return_value={"files": {}}):
            self.assertEqual(core.models_missing(ms), [hashlib.sha256(other).hexdigest()])

    def test_a_room_without_models(self):
        self.assertIsNone(sessions._room_model_list("http://x", "", {"hash": ""}))
        self.assertEqual(self.asked(None), [])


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


class HostModelsAsk(unittest.TestCase):
    """Host: a guest's 3D models are asked about only while the guest is around (sessions._host_models_watcher)."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.room = modelroom.ModelRoom(offers_dir=os.path.join(self.tmp, "offers"))
        self.here = {"pa"}
        self.srv = types.SimpleNamespace(models=self.room, player_here=lambda pid: pid in self.here)
        self.asked, self.logs, self.answer = [], [], False
        self.cfg = {"game_dir": self.tmp}
        self.ctx = types.SimpleNamespace(log=self.logs.append, confirm_offer=self.confirm)

    def confirm(self, info, gone):
        self.asked.append(info["player"])
        return None if gone() else self.answer

    def offer(self, pid="pa"):
        ms = dict(modelpack.empty(), swaps={"PawnTypeData_B": "PawnTypeData_E"})
        ms["hash"] = modelpack.set_hash(ms)
        return self.room.offer(modelpack.manifest(ms), pid.upper(), pid)

    def check(self):
        with mock.patch.object(core, "live_mode", return_value=True), \
                mock.patch.object(core, "my_model_set", return_value=modelpack.empty()), \
                mock.patch.object(core, "install_models"):
            sessions._host_models_watcher(self.ctx, self.cfg, self.srv)()

    def test_asked_while_the_guest_is_here(self):
        self.answer = True
        status, oid, _ = self.offer()
        self.assertEqual(status, "pending")
        self.check()
        self.assertEqual(self.asked, ["PA"])
        self.assertEqual(self.room.state(oid)[0], "accepted")

    def test_guest_gone_before_asking_is_dropped(self):
        _, oid, _ = self.offer()
        self.here.clear()
        self.check()
        self.assertEqual(self.asked, [])
        self.assertEqual(self.room.state(oid)[0], "rejected")
        self.assertEqual(self.room.pending_list(), [])

    def test_guest_leaving_during_the_question_drops_it(self):
        _, oid, _ = self.offer()
        self.ctx.confirm_offer = lambda info, gone: self.here.clear() or (None if gone() else True)
        self.check()
        self.assertEqual(self.room.state(oid)[0], "rejected")

    def test_never_accept(self):
        self.cfg["guest_models"] = "never"
        _, oid, _ = self.offer()
        self.check()
        self.assertEqual(self.asked, [])
        self.assertEqual(self.room.state(oid)[0], "rejected")

    def test_offered_again_after_no_is_asked_again(self):
        self.offer()
        self.check()
        self.offer()
        self.check()
        self.assertEqual(self.asked, ["PA", "PA"])


if __name__ == "__main__":
    unittest.main()
