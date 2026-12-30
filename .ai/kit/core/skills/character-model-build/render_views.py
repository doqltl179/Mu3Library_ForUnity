"""Render small views of a character model, one after the other, onto one picture. Saves nothing in the model.

    blender -b --factory-startup -P render_views.py -- MODEL.blend OUT.png [--frame X,Y,Z,HEIGHT]
        [--views 0,35,65,90,180,-65,0:20,0:-20] [--clay | --stripes] [--light -39:37]
        [--hide "Hair_*" ...] [--show "Body_*" ...] [--size 420] [--samples 8] [--columns 4] [--cpu]

A view is AZIMUTH or AZIMUTH:ELEVATION in degrees. 0 looks at the front, which faces -Y; 90 looks at the character's
left side (+X). --frame gives the point to look at and the height the picture shows, in scene units; without it the
picture holds everything that is visible. Use the same --frame for two versions that are to be compared.
--clay shows the shape alone in gray, without textures, under one light from the direction --light, written like a view.
--stripes shows it in stripes that follow where the surface points: where they bend sharply, break off, or form an
island, the surface is uneven. --cpu renders on the CPU, for a computer whose GPU is in use; materials that work only in
EEVEE, such as those with "Shader to RGB", then look wrong. The exit code is 0, 1 when a name fits no object or nothing
renders, and 2 when anything else failed.
"""
from __future__ import annotations

import argparse
import fnmatch
import math
import sys
import traceback

BACKGROUND = (0.84, 0.84, 0.85)
VIEWS = "0,35,65,90,180,-65,0:20,0:-20"


def parse_args(argv: list[str]) -> argparse.Namespace:
    parser = argparse.ArgumentParser(prog="render_views.py")
    parser.add_argument("model")
    parser.add_argument("out")
    parser.add_argument("--frame", type=frame)
    parser.add_argument("--views", type=views, default=views(VIEWS))
    shape = parser.add_mutually_exclusive_group()
    shape.add_argument("--clay", action="store_true")
    shape.add_argument("--stripes", action="store_true")
    parser.add_argument("--light", type=view, default=(-39, 37))
    parser.add_argument("--hide", action="append", default=[], metavar="PATTERN")
    parser.add_argument("--show", action="append", default=[], metavar="PATTERN")
    parser.add_argument("--size", type=int, default=420)
    parser.add_argument("--samples", type=int, default=8)
    parser.add_argument("--columns", type=int, default=4)
    parser.add_argument("--cpu", action="store_true")
    return parser.parse_args(join_negative(argv))


def join_negative(argv: list[str]) -> list[str]:
    """Join '--views -35,0' to '--views=-35,0', since argparse takes a value that starts with '-' for an option."""
    out: list[str] = []
    for arg in argv:
        if out and out[-1] in {"--views", "--frame", "--light"}:
            out[-1] += "=" + arg
        else:
            out.append(arg)
    return out


def frame(text: str) -> tuple[float, ...]:
    values = tuple(float(v) for v in text.split(","))
    if len(values) != 4 or values[3] <= 0:
        raise argparse.ArgumentTypeError(f"{text!r} is not X,Y,Z,HEIGHT with a height above 0")
    return values


def view(text: str) -> tuple[float, float]:
    azimuth, _, elevation = text.partition(":")
    if abs(float(elevation or 0)) > 89:
        raise argparse.ArgumentTypeError(f"the elevation in {text!r} is steeper than 89 degrees")
    return float(azimuth), float(elevation or 0)


def views(text: str) -> list[tuple[float, float]]:
    return [view(part) for part in text.split(",")]


def towards_camera(azimuth: float, elevation: float) -> tuple[float, float, float]:
    """The direction from the character to the camera, or to the light."""
    a, e = math.radians(azimuth), math.radians(elevation)
    return math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)


