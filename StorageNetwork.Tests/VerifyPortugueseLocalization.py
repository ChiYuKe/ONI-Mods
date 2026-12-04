"""Run with Python 3: python StorageNetwork.Tests/VerifyPortugueseLocalization.py."""
import ast
from pathlib import Path
import re


def read_catalog(path):
    entries = {}
    current = {}
    field = None
    for line in path.read_text(encoding="utf-8-sig").splitlines() + [""]:
        if not line.strip():
            if current.get("msgctxt"):
                # The upstream English catalog repeats some contexts. Match the
                # game's last-entry behavior while rejecting conflicting sources.
                previous = entries.get(current["msgctxt"])
                assert previous is None or previous["msgid"] == current["msgid"], f"Conflicting source: {current['msgctxt']}"
                entries[current["msgctxt"]] = current
            current, field = {}, None
            continue
        match = re.match(r'^(msgctxt|msgid|msgstr) (".*")$', line)
        if match:
            field = match[1]
            current[field] = ast.literal_eval(match[2])
        elif line.startswith('"') and field:
            current[field] += ast.literal_eval(line)
    return entries


directory = Path(__file__).resolve().parents[1] / "StorageNetwork/translations"
english = read_catalog(directory / "en.po")
portuguese = read_catalog(directory / "pt.po")
brazilian = read_catalog(directory / "pt_BR.po")
assert portuguese == brazilian, "Portuguese locale aliases must contain identical translations"
assert english.keys() <= brazilian.keys(), "Portuguese must cover the current catalog"
# Six forward-compatible entries localize the independently proposed capacity options.
for key, translated in brazilian.items():
    entry = english.get(key, translated)
    assert translated["msgid"] == entry["msgid"], f"Stale source: {key}"
    assert translated["msgstr"].strip(), f"Empty translation: {key}"
    placeholders = lambda text: sorted(re.findall(r"\{[^{}]+\}", text))
    assert placeholders(entry["msgid"]) == placeholders(translated["msgstr"]), f"Invalid placeholders: {key}"
print(f"Portuguese catalogs passed: {len(brazilian)} translated keys, source parity, locale aliases and placeholders.")
