"""Measure the same character in different proportions side by side, in units that do not depend on the height. Runs on the
CPU and saves nothing.

    blender -b --factory-startup -P compare_proportions.py -- ORIGINAL.blend VARIANT.blend [VARIANT.blend ...]
        [--undressed] [--hair "*hair*" ...] [--hide "Tape*" ...] [--bone hip=thigh.L ...] [--json REPORT.json]

Each file holds one character that stands on its feet, faces -Y, and is weighted to one armature. The meshes are read at
rest, with their modifiers, without objects that a render leaves out. --undressed says that the variants do not wear the
clothes of the original yet, so that the widths of the outline are listed but not judged. --hair names what counts as
hair, by object or material; --hide leaves objects out, such as an outfit that is not worn or an ornament that hangs far
out. Both take patterns, ignore case, and can be given more than once. The bones are found by their usual names; --bone
names the one for a joint: shoulder, elbow, wrist, hip, knee, ankle, neck, head, or eye.

A head is the height from below the chin to the top of the hair; widths are shares of the distance between the shoulder
joints. The limits of the WARNINGs come from one character that was approved at 6.7, 4.2, and 2.2 heads after many
rejected versions, so look at the place a WARNING names, and let a verdict of the user decide. A clean result does not
say that the variant is good: the face, the profile, and the age it seems to have are not judged. A "-" was not measured:
the skull when it is open under the hair, the iris when there is no eye bone or the eye is a closed ball. The exit code is
0 when the check ran, and 2 when it failed.
"""
from __future__ import annotations

import argparse
import fnmatch
import json
import math
import re
import sys
import traceback
from bisect import bisect_left, bisect_right
from statistics import median

JOINTS = {"shoulder": ("upperarm", "arm"), "elbow": ("lowerarm", "forearm", "elbow"), "wrist": ("hand", "wrist"),
          "hip": ("upperleg", "upleg", "thigh", "leg"), "knee": ("lowerleg", "shin", "calf", "knee", "leg"), "ankle": ("foot", "ankle"),
          "neck": ("neck",), "head": ("head",), "eye": ("eye",)}   # bone names without side and separators, best first
SINGLE, OPTIONAL = {"neck", "head"}, {"eye"}
NOISE = {"l", "r", "c", "left", "right", "j", "bip", "def", "mixamorig"}   # parts of a bone name that say nothing about the joint
STEPS = 160   # heights at which the head is cut
EAR = .3   # share of the depth of the head; what is narrower than this, such as an ear, does not count towards its width
FLAT = 1.3   # how much more of their width than of the height the shoulders may keep
NECK = .12   # by which the distance from the chin to the shoulder joints, as a share of the height, may differ from the original
THICK = 1.2   # times the neck of the original, in shoulders
TURNED = 22   # degrees by which an iris may look outwards
ROUND = (5, .83)   # up to this many heads the skull is at least this wide for its height
OUTLINE = .12   # by which a width of the outline may differ from the original, in shoulders
TIP = .75   # share of the way from the throat forward to the chin at which the chin begins


def parse_args(argv: list[str]) -> argparse.Namespace:
    parser = argparse.ArgumentParser(prog="compare_proportions.py")
    parser.add_argument("original")
    parser.add_argument("variants", nargs="+", metavar="variant")
    parser.add_argument("--undressed", action="store_true")
    parser.add_argument("--hair", action="append", default=[], metavar="PATTERN")
    parser.add_argument("--hide", action="append", default=[], metavar="PATTERN")
    parser.add_argument("--bone", action="append", default=[], metavar="JOINT=NAME", type=named_bone, dest="bones")
    parser.add_argument("--json", dest="report")
    return parser.parse_args(argv)


def named_bone(text: str) -> tuple[str, str]:
    joint, _, name = text.partition("=")
    if joint not in JOINTS or not name:
        raise argparse.ArgumentTypeError(f"{text!r} is not JOINT=NAME with one of the joints {', '.join(JOINTS)}")
    return joint, name