def cell(index: int, count: int, columns: int) -> tuple[int, int]:
    """Column and row, counted from the bottom as Blender stores pictures, of a view on the sheet."""
    rows = -(-count // columns)
    return index % columns, rows - 1 - index // columns


def unknown(patterns: list[str], names: list[str]) -> list[str]:
    """The patterns that fit no object, so that a typing error does not pass for a finished picture."""
    return [p for p in patterns if not fnmatch.filter(names, p)]


def shape_material(light: tuple[float, float] | None):
    """Gray, or stripes without a light, that depend only on where a face points, so that no lamp can hide a dent."""
    import bpy
    material = bpy.data.materials.new("views_clay")
    if material.node_tree is None:
        material.use_nodes = True
    tree = material.node_tree
    tree.nodes.clear()
    normal, dot = tree.nodes.new("ShaderNodeNewGeometry"), tree.nodes.new("ShaderNodeVectorMath")
    ramp, glow = tree.nodes.new("ShaderNodeMapRange"), tree.nodes.new("ShaderNodeEmission")
    dot.operation, dot.inputs[1].default_value = "DOT_PRODUCT", towards_camera(*light) if light else (0, 7, 14)
    low, high, dark, bright = (-1, 1, 0.03, 0.72) if light else (-0.25, 0.25, 0.02, 0.75)
    for name, value in (("From Min", low), ("From Max", high), ("To Min", dark), ("To Max", bright)):
        ramp.inputs[name].default_value = value
    out = tree.nodes.new("ShaderNodeOutputMaterial")
    tree.links.new(normal.outputs["Normal"], dot.inputs[0])
    if light:
        tree.links.new(dot.outputs["Value"], ramp.inputs["Value"])
    else:
        wave = tree.nodes.new("ShaderNodeMath")
        wave.operation = "SINE"
        tree.links.new(dot.outputs["Value"], wave.inputs[0])
        tree.links.new(wave.outputs["Value"], ramp.inputs["Value"])
    tree.links.new(ramp.outputs["Result"], glow.inputs["Color"])
    tree.links.new(glow.outputs["Emission"], out.inputs["Surface"])
    return material


def prepare(args: argparse.Namespace) -> None:
    import os

    import bpy
    bpy.ops.wm.open_mainfile(filepath=os.path.abspath(args.model))
    scene = bpy.context.scene
    wrong = unknown(args.hide + args.show, [o.name for o in bpy.data.objects])
    if wrong:
        raise SystemExit(f"ERROR no object fits {', '.join(wrong)}")
    fits = lambda name, patterns: any(fnmatch.fnmatchcase(name, p) for p in patterns)
    shown = bpy.data.collections.new("render_views")   # so that an object shows although its collection is off
    scene.collection.children.link(shown)
    for obj in bpy.data.objects:
        if fits(obj.name, args.show):
            shown.objects.link(obj)
            obj.hide_render = False
    for obj in bpy.data.objects:
        if fits(obj.name, args.hide):
            obj.hide_render = True
    if args.clay or args.stripes:
        material = shape_material(args.light if args.clay else None)
        for layer in scene.view_layers:
            layer.material_override = material
        scene.view_settings.view_transform = "Standard"
    if args.cpu:
        scene.render.engine = "CYCLES"
        scene.cycles.device, scene.cycles.samples, scene.cycles.use_denoising = "CPU", args.samples, False
    elif scene.render.engine != "CYCLES":
        scene.eevee.taa_render_samples = args.samples
    else:
        scene.cycles.samples = args.samples
    render = scene.render
    render.resolution_x = render.resolution_y = args.size
    render.resolution_percentage, render.film_transparent, render.use_compositing = 100, True, False
    render.use_border = False   # a file can come with a cut-out or a movie format that was set for something else
    if hasattr(render.image_settings, "media_type"):
        render.image_settings.media_type = "IMAGE"
    render.image_settings.file_format, render.image_settings.color_mode = "PNG", "RGBA"


def rendered_objects(layers=None) -> set[str]:
    """The names of the objects that show in a render: neither they nor all collections that hold them are off.

    check_model.py holds a copy, since each script has to run on its own.
    """
    import bpy
    if layers is None:
        layers = [view.layer_collection for view in bpy.context.scene.view_layers if view.use]
    found = set()
    for layer in layers:
        if not layer.exclude and not layer.collection.hide_render:
            found |= {o.name_full for o in layer.collection.objects if not o.hide_render} | rendered_objects(layer.children)
    return found


def visible_box() -> tuple[float, ...]:
    """The middle of everything that renders, and the height that shows a ball around all of it."""
    import bpy
    from mathutils import Vector
    shown, everything = rendered_objects(), bpy.data.collections.new("visible_box")
    bpy.context.scene.collection.children.link(everything)   # Blender evaluates nothing that is off in the viewport
    for obj in bpy.data.objects:
        if obj.name_full in shown:
            everything.objects.link(obj)
            obj.hide_viewport = False
            obj.hide_set(False)   # the H key hides an object from the viewport only
    corners = []
    for instance in bpy.context.evaluated_depsgraph_get().object_instances:   # curves and instances have their faces here
        obj, source = instance.object, (instance.parent or instance.object).original
        if source.name_full in shown and (obj.type == "CURVES" or getattr(obj.data, "polygons", ())):
            corners += [instance.matrix_world @ Vector(c) for c in obj.bound_box]
    bpy.data.collections.remove(everything)
    if not corners:
        raise SystemExit("ERROR nothing in the model renders")
    low, high = ([pick(c[i] for c in corners) for i in range(3)] for pick in (min, max))
    return *((l + h) / 2 for l, h in zip(low, high)), 1.04 * math.dist(low, high)


def render_all(args: argparse.Namespace) -> None:
    import os
    import tempfile

    import bpy
    import numpy as np
    from mathutils import Vector
    prepare(args)
    x, y, z, height = args.frame or visible_box()
    scene, data = bpy.context.scene, bpy.data.cameras.new("views")
    camera = bpy.data.objects.new("views", data)
    scene.collection.objects.link(camera)
    scene.camera, data.lens = camera, 85
    distance = height / (2 * math.tan(data.angle / 2))
    data.clip_start, data.clip_end = distance / 100, distance * 10
    count, rows = len(args.views), -(-len(args.views) // args.columns)
    columns = min(args.columns, count)
    sheet = np.ones((rows * args.size, columns * args.size, 4), "f4")
    sheet[..., :3] = BACKGROUND
    with tempfile.TemporaryDirectory() as folder:
        for index, (azimuth, elevation) in enumerate(args.views):
            towards = Vector(towards_camera(azimuth, elevation))
            camera.location = Vector((x, y, z)) + towards * distance
            camera.rotation_euler = towards.to_track_quat("Z", "Y").to_euler()
            scene.render.filepath = os.path.join(folder, f"{index}.png")
            bpy.ops.render.render(write_still=True)
            picture = bpy.data.images.load(scene.render.filepath)
            pixels = np.empty(args.size * args.size * 4, "f4")
            picture.pixels.foreach_get(pixels)
            bpy.data.images.remove(picture)
            pixels = pixels.reshape(args.size, args.size, 4)
            column, row = cell(index, count, columns)
            part = sheet[row * args.size:(row + 1) * args.size, column * args.size:(column + 1) * args.size]
            part[..., :3] += (pixels[..., :3] - part[..., :3]) * pixels[..., 3:]
    result = bpy.data.images.new("sheet", columns * args.size, rows * args.size, alpha=False)
    result.pixels.foreach_set(sheet.ravel())
    result.filepath_raw, result.file_format = os.path.abspath(args.out), "PNG"
    result.save()
    print(f"VIEWS {count} views, frame {x:.3f},{y:.3f},{z:.3f},{height:.3f} -> {args.out}")


def main() -> int:
    render_all(parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []))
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
