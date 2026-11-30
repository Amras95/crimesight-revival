"""Points, match records and profile merging (server/stats.py)."""
import unittest

import _paths  # noqa: F401
import stats

S = stats


def total(user, role):
    """Points of one side in the profile."""
    return S._record(user)["points"].get(str(S.POINT_IDS[role]), 0)


def count(user, role, outcome):
    return S._record(user)["counts"].get(str(S.COUNT_IDS[role][outcome]), 0)


HEAL = "ctg_name_result_action_treated_pawnForInjuries"     # 50
TEAR_GAS = "ctg_name_result_apply_tearSpray_to_killer"      # 100


class ResultPoints(unittest.TestCase):
    def test_win_by_level(self):
        for level, pts in S.WIN_POINTS.items():
            self.assertEqual(S.result_points("win", level), pts, level)

    def test_draw_and_loss_are_half(self):
        for level, pts in S.WIN_POINTS.items():
            self.assertEqual(S.result_points("draw", level), pts // 2, level)
            self.assertEqual(S.result_points("lose", level), pts // 2, level)

    def test_abandon_gives_nothing(self):
        for level in list(S.WIN_POINTS) + [None]:
            self.assertEqual(S.result_points("abandon", level), 0, level)

    def test_old_matches_use_the_old_table(self):
        self.assertEqual(S.result_points("win"), S.RESULT_POINTS["win"])
        self.assertEqual(S.result_points("lose", "unknown"), S.RESULT_POINTS["lose"])


class RecordMatch(unittest.TestCase):
    def test_result_plus_actions(self):
        user = {}
        pts = S.record_match(user, S.DETECTIVE, "win", [HEAL, TEAR_GAS], match_id="m1", level="hard")
        self.assertEqual(pts, 800 + 50 + 100)
        self.assertEqual(total(user, S.DETECTIVE), pts)
        self.assertEqual(count(user, S.DETECTIVE, "win"), 1)

    def test_each_action_counts_once_and_unknown_ones_are_ignored(self):
        user = {}
        pts = S.record_match(user, S.WATSON, "lose", [HEAL, HEAL, "not_a_real_action"], match_id="m1", level="easy")
        self.assertEqual(pts, 100 + 50)

    def test_abandon_counts_as_a_loss_without_points(self):
        user = {}
        pts = S.record_match(user, S.CRIMINAL, "abandon", [HEAL], match_id="m1", level="hard")
        self.assertEqual(pts, 0)
        self.assertEqual(count(user, S.CRIMINAL, "lose"), 1)
        self.assertEqual(total(user, S.CRIMINAL), 0)

    def test_same_match_is_not_counted_twice(self):
        user = {}
        S.record_match(user, S.IRENE, "win", match_id="m1", level="normal")
        self.assertEqual(S.record_match(user, S.IRENE, "win", match_id="m1", level="normal"), 0)
        self.assertEqual(count(user, S.IRENE, "win"), 1)
        self.assertEqual(len(user["history"]), 1)

    def test_real_result_replaces_a_provisional_abandon(self):
        user = {}
        S.record_match(user, S.DETECTIVE, "abandon", match_id="m1", level="hard", provisional=True)
        S.record_match(user, S.DETECTIVE, "win", match_id="m1", level="hard")
        self.assertEqual(len(user["history"]), 1)
        self.assertEqual(count(user, S.DETECTIVE, "win"), 1)
        self.assertEqual(count(user, S.DETECTIVE, "lose"), 0)
        self.assertEqual(total(user, S.DETECTIVE), 800)

    def test_unknown_role_or_outcome_is_ignored(self):
        user = {}
        self.assertEqual(S.record_match(user, 99, "win", match_id="m1"), 0)
        self.assertEqual(S.record_match(user, S.DETECTIVE, "victory", match_id="m2"), 0)
        self.assertFalse(user.get("history"))


class MergeProfiles(unittest.TestCase):
    def setUp(self):
        self.a, self.b = {}, {}
        S.record_match(self.a, S.DETECTIVE, "win", match_id="shared", level="hard")
        S.record_match(self.a, S.DETECTIVE, "win", match_id="only_a", level="easy")
        S.record_match(self.b, S.DETECTIVE, "win", match_id="shared", level="hard")
        S.record_match(self.b, S.CRIMINAL, "lose", match_id="only_b", level="normal")

    def test_matches_are_joined_without_duplicates(self):
        S.merge_into(self.a, S.export_profile(self.b))
        self.assertEqual(sorted(h["mid"] for h in self.a["history"]), ["only_a", "only_b", "shared"])
        self.assertEqual(total(self.a, S.DETECTIVE), 800 + 200)
        self.assertEqual(total(self.a, S.CRIMINAL), 200)

    def test_merging_twice_changes_nothing(self):
        S.merge_into(self.a, S.export_profile(self.b))
        before = (len(self.a["history"]), total(self.a, S.DETECTIVE), total(self.a, S.CRIMINAL))
        S.merge_into(self.a, S.export_profile(self.b))
        self.assertEqual((len(self.a["history"]), total(self.a, S.DETECTIVE), total(self.a, S.CRIMINAL)), before)

    def test_real_result_beats_a_provisional_abandon_from_either_side(self):
        for prefer_other in (False, True):
            mine, theirs = {}, {}
            S.record_match(mine, S.WATSON, "abandon", match_id="m1", level="hard", provisional=True)
            S.record_match(theirs, S.WATSON, "draw", match_id="m1", level="hard")
            S.merge_into(mine, S.export_profile(theirs), prefer_other=prefer_other)
            self.assertEqual([h["outcome"] for h in mine["history"]], ["draw"], prefer_other)

    def test_progress_keeps_the_furthest(self):
        self.a.update(progress=3, tutorial_step=2)
        self.b.update(progress=1, tutorial_step=10)
        S.merge_into(self.a, S.export_profile(self.b))
        self.assertEqual((self.a["progress"], self.a["tutorial_step"]), (3, 10))

    def test_name_follows_the_newest_change(self):
        self.a.update(name="Old", updated=100)
        self.b.update(name="New", updated=200)
        S.merge_into(self.a, S.export_profile(self.b))
        self.assertEqual(self.a["name"], "New")
        self.b.update(name="Older", updated=50)
        S.merge_into(self.a, S.export_profile(self.b))
        self.assertEqual(self.a["name"], "New")

    def test_garbage_is_ignored(self):
        before = len(self.a["history"])
        S.merge_into(self.a, None)
        S.merge_into(self.a, {"history": ["not a match", 42]})
        self.assertEqual(len(self.a["history"]), before)


if __name__ == "__main__":
    unittest.main()
