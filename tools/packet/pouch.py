"""
Blows a flat pouch up until its film folds the way a packet's does. Runs in Blender:
blender -b --factory-startup --python pouch.py

The packet is 2.0 wide and 2.8 high, and its welded ends are 0.19 each. Writes the part between them to pouch.npz: the
front and the back, each as a grid of points.
"""
import os

import bpy
import numpy as np

WORK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "obj", "packet")
WIDTH, HEIGHT, STEP, FRAMES = 2.0, 2.8 - 2 * .19, .02, 46

for thing in list(bpy.data.objects):
    bpy.data.objects.remove(thing)
random = np.random.default_rng(3)
across, up = round(WIDTH / STEP) + 1, round(HEIGHT / STEP) + 1
u, v = np.meshgrid(np.linspace(-1, 1, across), np.linspace(-1, 1, up))
bulge = (1 - u ** 2) * (1 - v ** 2)


def uneven():
    """Something for the folds to begin with."""
    a = random.normal(size=(9, 7))
    return sum(a[i, j] * np.cos((i + 1) * 1.1 * (v + 1.3 * j)) * np.sin((j + 1) * 1.3 * (u + .7 * i))
               for i in range(9) for j in range(7)) / 12


front = np.dstack([u * WIDTH / 2, v * HEIGHT / 2, .02 * bulge + .012 * bulge * uneven()])
back = np.dstack([u * WIDTH / 2, v * HEIGHT / 2, -.02 * bulge + .012 * bulge * uneven()])

# Front and back share the points along their edges.
of_front = np.arange(across * up).reshape(up, across)
inner = np.zeros((up, across), bool)
inner[1:-1, 1:-1] = True
of_back = of_front.copy()
of_back[inner] = across * up + np.arange(inner.sum())


def faces(points):
    return np.stack([points[:-1, :-1], points[:-1, 1:], points[1:, 1:], points[1:, :-1]], -1).reshape(-1, 4)


mesh = bpy.data.meshes.new("pouch")
mesh.from_pydata(np.concatenate([front.reshape(-1, 3), back[inner]]).tolist(), [],
                 np.concatenate([faces(of_front), faces(of_back)[:, ::-1]]).tolist())
mesh.update()
pouch = bpy.data.objects.new("pouch", mesh)
bpy.context.scene.collection.objects.link(pouch)

# The welded ends are held, and come closer while it fills.
pouch.vertex_groups.new(name="ends").add(np.concatenate([of_front[0], of_front[-1]]).tolist(), 1, "REPLACE")
pouch.shape_key_add(name="flat")
pulled = pouch.shape_key_add(name="pulled")
for row, way in ((of_front[0], .05), (of_front[-1], -.05)):
    for point in row:
        pulled.data[int(point)].co.y += way
for frame, value in ((1, 0), (22, 1)):
    pulled.value = value
    pulled.keyframe_insert("value", frame=frame)

scene = bpy.context.scene
scene.gravity = (0, 0, 0)
scene.frame_start, scene.frame_end = 1, FRAMES
cloth = pouch.modifiers.new("cloth", "CLOTH")
film = cloth.settings
film.quality = 8
film.mass = .15
film.tension_stiffness = film.compression_stiffness = 40
film.shear_stiffness = 20
film.bending_stiffness = .25
film.tension_damping = film.compression_damping = film.shear_damping = 5
film.bending_damping = .5
film.air_damping = 2
film.use_pressure = True
film.uniform_pressure_force = 3
film.vertex_group_mass = "ends"
film.pin_stiffness = 1
cloth.collision_settings.use_self_collision = True
cloth.collision_settings.self_distance_min = .006
cloth.collision_settings.use_collision = False
cloth.point_cache.frame_end = FRAMES
for frame in range(1, FRAMES + 1):
    scene.frame_set(frame)

blown = pouch.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
points = np.empty(len(blown.vertices) * 3, np.float32)
blown.vertices.foreach_get("co", points)
points = points.reshape(-1, 3)
os.makedirs(WORK, exist_ok=True)
np.savez(os.path.join(WORK, "pouch.npz"), front=points[of_front], back=points[of_back])
print("blown up")
