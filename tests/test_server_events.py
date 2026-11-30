"""Server log lines the launcher turns into player messages (i18n.server_event).

The lines are built from the format strings in server/match.py and server/server.py themselves, so
rewording a log message there without updating the patterns in launcher/i18n.py fails here."""
import os
import re
import unittest

import _paths  # noqa: F401
import i18n

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MATCH = open(os.path.join(ROOT, "server", "match.py"), encoding="utf-8").read()
SERVER = open(os.path.join(ROOT, "server", "server.py"), encoding="utf-8").read()


def fmt(source, needle):
    """The log format string in `source` that contains `needle`."""
    for lit in re.findall(r'"((?:[^"\\]|\\.)*)"', source):
        if needle in lit:
            return lit
    raise AssertionError(f"no log format with {needle!r}")


class ServerEvents(unittest.TestCase):
    def setUp(self):
        i18n.set_lang("en") if hasattr(i18n, "set_lang") else None

    def check(self, line, key, **kw):
        self.assertEqual(i18n.server_event(line), i18n.t(key, **kw), line)

    def test_match_start(self):
        self.check(fmt(MATCH, "match starts") % ("1", "a", "b", "c"), "ev_start")

    def test_results(self):
        line = fmt(MATCH, "%s (%s) %s, +%s points")
        for word, key in (("WINS", "ev_win"), ("LOSES", "ev_lose"), ("DRAWS", "ev_draw")):
            self.assertIn(f'"{word}"', MATCH)
            self.check(line % ("1", "Ashen", "detective", word, "30", "-"), key, name="Ashen", pts="30")

    def test_quit(self):
        self.check(fmt(MATCH, "QUITS%s") % ("1", "Ashen", "watson", "", "0", "-"), "ev_quit", name="Ashen")
        self.assertIn('"abandon": "QUITS"', MATCH)

    def test_kill_and_arrest(self):
        self.check(fmt(MATCH, "the target has died") % ("1", "5"), "ev_kill")
        self.check(fmt(MATCH, "with no murder") % ("1", "12"), "ev_arrest")

    def test_hazards(self):
        line = fmt(MATCH, "appears at point")
        for name, key in (("a threat", "ev_threat"), ("a gas leak", "ev_gas")):
            self.assertIn(f'"{name}"', MATCH)
            self.check(line % ("1", "3", name, "7"), key)

    def test_profile_sync(self):
        self.check(fmt(SERVER, "Profile synced") % ("Ashen", "-"), "ev_synced")

    def test_other_lines_ignored(self):
        self.assertIsNone(i18n.server_event("Room 1: AI 2 -> hard"))


class GameTexts(unittest.TestCase):
    """Messages the server sends to the game: one per game language, English when it's unknown."""

    def test_every_language_has_every_text(self):
        import server
        langs = {"EN", "ES", "FR", "IT", "DE", "PT", "RU", "JP", "KO", "CN", "TW"}
        self.assertEqual(set(server.GAME_TEXTS), langs)
        for code, texts in server.GAME_TEXTS.items():
            self.assertEqual(len(texts), len(server.GAME_TEXTS["EN"]), code)
            self.assertTrue(all(texts), code)

    def test_language_codes(self):
        import server
        self.assertEqual(server.game_text("es", 1), server.GAME_TEXTS["ES"][1])
        self.assertEqual(server.game_text("JA", 0), server.GAME_TEXTS["JP"][0])
        self.assertEqual(server.game_text("KR", 2), server.GAME_TEXTS["KO"][2])
        self.assertEqual(server.game_text(None, 0), server.GAME_TEXTS["EN"][0])
        self.assertEqual(server.game_text("XX", 0), server.GAME_TEXTS["EN"][0])


if __name__ == "__main__":
    unittest.main()
