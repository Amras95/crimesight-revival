"""The launcher's texts (launcher/i18n.py): every language has every text, with the same {placeholders}."""
import re
import unittest

import _paths  # noqa: F401
import i18n

PLACEHOLDER = re.compile(r"\{(\w+)")


class Translations(unittest.TestCase):
    def test_every_language_exists(self):
        for lang in i18n.LANGS:
            self.assertIn(lang, i18n.S, lang)

    def test_every_language_has_every_text(self):
        english = set(i18n.S["en"])
        for lang in i18n.LANGS:
            texts = set(i18n.S[lang])
            self.assertEqual(sorted(english - texts), [], f"{lang} is missing these texts")
            self.assertEqual(sorted(texts - english), [], f"{lang} has texts English doesn't")

    def test_placeholders_match_english(self):
        for lang in i18n.LANGS:
            for key, text in i18n.S["en"].items():
                other = i18n.S[lang].get(key)
                if not isinstance(text, str) or not isinstance(other, str):
                    continue
                self.assertEqual(set(PLACEHOLDER.findall(other)), set(PLACEHOLDER.findall(text)), f"{lang}: {key}")


if __name__ == "__main__":
    unittest.main()
