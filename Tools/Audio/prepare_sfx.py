"""Prepare short, level-matched game copies without changing imported sound packs."""
from pathlib import Path
import json
import struct
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
PACK = ROOT / "TurnZero/Assets/External/Sci-Fi Game Sound Effects"
BLASTERS = ROOT / "TurnZero/Assets/External/Imphenzia/Blasters/Sound_Effects/1X_SINGLE_SHOT"
DEST = ROOT / "TurnZero/Assets/ProjectFiles/Art/Audio/Sfx"
REPORT = ROOT / "output/audio/2026-12-17"


def decode(path):
    data = path.read_bytes()
    offset = 12
    fmt = None
    payload = None
    while offset + 8 <= len(data):
        kind, size = struct.unpack_from("<4sI", data, offset)
        block = data[offset + 8:offset + 8 + size]
        if kind == b"fmt ":
            fmt = block
        if kind == b"data":
            payload = block
        offset += 8 + size + size % 2
    encoding, channels, rate, _, _, bits = struct.unpack_from("<HHIIHH", fmt)
    if encoding == 65534:
        encoding = struct.unpack_from("<H", fmt, 24)[0]
    if encoding == 3:
        samples = np.frombuffer(payload, dtype="<f4" if bits == 32 else "<f8")
    elif bits == 24:
        raw = np.frombuffer(payload, dtype=np.uint8).reshape(-1, 3).astype(np.int32)
        integer = raw[:, 0] | raw[:, 1] << 8 | raw[:, 2] << 16
        samples = ((integer ^ 0x800000) - 0x800000) / 8388608.0
    elif bits in (16, 32):
        samples = np.frombuffer(payload, dtype=f"<i{bits // 8}") / (2 ** (bits - 1))
    else:
        raise ValueError(f"Unsupported WAV: {path} {encoding}/{bits}")
    return samples.reshape(-1, channels).mean(axis=1), rate


def save(path, samples, rate=44100):
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as writer:
        writer.setnchannels(1)
        writer.setsampwidth(2)
        writer.setframerate(rate)
        writer.writeframes((np.clip(samples, -1, 1) * 32767).astype("<i2").tobytes())


entries = []
audition = []
timeline = []


def add(name, group, volume, seconds, patterns, interval=0.10):
    outputs = []
    sources = []
    for variant, pattern in enumerate(patterns):
        root = BLASTERS if pattern.startswith("BLASTER") else PACK
        matches = sorted(root.rglob(pattern))
        if not matches:
            raise FileNotFoundError(pattern)
        source = matches[0]
        samples, rate = decode(source)
        active = np.flatnonzero(np.abs(samples) > max(0.002, np.abs(samples).max() * 0.008))
        start = max(0, int(active[0]) - int(rate * 0.006)) if len(active) else 0
        end = min(len(samples), start + int(seconds * rate))
        if len(active):
            end = min(end, int(active[-1]) + int(rate * 0.06))
        sound = samples[start:end].copy()
        fade_in = min(len(sound), int(rate * 0.004))
        fade_out = min(len(sound), int(rate * 0.06))
        sound[:fade_in] *= np.linspace(0, 1, fade_in)
        sound[-fade_out:] *= np.linspace(1, 0, fade_out)
        peak = max(0.0001, float(np.abs(sound).max()))
        rms = max(0.0001, float(np.sqrt(np.mean(sound * sound))))
        sound *= min(0.72 / peak, 0.19 / rms)
        sound = np.interp(np.arange(int(len(sound) / rate * 44100)) / 44100,
                          np.arange(len(sound)) / rate, sound)
        target = DEST / f"{name}-{variant + 1}.wav"
        save(target, sound)
        outputs.append(str(target.relative_to(ROOT / "TurnZero")).replace("\\", "/"))
        sources.append({"Source": str(source.relative_to(ROOT)).replace("\\", "/"),
                        "SourceSeconds": len(samples) / rate, "StartSeconds": start / rate,
                        "Seconds": len(sound) / 44100, "Peak": float(np.abs(sound).max())})
        if variant == 0:
            timeline.append({"Name": name, "AtSeconds": sum(len(x) for x in audition) / 44100})
            audition.extend([sound * volume, np.zeros(int(0.22 * 44100))])
    entries.append({"Id": name, "Group": group, "Volume": volume,
                    "MinimumInterval": interval, "Paths": outputs, "Sources": sources})


