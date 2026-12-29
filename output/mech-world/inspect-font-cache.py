"""Read-only evidence that the QA snapshot differs only in dynamic TMP cache data."""
import hashlib
import json
import os
from pathlib import Path
import re

root = Path(__file__).resolve().parents[2]
baseline = Path(os.environ["LOCALAPPDATA"]) / "Temp/TurnZero-MechWorld-FontBaseline"
fonts = root / "TurnZero/Assets/ProjectFiles/Art/Fonts"


def sections(text):
    result = {}
    for document in re.split(r"(?m)^--- ", text)[1:]:
        header, body = document.split("\n", 1)
        label = body.split(":", 1)[0]
        fields = re.split(r"(?m)^  ([A-Za-z_][A-Za-z_0-9]*):", body)
        result[header] = (label, {fields[index]: fields[index + 1] for index in range(1, len(fields), 2)})
    return result


reports = []
for source in sorted(baseline.glob("*.asset")):
    target = fonts / source.name
    before = source.read_bytes()
    after = target.read_bytes()
    previous = sections(before.decode("utf-8-sig"))
    current = sections(after.decode("utf-8-sig"))
    differences = []
    for key in sorted(set(previous) | set(current)):
        if key not in previous or key not in current:
            differences.append({"Document": key, "Changed": "Document added or removed"})
            continue
        label, old_fields = previous[key]
        _, new_fields = current[key]
        changed = [field for field in sorted(set(old_fields) | set(new_fields)) if old_fields.get(field) != new_fields.get(field)]
        if changed:
            differences.append({"Document": label, "Fields": changed})
    old_unicode = set(map(int, re.findall(r"m_Unicode: (\d+)", before.decode("utf-8-sig"))))
    new_unicode = set(map(int, re.findall(r"m_Unicode: (\d+)", after.decode("utf-8-sig"))))
    reports.append({
        "File": source.name,
        "SnapshotSha256": hashlib.sha256(before).hexdigest(),
        "CurrentSha256": hashlib.sha256(after).hexdigest(),
        "Identical": before == after,
        "Changed": differences,
        "AddedCharacters": "".join(chr(code) for code in sorted(new_unicode - old_unicode)),
        "RemovedCharacters": "".join(chr(code) for code in sorted(old_unicode - new_unicode)),
    })
report = json.dumps(reports, ensure_ascii=False, indent=2)
(root / "output/mech-world/font-cache-evidence.json").write_text(report + "\n", encoding="utf-8")
print(report)
