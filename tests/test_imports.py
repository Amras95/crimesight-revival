"""Every server module loads. Catches a broken import or a typo that only shows when a module is loaded."""
import glob
import importlib
import os
import unittest

import _paths


class ServerModules(unittest.TestCase):
    def test_all_load(self):
        names = sorted(os.path.splitext(os.path.basename(p))[0]
                       for p in glob.glob(os.path.join(_paths.ROOT, "server", "*.py")))
        self.assertTrue(names)
        for name in names:
            with self.subTest(module=name):
                importlib.import_module(name)


if __name__ == "__main__":
    unittest.main()
