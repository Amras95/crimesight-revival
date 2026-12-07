"""Stage creator: what a layout turns into (stagelayout.derive / compile_layout), saving and naming
(core.stage_save / stage_name_taken / stage_import) and the room's stage check (stageroom.StageRoom).

The catalogue here is a tiny made-up one (the real one is read from the player's game): two 1x1 rooms side by side,
with a door between them, windows outside and one piece of furniture."""
import copy
import json
import os
import shutil
import tempfile
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import stagelayout
import stageroom

SQUARE = [[-3, -3, 3, -3, 3, 3], [-3, -3, 3, 3, -3, 3]]
ROOM = {"w": 1, "d": 1, "cells": [[0, 0]], "child": [], "inner": [], "floor": SQUARE, "block": [],
        "outline": [[-3, -3, 3, -3], [3, -3, 3, 3], [3, 3, -3, 3], [-3, 3, -3, -3]],
        "edges": [{"x": 3, "z": 0, "nx": 1, "nz": 0, "open": True}, {"x": -3, "z": 0, "nx": -1, "nz": 0, "open": True},
                  {"x": 0, "z": 3, "nx": 0, "nz": 1, "open": True}, {"x": 0, "z": -3, "nx": 0, "nz": -1, "open": True}]}


def piece(kind, edge, where, x, z, yaw=0, breakable=False, **kw):
    return dict({"name": f"{kind}{edge}", "kind": kind, "model": kind, "x": x, "y": 0, "z": z, "yaw": yaw,
                 "edge": edge, "where": where, "breakable": breakable}, **kw)


CAT = {"version": 3, "types": {"A": ROOM}, "stages": {"S": {
    "scene": "S", "file": "level1",
    "rooms": [{"name": "R1", "type": "A", "x": 0, "z": 0, "yaw": 0, "i": 0, "j": 0, "entrance": True, "carried": []},
              {"name": "R2", "type": "A", "x": 6, "z": 0, "yaw": 0, "i": 1, "j": 0, "entrance": False, "carried": []}],
    "pieces": [piece("door", [3, 0], "int", 3, 0.5, 90),
               piece("window", [0, 3], "ext", 0, 3, breakable=True),
               piece("window", [6, 3], "ext", 6, 3),
               piece("shelf", [3, 3], "int", 3, 3, side=1)],
    "wolves": [[0, 3]], "gas": [[1.5, 1.5]], "byways": [], "spawns": [[0, 0]]},
    # another stage: its room comes with an interior door of its own (loaded from the game's kit when used in S)
    "T": {"scene": "T", "file": "level2", "pieces": [piece("door", [0, 0], "inner", 0.5, 0, model="In_door00")],
          "rooms": [{"name": "Yokn_T_R9 (1)", "type": "A", "x": 0, "z": 0, "yaw": 0, "i": 0, "j": 0, "entrance": False,
                     "carried": [{"piece": 0, "kind": "door", "where": "inner", "lx": 0.5, "lz": 0, "lyaw": 0, "ex": 0, "ez": 0}]}],
          "wolves": [], "gas": [], "byways": [], "spawns": []}}}


def layout(**change):
    lay = stagelayout.default_layout(CAT, "S")
    lay.update(change)
    return lay


def codes(d):
    return [p["code"] for p in d["problems"] if p["level"] == "error"]


