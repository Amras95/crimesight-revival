"""The release's changes posted to the Discord updates channel (tools/discord_release.py)."""
import os
import sys
import unittest

import _paths

sys.path.insert(0, os.path.join(_paths.ROOT, "tools"))
import discord_release as dr  # noqa: E402
import release_notes  # noqa: E402

URL = "https://github.com/o/r/releases/tag/v1.3.9"


def notes(changes):
    return release_notes.HEAD.format(sha="abc", changes=changes)


CHANGES = "### English\n\n- **A**: one.\n- **B**: two.\n\n### Español\n\n- **A**: uno.\n- **B**: dos."


class DiscordRelease(unittest.TestCase):
    def test_one_box_per_language_without_download_or_sha(self):
        [msg] = dr.messages(notes(CHANGES), "1.3.9", URL)
        en, es = msg["embeds"]
        self.assertEqual((en["title"], en["url"]), ("CRIMESIGHT Revival 1.3.9", URL))
        self.assertEqual(en["description"], "**English**\n\n- **A**: one.\n- **B**: two.")
        self.assertEqual(es["description"], "**Español**\n\n- **A**: uno.\n- **B**: dos.")
        self.assertNotIn("title", es)
        self.assertNotIn("SHA", str(msg))
        self.assertEqual(msg["allowed_mentions"], {"parse": []})

    def test_a_commit_message_is_not_posted(self):
        self.assertEqual(dr.messages(notes("Fix a typo"), "1.3.9", URL), [])
        self.assertEqual(dr.messages("no markers", "1.3.9", URL), [])

    def test_long_notes_are_cut_with_a_link(self):
        long = "### English\n\n" + "\n".join("- line %d %s" % (i, "x" * 80) for i in range(80))
        [msg] = dr.messages(notes(long), "1.3.9", URL)
        d = msg["embeds"][0]["description"]
        self.assertLessEqual(len(d), dr.MAX_DESC)
        self.assertTrue(d.endswith("…\n" + URL))

    def test_too_long_together_goes_in_two_messages(self):
        body = "\n".join("- line %d %s" % (i, "x" * 80) for i in range(40))
        msgs = dr.messages(notes("### English\n\n" + body + "\n\n### Español\n\n" + body), "1.3.9", URL)
        self.assertEqual([len(m["embeds"]) for m in msgs], [1, 1])
        self.assertIn("title", msgs[0]["embeds"][0])


if __name__ == "__main__":
    unittest.main()
