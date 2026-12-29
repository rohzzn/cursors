"""
Photographs the packet at every step of the tear, on nothing. Runs in Blender:
blender -b --factory-startup --python light.py [-- <samples> [<picture> ...]]

The side of a sheet that was printed is the outside: foil where there's no ink, and paper-white where it's torn. The
other side is silver.
"""
import glob
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

WORK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "obj", "packet")
WIDE, TALL, PIXELS = 3.0, 3.24, 1000  # what's in the picture, and how many pixels high it is
asked = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
data, scene = bpy.data, bpy.context.scene
for thing in list(data.objects):
    data.objects.remove(thing)


def linear(color):
    return tuple((int(color[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))


# ---- What it's made of -------------------------------------------------------------------------

def film():
    material = data.materials.new("film")
    material.use_nodes = True
    tree = material.node_tree
    tree.nodes.clear()
    link = tree.links.new

    def node(kind, **values):
        new = tree.nodes.new("ShaderNode" + kind)
        for name, value in values.items():
            new.inputs[name.replace("_", " ")].default_value = value
        return new

    def picture(name, space, **how):
        image = node("TexImage")
        image.image = data.images.load(os.path.join(WORK, name))
        image.image.colorspace_settings.name = space
        image.extension = "EXTEND"
        for key, value in how.items():
            setattr(image, key, value)
        link(uv.outputs[0], image.inputs[0])
        return image

    def between(bare, painted):
        """One value for the bare foil and another one for the ink on it."""
        value = node("MapRange")
        value.inputs[3].default_value, value.inputs[4].default_value = bare, painted
        link(paint.outputs[0], value.inputs[0])
        return value.outputs[0]

    uv = node("UVMap")
    ink = picture("print.png", "sRGB", interpolation="Cubic")
    paint = picture("paint.png", "Non-Color")
    outside, inside = node("BsdfPrincipled", Coat_Roughness=.07), node("BsdfPrincipled", Base_Color=(*linear("eef0fa"), 1), Metallic=.55, Roughness=.38)

    torn = node("Attribute")
    torn.attribute_name = "torn"
    color = node("Mix")
    color.data_type = "RGBA"
    color.inputs[7].default_value = (1, 1, 1, 1)
    link(torn.outputs["Fac"], color.inputs[0])
    link(ink.outputs[0], color.inputs[6])
    link(color.outputs[2], outside.inputs["Base Color"])
    for name, bare, painted in (("Metallic", .82, 0), ("Roughness", .24, .42), ("Coat Weight", .5, .22), ("Specular IOR Level", .5, .12)):
        link(between(bare, painted), outside.inputs[name])

    creases, bump = node("TexNoise", Scale=34, Detail=5, Roughness=.55), node("Bump", Strength=.05, Distance=.02)
    link(uv.outputs[0], creases.inputs["Vector"])
    link(creases.outputs[0], bump.inputs["Height"])
    link(bump.outputs[0], outside.inputs["Normal"])

    sides, side = node("MixShader"), node("NewGeometry")
    link(side.outputs["Backfacing"], sides.inputs[0])
    link(outside.outputs[0], sides.inputs[1])
    link(inside.outputs[0], sides.inputs[2])
    link(sides.outputs[0], node("OutputMaterial").inputs["Surface"])
    return material


material, sheets = film(), []
packet = data.objects.new("packet", None)
packet.rotation_euler = [math.radians(angle) for angle in (10, 7, -6)]
scene.collection.objects.link(packet)


def show(step, without):
    """Puts the sheets of one step before the camera."""
    for sheet in sheets:
        mesh = sheet.data
        data.objects.remove(sheet)
        data.meshes.remove(mesh)
    sheets.clear()
    grids = np.load(os.path.join(WORK, step + ".npz"))
    for name in ("front", "back", "strip", "backstrip"):
        if name in without:
            continue
        points = grids[name]
        rows, columns = points.shape[:2]
        index = np.arange(rows * columns).reshape(rows, columns)
        faces = np.stack([index[:-1, :-1], index[:-1, 1:], index[1:, 1:], index[1:, :-1]], -1).reshape(-1, 4)
        if name.startswith("back"):
            faces = faces[:, ::-1]
        mesh = data.meshes.new(name)
        mesh.vertices.add(rows * columns)
        mesh.vertices.foreach_set("co", points.ravel())
        mesh.loops.add(faces.size)
        mesh.loops.foreach_set("vertex_index", faces.astype(np.int32).ravel())
        mesh.polygons.add(len(faces))
        mesh.polygons.foreach_set("loop_start", np.arange(0, faces.size, 4, dtype=np.int32))
        mesh.update(calc_edges=True)
        mesh.polygons.foreach_set("use_smooth", np.ones(len(faces), bool))
        mesh.uv_layers.new(name="UVMap").data.foreach_set("uv", grids[name + "_uv"].reshape(-1, 2)[faces.ravel()].ravel())
        mesh.attributes.new("torn", "FLOAT", "POINT").data.foreach_set("value", grids[name + "_edge"].ravel())
        mesh.materials.append(material)
        sheet = data.objects.new(name, mesh)
        scene.collection.objects.link(sheet)
        sheet.parent = packet
        sheets.append(sheet)


# ---- Light -------------------------------------------------------------------------------------

for place, aim, wide, tall, power, color in (
        ((-3.2, 3.4, 4.6), (0, .2, 0), 3.0, 2.2, 260, "ffffff"),
        ((4.2, .6, 2.6), (0, 0, 0), .7, 4.4, 120, "dfe8ff"),
        ((-4.4, -1.6, 2.2), (0, 0, 0), .5, 3.6, 60, "ffe9f4"),
        ((.4, -4.4, 3.4), (0, 0, 0), 3.2, .8, 70, "cfe0ff")):
    lamp = data.lights.new("lamp", "AREA")
    lamp.shape, lamp.size, lamp.size_y, lamp.energy, lamp.color = "RECTANGLE", wide, tall, power, linear(color)
    thing = data.objects.new("lamp", lamp)
    thing.location = place
    thing.rotation_euler = (Vector(aim) - Vector(place)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(thing)

# White from above and a warm pink from below, which the foil shows in its folds.
scene.world = data.worlds.new("world")
scene.world.use_nodes = True
tree = scene.world.node_tree
tree.nodes.clear()
place, height, share, ramp, sky, out = [tree.nodes.new("ShaderNode" + kind) for kind in ("TexCoord", "SeparateXYZ", "MapRange", "ValToRGB", "Background", "OutputWorld")]
share.inputs[1].default_value, share.inputs[2].default_value = -1, 1
for stop, at, color in zip(ramp.color_ramp.elements, (.28, .80), ("d9a9d0", "ffffff")):
    stop.position, stop.color = at, (*linear(color), 1)
sky.inputs[1].default_value = .75 * 1.35
tree.links.new(place.outputs["Generated"], height.inputs[0])
tree.links.new(height.outputs["Z"], share.inputs[0])
tree.links.new(share.outputs[0], ramp.inputs[0])
tree.links.new(ramp.outputs[0], sky.inputs[0])
tree.links.new(sky.outputs[0], out.inputs[0])

# ---- Camera ------------------------------------------------------------------------------------

lens = data.cameras.new("camera")
lens.lens, lens.sensor_fit, lens.sensor_height = 90, "VERTICAL", 24
scene.camera = data.objects.new("camera", lens)
scene.camera.location = (.18, 0, TALL * 90 / 24)  # the strip needs some room on the right
scene.collection.objects.link(scene.camera)
scene.render.engine = "CYCLES"
scene.cycles.samples = int(asked[0]) if asked else 220
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 8
try:
    graphics = bpy.context.preferences.addons["cycles"].preferences
    graphics.compute_device_type = "OPTIX"
    graphics.get_devices()
    for device in graphics.devices:
        device.use = device.type == "OPTIX"
    scene.cycles.device = "GPU"
except Exception as error:
    print("without the graphics card:", error)
scene.view_settings.view_transform = "Standard"
scene.render.film_transparent = True
scene.render.resolution_x, scene.render.resolution_y = 2 * round(PIXELS * WIDE / TALL / 2), PIXELS
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"

steps = sorted(os.path.splitext(os.path.basename(file))[0] for file in glob.glob(os.path.join(WORK, "tear-*.npz")))
pictures = {step: (step, ()) for step in steps}
# The empty packet, only its front, and the strip on its own.
pictures["open"] = (steps[-1], ("strip", "backstrip"))
pictures["front"] = (steps[-1], ("strip", "backstrip", "back"))
pictures["strip"] = (steps[-1], ("front", "back"))
for name in asked[1:] or pictures:
    show(*pictures[name])
    scene.render.filepath = os.path.join(WORK, name + ".png")
    bpy.ops.render.render(write_still=True)
print("photographed")