class Derive(unittest.TestCase):
    def test_original_rebuilds_as_it_was(self):
        d = stagelayout.derive(CAT, layout())
        self.assertTrue(d["ok"], d["problems"])
        door = [p for p in d["pieces"] if p["src"] == 0]
        self.assertEqual([(p["x"], p["z"], p["yaw"]) for p in door], [(3, 0.5, 90)])
        self.assertEqual(door[0]["edge"], "3,0")
        self.assertEqual(d["stats"]["doors"], 1)
        self.assertEqual(d["layout"]["wolves"], ["0,3"])

    def test_overlap_and_off_grid(self):
        lay = layout()
        lay["rooms"][1].update(i=0, j=0)
        self.assertIn("overlap", codes(stagelayout.derive(CAT, lay)))
        lay = layout()
        lay["rooms"][1].update(i=20)
        self.assertIn("out_of_bounds", codes(stagelayout.derive(CAT, lay)))

    def test_room_without_a_door_is_unreachable(self):
        lay = layout()
        lay["rooms"][1].update(i=3)
        d = stagelayout.derive(CAT, lay)
        self.assertEqual([(p["code"], p.get("room")) for p in d["problems"] if p["code"] == "unreachable"],
                         [("unreachable", 1)])

    def test_furniture_instead_of_a_door(self):
        d = stagelayout.derive(CAT, layout(blocked=["3,0"]))
        self.assertIn("unreachable", codes(d))             # the only door is gone
        on_edge = [p for p in d["pieces"] if p["edge"] == "3,0"]
        self.assertEqual(len(on_edge), 2)                   # one piece of furniture on each side
        self.assertTrue(all(CAT["stages"]["S"]["pieces"][p["src"]]["kind"] == "shelf" for p in on_edge))
        self.assertEqual(len({p["src"] for p in on_edge}), 1)   # the stage has one, so it is repeated

    def test_secret_passage(self):
        d = stagelayout.derive(CAT, layout(byways=["3,0"]))
        self.assertEqual(d["layout"]["byways"], ["3,0"])
        self.assertEqual(d["layout"]["blocked"], [])        # a passage is furniture too, kept once
        self.assertEqual(len(d["locators"]["byways"]), 1)

    def test_wild_dogs_need_a_window(self):
        d = stagelayout.derive(CAT, layout(wolves=["6,3", "99,99"]))
        self.assertEqual(d["layout"]["wolves"], ["6,3"])   # a key that isn't a window is dropped
        win = CAT["stages"]["S"]["pieces"][d["pieces"][d["locators"]["wolves"][0]["window"]]["src"]]
        self.assertTrue(win["breakable"])                   # dogs come in through a breakable window

    def test_starting_squares_and_gas(self):
        d = stagelayout.derive(CAT, layout(spawns=[[5, 5]], gas=[[40, 40]]))
        self.assertIn("spawn_outside", codes(d))
        self.assertIn("gas_outside", codes(d))
        self.assertIn("no_spawns", codes(stagelayout.derive(CAT, layout(spawns=[]))))

    def test_compile_refuses_errors(self):
        self.assertEqual(stagelayout.compile_layout(CAT, layout())["format"], stagelayout.PLUGIN_FORMAT)
        with self.assertRaises(ValueError):
            stagelayout.compile_layout(CAT, layout(spawns=[]))

    def test_cleaning_drops_junk(self):
        lay = layout(rooms=[{"src": 0, "i": 0, "j": 0}, {"src": 9, "i": 0, "j": 0}, {"src": "x"}],
                     blocked=["bad", "3,0"], gas=[[1, 2, 3]])
        d = stagelayout.derive(CAT, lay)
        self.assertEqual(len(d["layout"]["rooms"]), 1)
        self.assertEqual(d["layout"]["gas"], [])