def plain(name: str) -> str:
    """A bone name without its side, separators, and numbers: 'J_Bip_L_UpperArm' and 'upper_arm.R' become 'upperarm'."""
    words = re.findall(r"[A-Z]+(?![a-z])|[A-Z]?[a-z]+", name)
    return "".join(w.lower() for w in words if w.lower() not in NOISE)


def find_joints(bones: dict[str, tuple[float, float, float]], named: dict[str, str]) -> dict[str, list[str]]:
    """The bone of each joint: one for the neck and the head, one per side for the others, +X first."""
    found = {}
    for joint, usual in JOINTS.items():
        if joint in named:
            found[joint] = chosen(bones, joint, named[joint])
            continue
        for wanted in usual:
            fitting = [n for n in bones if plain(n) == wanted]
            if joint in SINGLE:
                sides = [fitting]
            else:
                sides = [[n for n in fitting if bones[n][0] * side > 0] for side in (1, -1)]
            if all(sides):
                pick = min if joint in SINGLE else max   # the lowest neck, and of a limb the part next to the body
                found[joint] = [pick(names, key=lambda n: bones[n][2]) for names in sides]
                break
        else:
            if joint not in OPTIONAL:
                raise ValueError(f"no bone found for the joint {joint}; name it with --bone {joint}=NAME. Bones: {', '.join(list(bones)[:80])}")
    return found


def chosen(bones: dict[str, tuple[float, float, float]], joint: str, name: str) -> list[str]:
    """The bone that --bone names and, for a joint with two sides, the one at the mirrored place."""
    if name not in bones:
        raise ValueError(f"no bone is named {name!r}")
    if joint in SINGLE:
        return [name]
    x, y, z = bones[name]
    other = min((n for n in bones if n != name), key=lambda n: math.dist(bones[n], (-x, y, z)))
    return [name, other] if x > 0 else [other, name]


def cuts(points: list, edges: list, heights: list[float]) -> list[list[tuple[float, float]]]:
    """Where the edges cross each height, as (x, y). `heights` rises."""
    out = [[] for _ in heights]
    for a, b in edges:
        p, q = points[a], points[b]
        if p[2] > q[2]:
            p, q = q, p
        for i in range(bisect_left(heights, p[2]), bisect_right(heights, q[2])):
            if q[2] > p[2]:
                t = (heights[i] - p[2]) / (q[2] - p[2])
                out[i].append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out


def between(low: float, high: float, count: int) -> list[float]:
    return [low + (high - low) * i / (count - 1) for i in range(count)]


def width(cut: list) -> float:
    return max(p[0] for p in cut) - min(p[0] for p in cut) if cut else math.nan


def half_width(cut: list) -> float:
    """Half the width of a cut through the head, without what sticks out over a short depth only, such as an ear."""
    if len(cut) < 8:
        return 0.
    front, back = min(p[1] for p in cut), max(p[1] for p in cut)
    bins = 40
    reach = [0.] * bins
    for x, y in cut:
        i = min(int((y - front) / max(back - front, 1e-9) * bins), bins - 1)
        reach[i] = max(reach[i], abs(x))
    filled = [i for i in range(bins) if reach[i]]
    for i in range(bins):   # a bin without a point lies between two that have one
        if not reach[i]:
            left, right = max((j for j in filled if j < i), default=filled[0]), min((j for j in filled if j > i), default=filled[-1])
            reach[i] = min(reach[left], reach[right])
    window = int(bins * EAR)
    return max(min(reach[i:i + window]) for i in range(bins - window + 1))


