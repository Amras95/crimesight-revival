"""Only the same release plays together: the launcher checks the server's (sessions.join, core.same_release) and the
server turns away launchers of another release, or too old to say (server._other_release)."""
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import server


def request(version=None, release="1.4.2"):
    headers = {} if version is None else {"X-CSR-Version": version}
    return types.SimpleNamespace(headers=headers, app={"release": release})


class SameRelease(unittest.TestCase):
    def test_rule(self):
        for same in (server.same_release, core.same_release):
            self.assertTrue(same("1.4.2", "1.4.2"))
            self.assertFalse(same("1.4.2", "1.4.3"))
            self.assertFalse(same("", "1.4.2"))            # a launcher too old to say its version
            self.assertTrue(same("dev", "1.4.2"))          # run from the code, for testing
            self.assertTrue(same("", "dev"))

    def test_server_turns_away_other_releases(self):
        self.assertIsNone(server._other_release(request("1.4.2")))
        self.assertIsNone(server._other_release(request("dev")))
        self.assertEqual(server._other_release(request("1.4.1")).status, 426)
        self.assertEqual(server._other_release(request()).status, 426)
        self.assertIsNone(server._other_release(request(release="dev")))

    def test_message_says_who_has_to_update(self):
        with mock.patch.object(core, "VERSION", "1.4.2"):
            self.assertIn("1.4.10", core.release_error("1.4.10"))       # newer server: you update (10 > 2)
            self.assertEqual(core.release_error("1.4.10"), core.t("err_release_update", mine="1.4.2", theirs="1.4.10"))
            self.assertEqual(core.release_error("1.3.40"), core.t("err_release_host", mine="1.4.2"))
            self.assertEqual(core.release_error(""), core.t("err_release_host", mine="1.4.2"))

    def test_checkout_release(self):
        r = server.git_release()
        self.assertTrue(r == "dev" or all(p.isdigit() for p in r.split(".")), r)


if __name__ == "__main__":
    unittest.main()