class Kit(unittest.TestCase):
    """Rooms of other stages: the plugin loads them (and the pieces that go with them) from the game's kit."""

    def test_room_from_another_stage(self):
        lay = layout()
        lay["rooms"].append({"src": 0, "i": 2, "j": 0, "rot": 0, "from": "T"})
        d = stagelayout.derive(CAT, lay)
        self.assertTrue(d["ok"], d["problems"])
        self.assertEqual(d["layout"]["rooms"][2], {"src": 0, "i": 2, "j": 0, "rot": 0, "from": "T"})
        c = stagelayout.compile_layout(CAT, lay)
        self.assertEqual([r.get("kit") for r in c["rooms"]], [None, None, "enviroments/room/yokn_t_r9"])
        self.assertEqual(c["rooms"][2]["x"], 12)
        kit = [p for p in c["pieces"] if "kit" in p]
        self.assertEqual([(p["kit"], p["x"], p["z"]) for p in kit], [("enviroments/object/in_door00", 12.5, 0)])
        self.assertNotIn("kit", json.dumps(c["hide"]))        # nothing of the kit is looked for in the stage
        self.assertEqual(c["hide_rooms"], [])

    def test_from_is_kept_only_when_it_means_something(self):
        lay = layout()
        lay["rooms"][1]["from"] = "S"                         # its own base: no "from"
        lay["rooms"].append({"src": 0, "i": 4, "j": 0, "from": "Nowhere"})
        lay["rooms"].append({"src": 5, "i": 5, "j": 0, "from": "T"})
        rooms = stagelayout.derive(CAT, lay)["layout"]["rooms"]
        self.assertEqual(len(rooms), 2)
        self.assertNotIn("from", rooms[1])


class Saving(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp(prefix="csr_stages_")
        self.addCleanup(shutil.rmtree, self.dir, True)
        p = mock.patch.object(core, "stages_dir", lambda: self.dir)
        p.start()
        self.addCleanup(p.stop)

    def test_a_renamed_stage_stays_the_same_file(self):
        sid = core.stage_save(layout(name="Manor"))
        self.assertEqual(sid, "manor")
        self.assertEqual(core.stage_save(layout(name="Old Manor"), sid), "manor")
        self.assertEqual([(it["id"], it["name"]) for it in core.stage_list()], [("manor", "Old Manor")])

    def test_a_new_stage_never_replaces_another(self):
        a = core.stage_save(layout(name="Manor!"))
        b = core.stage_save(layout(name="Manor?"))            # same file name from a different name
        self.assertNotEqual(a, b)
        self.assertEqual(len(core.stage_list()), 2)
        self.assertEqual(core.stage_save(layout(name="X"), "gone"), "x")   # a deleted stage's id: saved as new

    def test_names_must_differ(self):
        sid = core.stage_save(layout(name="Manor"))
        self.assertTrue(core.stage_name_taken(" manor "))
        self.assertFalse(core.stage_name_taken("Manor", sid))   # itself
        self.assertFalse(core.stage_name_taken("Abbey"))

    def test_import_gets_a_free_name(self):
        core.stage_save(layout(name="Manor"))
        path = os.path.join(self.dir, "shared" + core.STAGE_EXT)
        with open(path, "w", encoding="utf-8") as f:
            json.dump({"format": core.STAGE_FILE_FORMAT, "version": 1, "layout": layout(name="Manor")}, f)
        sid = core.stage_import(path, CAT)
        self.assertEqual(core.stage_load(sid)["name"], "Manor (2)")


class Room(unittest.TestCase):
    def test_name_does_not_change_the_fingerprint(self):
        a, b = layout(name="A"), layout(name="B")
        self.assertEqual(stageroom.layout_hash(a), stageroom.layout_hash(b))
        self.assertNotEqual(stageroom.layout_hash(a), stageroom.layout_hash(layout(spawns=[[1, 0]])))

    def test_who_has_the_stage(self):
        lay = layout(name="A")
        room = stageroom.StageRoom([{"id": "Stage_CSR_a", "name": "A", "layout": lay}])
        now = room.changed + 1
        self.assertEqual(room.state("Stage_CSR_a", "p1", now), "sync")                      # still catching up
        self.assertEqual(room.state("Stage_CSR_a", "p1", now + stageroom.SYNC_GRACE + 1), "missing")
        room.report("p2", {}, seen=room.key())
        self.assertEqual(room.state("Stage_CSR_a", "p2", now), "missing")                   # synced, hasn't it
        room.report("p3", {"Stage_CSR_a": stageroom.layout_hash(copy.deepcopy(lay))}, seen=room.key())
        self.assertEqual(room.state("Stage_CSR_a", "p3", now), "ok")


if __name__ == "__main__":
    unittest.main()