def find_chin(points: list, edges: list, low: float, high: float, reach: float) -> float:
    """The height of the tip of the chin: where, going down, the front of the face falls back furthest within `reach`."""
    count = 240
    heights = between(low, high, count)
    middle = max(high - low, 1e-9) * .12
    front = [min((y for x, y in cut if abs(x) < middle), default=math.nan) for cut in cuts(points, edges, heights)]
    span = max(1, round(reach / (high - low) * (count - 1)))
    falls = [(front[i - span] - front[i], i) for i in range(span, count) if not math.isnan(front[i - span] - front[i])]
    if not falls:
        raise ValueError("the front of the face was not found; the character has to face -Y")
    _, top = max(falls)
    edge = front[top - span] + (front[top] - front[top - span]) * TIP
    return next(heights[i] for i in range(top, top - span - 1, -1) if front[i] >= edge or i == top - span)


def measure(model: dict) -> dict[str, float]:
    """The proportions of one character. `model`: points, edges, joints, and per point the part it belongs to."""
    points, parts, joints = model["points"], model["parts"], model["joints"]

    def of(*names: str) -> list:
        return [e for e in model["edges"] if parts[e[0]] in names and parts[e[1]] in names]
    figure, face, leg = of("body", "neck", "head", "eye", "leg", "other leg"), of("head", "eye"), of("leg")
    if not face or not leg:
        raise ValueError("no surface follows the bones of the " + ("legs" if face else "head"))
    (sx, _, sz), (hx, _, hz), (_, _, kz), (ax, _, az) = (joints[j] for j in ("shoulder", "hip", "knee", "ankle"))
    floor, crown = min(p[2] for p in points), max(p[2] for p in points)
    height, shoulders, neck = crown - floor, 2 * abs(sx), joints["neck"][2]
    skull = max(points[i][2] for e in face for i in e)
    chin = find_chin(points, figure, neck, (joints["head"][2] + skull) / 2, (crown - neck) * .04)
    out = {"height": height, "shoulder joints": shoulders, "heads": height / (crown - chin), "chin to shoulder joints / height": (chin - sz) / height}

    halves = [half_width(cut) for cut in cuts(points, face, between(chin, skull, STEPS))]
    if all(halves[STEPS // 10:-STEPS // 10]):   # else the scalp was removed under the hair
        widest = max(halves)
        near = [i / (STEPS - 1) for i, half in enumerate(halves) if half > widest * .99]
        out |= {"skull, width / height": 2 * widest / (skull - chin), "skull, height of the widest place": (near[0] + near[-1]) / 2,
                "skull, width at 80 % / widest": halves[round((STEPS - 1) * .8)] / widest}
    if "eye_turn" in model:
        out["iris, degrees outwards"] = model["eye_turn"]

    throat = [width(c) for c in cuts(points, of("neck", "head"), between((max(neck, sz) + chin) / 2, chin, 12)) if c]
    out["neck"] = median(throat) / shoulders if throat else math.nan
    long = sz - hz
    waist, level = narrowest(points, figure, hz + long * .2, hz + long * .75)
    out |= {"upper sleeve": across(points, of("arm"), joints["shoulder"], joints["elbow"]) / shoulders,
            "lower sleeve": across(points, of("arm"), joints["elbow"], joints["wrist"]) / shoulders, "waist": waist / shoulders,
            "widest below the waist": max((width(c) for c in cuts(points, figure, between(hz - long * .35, level, 40)) if c), default=math.nan) / shoulders}
    for name, cut in zip(("thigh", "knee", "calf", "ankle"), reversed(cuts(points, leg, [az, az + (kz - az) * .7, kz, hz - (hz - kz) * .3]))):
        out[name] = width(cut) / shoulders
    out["ankle joints / hip joints"] = ax / hx
    return out


def narrowest(points: list, edges: list, low: float, high: float) -> tuple[float, float]:
    """The smallest width between two heights, and the height it is at."""
    levels = between(low, high, 40) if high > low else []
    return min(((width(c), z) for z, c in zip(levels, cuts(points, edges, levels)) if c), default=(math.nan, low))


def across(points: list, edges: list, start: tuple, end: tuple) -> float:
    """The width of an arm in the front view, halfway between two joints and square to the line between them."""
    long = math.dist(start, end)
    along = tuple((e - s) / long for s, e in zip(start, end))
    side = (along[2], 0, -along[0])
    turned = {}
    for edge in edges:
        for i in edge:
            if i not in turned:
                d = [p - s for p, s in zip(points[i], start)]
                turned[i] = (sum(a * b for a, b in zip(d, side)), 0., sum(a * b for a, b in zip(d, along)))
    return width([p for p in cuts(turned, edges, [long / 2])[0] if abs(p[0]) < long])


def judge(first: dict[str, float], other: dict[str, float], dressed: bool = True) -> list[str]:
    """What the user is likely to object to in a variant, next to the original."""
    found = []
    taller, wider = (other[k] / first[k] for k in ("height", "shoulder joints"))
    if wider / taller > FLAT:
        found.append(f"pressed flat: {taller:.0%} of the height, but {wider:.0%} of the shoulders")
    name = "chin to shoulder joints / height"
    if abs(other[name] / first[name] - 1) > NECK:
        found.append(f"the neck looks {'long' if other[name] > first[name] else 'short, or the shoulders raised'}: from the chin to the shoulder joints "
                     f"{other[name]:.1%} of the height, original {first[name]:.1%}")
    if other["neck"] / first["neck"] > THICK:
        found.append(f"thick neck: {other['neck']:.2f} of the shoulders, original {first['neck']:.2f}")
    if other.get("iris, degrees outwards", 0) > TURNED:
        found.append(f"the eyes bulge or look apart: the iris is turned {other['iris, degrees outwards']:.0f} degrees outwards, limit {TURNED}")
    if other["heads"] < ROUND[0] and other.get("skull, width / height", 1) < ROUND[1]:
        found.append(f"the skull is long like an egg: width / height {other['skull, width / height']:.2f}, at least {ROUND[1]} below {ROUND[0]} heads")
    for name in ("upper sleeve", "waist", "widest below the waist", "thigh") if dressed else ():
        change = other[name] / first[name] - 1
        if abs(change) > OUTLINE:
            found.append(f"another outline than the original: {name} {other[name]:.2f} of the shoulders, original {first[name]:.2f} ({change:+.0%})")
    return found


def table(found: dict[str, dict[str, float]]) -> list[str]:
    """One line per measure, one column per file."""
    names = [path.replace("\\", "/").split("/")[-1].removesuffix(".blend") for path in found]
    if len(set(names)) < len(names):   # versions of one file in several folders
        names = ["/".join(path.replace("\\", "/").split("/")[-2:]).removesuffix(".blend") for path in found]
    columns = [max(len(n), 8) for n in names]
    rows = list(dict.fromkeys(row for values in found.values() for row in values))
    lines = [" " * 34 + "  ".join(n.rjust(w) for n, w in zip(names, columns))]
    for row in rows:
        cells = [values.get(row, math.nan) for values in found.values()]
        lines.append(f"{row:34}" + "  ".join(("-" if math.isnan(v) else f"{v:.3f}").rjust(w) for v, w in zip(cells, columns)))
    return lines


def collect(path: str, hair: list[str], hide: list[str], named: dict[str, str]) -> dict:
    """Open a file in Blender and take what `measure` needs."""
    import os

    import bpy
    bpy.ops.wm.open_mainfile(filepath=os.path.abspath(path))
    scene = [o for o in bpy.context.view_layer.objects if not o.hide_render and not fits(o.name, hide)]
    armatures = sorted((o for o in bpy.context.scene.objects if o.type == "ARMATURE"), key=lambda o: -len(o.data.bones))
    if not armatures:
        raise ValueError(f"{path}: no armature, so the joints are not known")
    armature = armatures[0]
    armature.data.pose_position = "REST"
    bpy.context.view_layer.update()
    heads = {b.name: tuple(armature.matrix_world @ b.head_local) for b in armature.data.bones}
    joints = find_joints(heads, named)
    part_of = {}
    for part, joint in (("neck", "neck"), ("head", "head"), ("arm", "shoulder"), ("leg", "hip"), ("eye", "eye")):
        for side, name in enumerate(joints.get(joint, [])):
            bone = armature.data.bones[name]
            for b in [bone, *bone.children_recursive]:
                part_of[b.name] = part if side == 0 else {"arm": "arm", "leg": "other leg"}.get(part, part)
    points, edges, parts, eye = [], [], [], []   # eye: normal and area of each face of the eye on the +X side
    graph = bpy.context.evaluated_depsgraph_get()
    for obj in (o for o in scene if o.type == "MESH"):
        shown = obj.evaluated_get(graph)
        mesh = shown.to_mesh()
        groups = {g.index: part_of.get(g.name, "body") for g in obj.vertex_groups if g.name in heads}
        materials = [s.material.name if s.material else "" for s in obj.material_slots] or [""]
        hairy = {v for f in mesh.polygons if fits(obj.name, hair) or fits(materials[min(f.material_index, len(materials) - 1)], hair) for v in f.vertices}
        whole = part_of.get(obj.parent_bone, "body") if obj.parent_type == "BONE" else "body"
        start = len(points)
        for vertex in mesh.vertices:
            share = {}
            for g in vertex.groups:
                if g.group in groups:
                    share[groups[g.group]] = share.get(groups[g.group], 0.) + g.weight
            points.append(tuple(obj.matrix_world @ vertex.co))
            parts.append("hair" if vertex.index in hairy else max(share, key=share.get) if share else whole)
        edges += [(start + e.vertices[0], start + e.vertices[1]) for e in mesh.edges]
        turn = obj.matrix_world.to_3x3().inverted().transposed()
        for face in mesh.polygons:
            if all(parts[start + i] == "eye" and points[start + i][0] > 0 for i in face.vertices):
                eye.append((tuple((turn @ face.normal).normalized()), face.area))
        shown.to_mesh_clear()
    sides = {joint: heads[names[0]] for joint, names in joints.items()}
    return {"points": points, "edges": edges, "parts": parts, "joints": sides, **eye_turn(eye)}


def eye_turn(faces: list[tuple[tuple[float, float, float], float]]) -> dict[str, float]:
    """How far an eye on the +X side looks outwards, from the normals and areas of its faces. The normals of a closed ball cancel
    each other out and say nothing."""
    x, y = (sum(normal[i] * area for normal, area in faces) for i in (0, 1))
    if math.hypot(x, y) <= sum(area for _, area in faces) * .3:
        return {}
    return {"eye_turn": math.degrees(math.atan2(x, -y))}


def fits(name: str, patterns: list[str]) -> bool:
    return any(fnmatch.fnmatchcase(name.lower(), p.lower()) for p in patterns)


def main() -> int:
    args = parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    found = {path: measure(collect(path, args.hair or ["*hair*"], args.hide, dict(args.bones))) for path in dict.fromkeys([args.original, *args.variants])}
    print("\n".join(table(found)))
    warnings = {path: judge(found[args.original], values, not args.undressed) for path, values in found.items() if path != args.original}
    for path, lines in warnings.items():
        for line in lines:
            print(f"WARNING {path}: {line}")
    print(f"RESULT {sum(map(len, warnings.values()))} warnings")
    if args.report:
        with open(args.report, "w", encoding="utf-8") as file:
            json.dump({path: {**values, "warnings": warnings.get(path, [])} for path, values in found.items()}, file, ensure_ascii=False, indent=1)
    return 0


def run() -> int:
    """The exit code. Without this, Blender would print a failure itself and still end with 0."""
    try:
        return main()
    except Exception:
        traceback.print_exc()
        return 2


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(run())