add("Click", "UI", .24, .16, ["scifi_game_ui_blip_button_simple_01.wav"])
add("Select", "UI", .32, .26, ["scifi_game_ui_select_click_01.wav"])
add("Confirm", "UI", .32, .48, ["scifi_game_ui_confirm_upgrade_04.wav"])
add("Cancel", "UI", .28, .30, ["scifi_game_ui_cancel_negative_03.wav"])
add("Error", "UI", .34, .48, ["scifi_game_ui_cancel_negative_07.wav"], .35)
add("TurnStart", "System", .45, 1.0, ["scifi_game_ui_notification_03.wav"], .5)
add("PhaseStart", "System", .28, .42, ["scifi_game_ui_blip_notification_02.wav"], .3)
add("Warning", "System", .45, 1.0, ["scifi_game_ui_notification_04.wav"], 1)
add("Countdown", "System", .40, .18, ["scifi_game_ui_beep_button_01.wav"], .65)
add("Victory", "System", .46, 1.6, ["scifi_game_ui_confirm_upgrade_10.wav"], 1)
add("Defeat", "System", .42, 1.4, ["scifi_game_ui_cancel_negative_06.wav"], 1)
add("Pickup", "UI", .35, .55, ["scifi_game_ui_confirm_upgrade_02.wav"], .18)
add("Craft", "UI", .38, .65, ["scifi_mechanism_piston_single_02.wav"])
add("Deploy", "Action", .32, .65, ["scifi_mechanism_airlock_01.wav"])
add("Complete", "Action", .33, .65, ["scifi_energy_appear_01.wav"], .2)
add("Destroy", "Impact", .48, 1.2, ["scifi_mechanism_broken_03.wav", "scifi_mechanism_broken_05.wav"], .12)
add("Revive", "Action", .40, 1.25, ["scifi_magic_spell_healing_01.wav"])
add("Portal", "Action", .36, .8, ["scifi_mechanism_portal_03.wav"], .15)
add("Swap", "Action", .34, .7, ["scifi_energy_whoosh_02.wav"])
add("Impact", "Impact", .33, .40, ["scifi_energy_sparks_deactivation_01.wav", "scifi_energy_sparks_deactivation_02.wav"], .06)
add("FireImpact", "Impact", .32, .65, ["scifi_magic_spell_fire_02.wav"], .14)
for name, patterns in [
    ("VanguardMove", ["scifi_mechanism_servo_01.wav", "scifi_mechanism_servo_02.wav"]),
    ("ShadeMove", ["scifi_robotic_motion_metal_01.wav", "scifi_robotic_motion_metal_02.wav"]),
    ("PyreMove", ["scifi_mechanism_tank_01.wav", "scifi_mechanism_tank_02.wav"]),
    ("BinderMove", ["scifi_robotic_motion_metal_03.wav", "scifi_robotic_motion_metal_04.wav"]),
    ("DeadeyeMove", ["scifi_mechanism_servo_04.wav", "scifi_mechanism_servo_05.wav"])]:
    add(name, "Movement", .24, .32, patterns, .12)
for name, patterns in [
    ("VanguardAttack", ["BLASTER_Short_Average_LowMid_001_mono.wav", "BLASTER_Short_Average_Mid_001_mono.wav"]),
    ("ShadeAttack", ["BLASTER_Short_Average_High_003_mono.wav", "BLASTER_Short_Average_High_004_mono.wav"]),
    ("PyreAttack", ["scifi_weapon_rocket_mono_01.wav", "scifi_weapon_rocket_mono_02.wav"]),
    ("BinderAttack", ["scifi_weapon_lasergun_mono_07.wav", "scifi_weapon_lasergun_mono_08.wav"]),
    ("DeadeyeAttack", ["scifi_weapon_rifle_mono_03.wav", "scifi_weapon_rifle_mono_04.wav"])]:
    add(name, "Action", .46, .85, patterns)
for name, patterns in [
    ("VanguardSkill", ["scifi_magic_spell_impulse_01.wav", "scifi_magic_spell_impulse_02.wav"]),
    ("ShadeSkill", ["scifi_energy_whoosh_03.wav", "scifi_energy_whoosh_04.wav"]),
    ("PyreSkill", ["scifi_weapon_flamethrower_mono_02.wav", "scifi_weapon_flamethrower_mono_03.wav"]),
    ("BinderSkill", ["scifi_magic_spell_frozen_01.wav", "scifi_magic_spell_frozen_02.wav"]),
    ("DeadeyeSkill", ["scifi_weapon_lasergun_mono_20.wav", "scifi_weapon_lasergun_mono_21.wav"])]:
    add(name, "Action", .48, 1.15, patterns)

REPORT.mkdir(parents=True, exist_ok=True)
(ROOT / "Tools/Audio/SfxManifest.json").write_text(json.dumps({"Entries": entries}, indent=2), encoding="utf-8")
(REPORT / "audition-index.json").write_text(json.dumps(timeline, indent=2), encoding="utf-8")
save(REPORT / "audition.wav", np.concatenate(audition))
inventory = []
for folder in (PACK, BLASTERS.parent):
    files = list(folder.rglob("*.wav"))
    inventory.append({"Folder": str(folder.relative_to(ROOT)), "Clips": len(files),
                      "SourceBytes": sum(file.stat().st_size for file in files)})
(REPORT / "inventory.json").write_text(json.dumps(inventory, indent=2), encoding="utf-8")
print(f"Prepared {len(entries)} sounds / {sum(len(e['Paths']) for e in entries)} clips; audition {sum(len(x) for x in audition)/44100:.1f}s")
