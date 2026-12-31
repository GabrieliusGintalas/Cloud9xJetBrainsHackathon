"""Builds the Flickstep models from scratch and exports them to Assets/Models.

The enemy is the exception: it is Unity's default humanoid, in Assets/Models/Unity.

    blender --background --python Tools/build_models.py -- [preview folder]

All positions are in Unity's axes: X right, Y up, Z forward, in meters. Material names are swapped
for the game's own materials by Assets/Editor/Art.cs.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTPUT = os.path.join(ROOT, "Assets", "Models")
PREVIEW = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else None

COLORS = {
    "Gun": (0.16, 0.19, 0.24), "GunLight": (0.4, 0.47, 0.56), "GunDark": (0.03, 0.03, 0.035), "Prop": (0.2, 0.26, 0.35),
    "Slab": (0.1, 0.14, 0.2), "Wall": (0.32, 0.4, 0.5), "Trim": (0, 0.7, 1), "Glow": (0.85, 0.95, 1), "Cloud": (0.86, 0.92, 0.98),
}


def to_blender(p):
    return Vector((-p[0], -p[2], p[1]))


class Part:
    """One object. Collects flat-shaded shapes, each with its own material."""

    def __init__(self, name, pivot=(0, 0, 0)):
        self.name, self.pivot = name, Vector(pivot)
        self.bm = bmesh.new()
        self.materials = []

    def _finish(self, verts, faces, material):
        if material not in self.materials:
            self.materials.append(material)
        for face in faces:
            face.material_index = self.materials.index(material)
            face.smooth = False
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)

    def loft(self, rings, material):
        """Joins rings of points, all the same length, and closes both ends."""
        rows = [[self.bm.verts.new(to_blender(Vector(p) - self.pivot)) for p in ring] for ring in rings]
        faces = [self.bm.faces.new(rows[0]), self.bm.faces.new(rows[-1])]
        count = len(rows[0])
        for a, b in zip(rows, rows[1:]):
            for i in range(count):
                j = (i + 1) % count
                faces.append(self.bm.faces.new((a[i], a[j], b[j], b[i])))
        self._finish([v for row in rows for v in row], faces, material)

    def box(self, center, size, material, bevel=0.0, turn=(0, 0, 0)):
        """turn is in degrees around X, Y and Z."""
        cx, cy, cz = center
        hx, hy, hz = (s / 2 for s in size)
        b = min(bevel, hx * 0.9, hy * 0.9, hz * 0.9)
        rotation = Matrix.Rotation(math.radians(turn[1]), 3, "Y") @ Matrix.Rotation(math.radians(turn[0]), 3, "X") @ Matrix.Rotation(math.radians(turn[2]), 3, "Z")

        def ring(y, inset):
            x, z = hx - inset, hz - inset
            if b == 0:
                points = [(-x, y, -z), (x, y, -z), (x, y, z), (-x, y, z)]
            else:
                points = [(-x + b, y, -z), (x - b, y, -z), (x, y, -z + b), (x, y, z - b), (x - b, y, z), (-x + b, y, z), (-x, y, z - b), (-x, y, -z + b)]
            return [rotation @ Vector(p) + Vector((cx, cy, cz)) for p in points]

        if b == 0:
            self.loft([ring(-hy, 0), ring(hy, 0)], material)
        else:
            self.loft([ring(-hy, b * 0.99), ring(-hy + b, 0), ring(hy - b, 0), ring(hy, b * 0.99)], material)

    def tube(self, points, material, sides=8):
        """points: (position, radius). A cylinder, cone or bent pipe."""
        rings = []
        for i, (p, r) in enumerate(points):
            before, after = Vector(points[max(i - 1, 0)][0]), Vector(points[min(i + 1, len(points) - 1)][0])
            along = (after - before).normalized()
            side = along.cross(Vector((0, 1, 0)) if abs(along.y) < 0.9 else Vector((0, 0, 1))).normalized()
            up = along.cross(side)
            rings.append([Vector(p) + (side * math.cos(t) + up * math.sin(t)) * r for t in (2 * math.pi * (k + 0.5) / sides for k in range(sides))])
        self.loft(rings, material)

    def build(self, parent=None, parent_pivot=(0, 0, 0)):
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for name in self.materials:
            mesh.materials.append(material_named(name))
        item = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(item)
        item.location = to_blender(self.pivot - Vector(parent_pivot))
        item.parent = parent
        return item


def material_named(name):
    material = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    material.diffuse_color = (*COLORS[name], 1)
    return material


# ---------------------------------------------------------------- Pistol: chunky shapes, wide bevels and few, bold details

def pistol():
    m, light, dark, glow = "Gun", "GunLight", "GunDark", "Trim"
    slide = Part("Slide")

    def section(z, w, bottom, top, cut):
        return [(-w + cut * 0.35, bottom, z), (w - cut * 0.35, bottom, z), (w, bottom + cut * 0.5, z), (w, top - cut, z), (w - cut, top, z), (-w + cut, top, z), (-w, top - cut, z), (-w, bottom + cut * 0.5, z)]

    slide.loft([section(-0.066, 0.0215, 0.047, 0.095, 0.011), section(-0.058, 0.0255, 0.043, 0.100, 0.012), section(0.150, 0.0255, 0.043, 0.100, 0.012),
                section(0.166, 0.0235, 0.045, 0.096, 0.012), section(0.226, 0.0235, 0.045, 0.096, 0.012), section(0.238, 0.0195, 0.050, 0.091, 0.012)], m)
    for side in (-1, 1):
        # Four deep grip cuts at the back, two at the front.
        for z in (-0.046, -0.034, -0.022, -0.010):
            slide.box((side * 0.0252, 0.071, z), (0.0035, 0.034, 0.0058), dark, turn=(18, 0, 0))
        for z in (0.184, 0.197):
            slide.box((side * 0.0232, 0.070, z), (0.0035, 0.028, 0.0058), dark, turn=(18, 0, 0))
        slide.box((side * 0.0253, 0.0565, 0.078), (0.0034, 0.0062, 0.128), glow, 0.001)
    slide.box((0.010, 0.0905, 0.086), (0.034, 0.023, 0.058), dark, 0.003)
    slide.box((0.009, 0.0885, 0.086), (0.0335, 0.0225, 0.048), light, 0.003)
    # Raised rib along the top, with big sights.
    slide.box((0, 0.1015, 0.060), (0.015, 0.005, 0.225), dark, 0.0015)
    slide.loft([[(-0.0055, 0.100, 0.196), (0.0055, 0.100, 0.196), (0.0055, 0.114, 0.203), (-0.0055, 0.114, 0.203)],
                [(-0.0055, 0.100, 0.222), (0.0055, 0.100, 0.222), (0.0055, 0.114, 0.215), (-0.0055, 0.114, 0.215)]], light)
    slide.box((0, 0.1095, 0.2005), (0.005, 0.005, 0.004), glow)
    for side in (-1, 1):
        slide.box((side * 0.0118, 0.1075, -0.046), (0.0115, 0.015, 0.021), light, 0.002)
        slide.box((side * 0.0118, 0.1085, -0.057), (0.0046, 0.0046, 0.002), glow)
    slide.build()

    frame = Part("Frame")
    frame.tube([((0, 0.074, 0.19), 0.0165), ((0, 0.074, 0.247), 0.0165), ((0, 0.074, 0.252), 0.0135)], light, 8)
    frame.tube([((0, 0.074, 0.2515), 0.0085), ((0, 0.074, 0.2532), 0.0085)], dark, 8)

    def under(z, w, bottom, top=0.0445):
        return [(-w + 0.006, bottom, z), (w - 0.006, bottom, z), (w, bottom + 0.006, z), (w, top, z), (-w, top, z), (-w, bottom + 0.006, z)]

    frame.loft([under(-0.058, 0.0195, 0.026), under(-0.048, 0.0225, 0.014), under(0.086, 0.0225, 0.014), under(0.100, 0.0215, 0.010), under(0.205, 0.0215, 0.010), under(0.222, 0.0185, 0.022)], light)
    # Two notches in the rail below the barrel.
    for z in (0.135, 0.165):
        frame.box((0, 0.0085, z), (0.034, 0.008, 0.012), dark, 0.0015)

    def grip(y, front, back, w, cut=0.009):
        return [(-w + cut, y, back), (w - cut, y, back), (w, y, back + cut), (w, y, front - cut), (w - cut, y, front), (-w + cut, y, front), (-w, y, front - cut), (-w, y, back + cut)]

    frame.loft([grip(0.030, 0.026, -0.058, 0.0205), grip(0.004, 0.018, -0.058, 0.0205), grip(-0.030, 0.008, -0.070, 0.0205), grip(-0.088, -0.010, -0.090, 0.0215), grip(-0.100, -0.014, -0.093, 0.0215)], light)
    for side in (-1, 1):
        def panel(y, front, back, x):
            return [(side * 0.018, y, back), (side * x, y, back + 0.006), (side * x, y, front - 0.006), (side * 0.018, y, front)]
        frame.loft([panel(0.006, 0.006, -0.046, 0.0215), panel(-0.002, 0.007, -0.051, 0.0262), panel(-0.076, -0.016, -0.076, 0.0268), panel(-0.086, -0.021, -0.076, 0.0222)], dark)
        # A slanted cyan mark on each grip.
        frame.loft([[(side * 0.024, -0.030, -0.045), (side * 0.0278, -0.030, -0.045), (side * 0.0278, -0.030, -0.014), (side * 0.024, -0.030, -0.014)],
                    [(side * 0.024, -0.037, -0.049), (side * 0.0278, -0.037, -0.049), (side * 0.0278, -0.037, -0.018), (side * 0.024, -0.037, -0.018)]], glow)
    # A flared magazine base.
    frame.loft([grip(-0.099, -0.008, -0.098, 0.0235), grip(-0.106, -0.006, -0.103, 0.0255), grip(-0.116, -0.010, -0.105, 0.0245)], m)
    # Beavertail and a big hammer.
    frame.loft([[(-0.015, 0.012, -0.050), (0.015, 0.012, -0.050), (0.017, 0.044, -0.050), (-0.017, 0.044, -0.050)],
                [(-0.012, 0.026, -0.080), (0.012, 0.026, -0.080), (0.013, 0.040, -0.080), (-0.013, 0.040, -0.080)]], light)
    frame.box((0, 0.062, -0.072), (0.011, 0.034, 0.012), dark, 0.002, (-22, 0, 0))
    frame.box((0, 0.078, -0.081), (0.013, 0.010, 0.018), dark, 0.002, (-22, 0, 0))
    # A squared trigger guard.
    guard = [(0.020, 0.092), (-0.012, 0.088), (-0.022, 0.076), (-0.022, 0.034), (-0.012, 0.014)]
    for (y0, z0), (y1, z1) in zip(guard, guard[1:]):
        a, b = Vector((0, y0, z0)), Vector((0, y1, z1))
        n = Vector((0, -(b - a).z, (b - a).y)).normalized() * 0.0042
        frame.loft([[p + Vector((-0.0085, 0, 0)) - n, p + Vector((0.0085, 0, 0)) - n, p + Vector((0.0085, 0, 0)) + n, p + Vector((-0.0085, 0, 0)) + n] for p in (a, b)], light)
    frame.loft([[(-0.0052, 0.016, 0.042), (0.0052, 0.016, 0.042), (0.0052, 0.016, 0.056), (-0.0052, 0.016, 0.056)],
                [(-0.0052, 0.000, 0.040), (0.0052, 0.000, 0.040), (0.0052, 0.000, 0.049), (-0.0052, 0.000, 0.049)],
                [(-0.0052, -0.013, 0.047), (0.0052, -0.013, 0.047), (0.0052, -0.013, 0.053), (-0.0052, -0.013, 0.053)]], glow)
    frame.box((-0.0235, 0.034, 0.030), (0.005, 0.010, 0.050), dark, 0.0015)
    frame.box((-0.0235, 0.036, -0.030), (0.006, 0.009, 0.024), dark, 0.0015, (-10, 0, 0))
    frame.build()


# ---------------------------------------------------------------- Rooftop props

def aircon():
    p = Part("AirCon")
    p.box((0, 0.76, 0), (1.7, 1.2, 1.5), "Prop", 0.06)
    for x in (-0.7, 0.7):
        p.box((x, 0.08, 0), (0.18, 0.16, 1.5), "Slab")
    for i in range(7):
        p.box((0, 0.38 + i * 0.125, 0.755), (1.36, 0.05, 0.05), "Slab", turn=(30, 0, 0))
    p.tube([((0, 1.34, 0), 0.62), ((0, 1.47, 0), 0.62)], "Slab", 16)
    p.tube([((0, 1.46, 0), 0.55), ((0, 1.475, 0), 0.55)], "GunDark", 16)
    for i in range(4):
        p.box((0, 1.485, 0), (1.04, 0.025, 0.13), "Wall", turn=(0, i * 45, 0))
    p.tube([((0, 1.47, 0), 0.13), ((0, 1.52, 0), 0.1)], "Slab", 8)
    p.box((0.62, 1.16, 0.77), (0.22, 0.05, 0.03), "Trim")
    p.tube([((-0.85, 0.35, -0.3), 0.06), ((-1.05, 0.35, -0.3), 0.06), ((-1.1, 0.28, -0.3), 0.06), ((-1.1, 0.0, -0.3), 0.06)], "Slab", 6)
    p.build()


def water_tank():
    p = Part("WaterTank")
    legs = [(x, z) for x in (-0.95, 0.95) for z in (-0.95, 0.95)]
    for x, z in legs:
        p.tube([((x * 1.12, 0, z * 1.12), 0.09), ((x * 0.95, 2.2, z * 0.95), 0.08)], "Slab", 6)
        p.box((x * 1.12, 0.05, z * 1.12), (0.36, 0.1, 0.36), "Slab")
    for (ax, az), (bx, bz) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
        p.tube([((ax * 1.03, 0.45, az * 1.03), 0.04), ((bx * 0.93, 1.95, bz * 0.93), 0.04)], "Slab", 5)
        p.tube([((bx * 1.03, 0.45, bz * 1.03), 0.04), ((ax * 0.93, 1.95, az * 0.93), 0.04)], "Slab", 5)
    p.box((0, 2.25, 0), (2.6, 0.16, 2.6), "Slab", 0.03)
    p.tube([((0, 2.33, 0), 1.18), ((0, 4.5, 0), 1.18)], "Prop", 14)
    for y in (2.6, 3.35, 4.1):
        p.tube([((0, y, 0), 1.22), ((0, y + 0.09, 0), 1.22)], "Slab", 14)
    p.tube([((0, 4.5, 0), 1.3), ((0, 4.58, 0), 1.3), ((0, 5.1, 0), 0.28), ((0, 5.2, 0), 0.2)], "Slab", 14)
    for x in (-0.2, 0.2):
        p.tube([((x, 0, 1.36), 0.03), ((x, 4.6, 1.36), 0.03)], "Wall", 5)
    for i in range(12):
        p.box((0, 0.3 + i * 0.36, 1.36), (0.4, 0.04, 0.04), "Wall")
    p.box((0, 3.85, 1.2), (0.9, 0.1, 0.05), "Trim")
    p.build()


def dish():
    p = Part("Dish")
    p.box((0, 0.08, 0), (1.0, 0.16, 1.0), "Slab", 0.04)
    p.tube([((0, 0.1, 0), 0.13), ((0, 1.2, 0), 0.1)], "Prop", 8)
    p.box((0, 1.28, 0.02), (0.34, 0.34, 0.3), "Slab", 0.04)
    # The bowl faces up and forward: a closed shell, out along the back and in along the front.
    axis = Vector((0, 0.5, 0.87)).normalized()
    side = Vector((1, 0, 0))
    up = axis.cross(side)
    base = Vector((0, 1.42, 0.2))
    back = [(0.0, 0.10), (0.10, 0.45), (0.27, 0.82), (0.46, 1.06)]
    front = [(0.49, 1.03), (0.31, 0.79), (0.15, 0.43), (0.06, 0.08)]
    p.loft([[base + axis * d + (side * math.cos(t) + up * math.sin(t)) * r for t in (2 * math.pi * k / 14 for k in range(14))] for d, r in back + front], "Wall")
    focus = base + axis * 0.95
    for k in range(3):
        t = 2 * math.pi * k / 3 + 0.5
        p.tube([(base + axis * 0.44 + (side * math.cos(t) + up * math.sin(t)) * 1.0, 0.022), (focus, 0.022)], "Slab", 5)
    p.tube([(focus - axis * 0.12, 0.09), (focus + axis * 0.06, 0.07)], "Slab", 8)
    p.tube([(focus + axis * 0.06, 0.04), (focus + axis * 0.1, 0.04)], "Trim", 8)
    p.build()


def antenna():
    p = Part("Antenna")
    p.box((0, 0.07, 0), (0.7, 0.14, 0.7), "Slab", 0.03)
    corners = [Vector((0.2 * math.cos(a), 0, 0.2 * math.sin(a))) for a in (math.radians(90 + 120 * k) for k in range(3))]
    for c in corners:
        p.tube([(c + Vector((0, 0.1, 0)), 0.028), (c * 0.45 + Vector((0, 3.4, 0)), 0.022)], "Prop", 5)
    for i in range(9):
        y0, y1 = 0.2 + i * 0.35, 0.2 + (i + 1) * 0.35
        k0, k1 = 1 - 0.55 * y0 / 3.4, 1 - 0.55 * y1 / 3.4
        for j in range(3):
            p.tube([(corners[j] * k0 + Vector((0, y0, 0)), 0.014), (corners[(j + 1) % 3] * k1 + Vector((0, y1, 0)), 0.014)], "Slab", 4)
    p.tube([((0, 3.3, 0), 0.05), ((0, 4.6, 0), 0.02)], "Prop", 6)
    for y, w in ((3.6, 1.5), (3.9, 1.2), (4.2, 0.9)):
        p.box((0, y, 0), (w, 0.04, 0.04), "Wall")
        for s in (-1, 1):
            p.box((s * w / 2, y, 0), (0.04, 0.3, 0.04), "Wall")
    p.tube([((0, 4.58, 0), 0.05), ((0, 4.7, 0), 0.04)], "Trim", 6)
    p.build()


def generator():
    p = Part("Generator")
    for x in (-0.8, 0.8):
        p.box((x, 0.12, 0), (0.22, 0.24, 4.5), "Slab", 0.03)
    p.box((0, 1.2, -0.35), (2.0, 1.95, 3.5), "Prop", 0.09)
    p.box((0, 0.85, 1.78), (1.7, 1.25, 0.95), "Slab", 0.07)
    for side in (-1, 1):
        for i in range(8):
            p.box((side * 1.0, 0.65 + i * 0.16, -1.1), (0.06, 0.07, 1.4), "Slab", turn=(0, 0, side * 28))
        p.box((side * 1.005, 1.3, 0.55), (0.04, 1.35, 1.1), "Wall", 0.015)
        p.box((side * 1.03, 1.3, 0.12), (0.05, 0.22, 0.05), "Slab")
    p.box((0, 1.2, 2.27), (0.9, 0.42, 0.04), "GunDark")
    for i in range(3):
        p.box((-0.25 + i * 0.25, 1.24, 2.295), (0.13, 0.09, 0.02), "Trim")
    p.tube([((0.55, 2.1, -1.4), 0.12), ((0.55, 2.75, -1.4), 0.12), ((0.55, 2.95, -1.55), 0.12), ((0.55, 3.0, -1.75), 0.12)], "Slab", 8)
    p.tube([((-0.4, 2.15, -0.6), 0.45), ((-0.4, 2.27, -0.6), 0.45)], "Slab", 12)
    p.build()


def flood_light():
    p = Part("FloodLight")
    for k in range(3):
        a = math.radians(90 + 120 * k)
        foot = Vector((0.75 * math.cos(a), 0.03, 0.75 * math.sin(a)))
        p.tube([(foot, 0.035), ((0, 1.05, 0), 0.035)], "Slab", 5)
        p.box(foot, (0.16, 0.06, 0.16), "Slab")
    p.tube([((0, 0.6, 0), 0.055), ((0, 2.0, 0), 0.05)], "Prop", 8)
    p.tube([((0, 1.9, 0), 0.035), ((0, 3.05, 0), 0.03)], "Wall", 8)
    p.box((0, 3.05, 0), (1.5, 0.07, 0.07), "Slab")
    for x in (-0.45, 0.45):
        p.box((x, 3.25, 0.06), (0.72, 0.46, 0.24), "Slab", 0.04, (14, 0, 0))
        p.box((x, 3.215, 0.185), (0.6, 0.34, 0.03), "Glow", 0, (14, 0, 0))
    p.build()


def speaker():
    p = Part("Speaker")
    p.box((0, 1.78, 0), (2.2, 3.56, 1.9), "Slab", 0.07)
    p.box((0, 1.78, 0.94), (1.98, 3.32, 0.06), "GunDark")
    for y, r in ((1.02, 0.78), (2.55, 0.5)):
        p.tube([((0, y, 0.95), r), ((0, y, 1.05), r), ((0, y, 1.05), r * 0.86), ((0, y, 0.99), r * 0.4), ((0, y, 0.99), r * 0.36), ((0, y, 1.06), r * 0.16)], "Prop", 18)
    p.box((0, 3.24, 0.98), (1.5, 0.26, 0.05), "Prop", 0.02)
    p.box((0, 0.13, 0.98), (1.7, 0.05, 0.03), "Trim")
    p.build()


# ---------------------------------------------------------------- Clouds

def cloud(seed):
    """Overlapping lumps fused into one low-poly skin, with a flat underside."""
    rng = random.Random(seed)
    bm = bmesh.new()
    count = 6 + seed
    for i in range(count):
        t = i / (count - 1) * 2 - 1
        radius = (1 - 0.55 * abs(t)) * rng.uniform(5.2, 7.4)
        center = Vector((t * 17, rng.uniform(-3.2, 3.2), radius * 0.42))
        matrix = Matrix.Translation(center) @ Matrix.Diagonal((1.25, 1.05, 0.86, 1))
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=radius, matrix=matrix)
    mesh = bpy.data.meshes.new("Cloud")
    bm.to_mesh(mesh)
    bm.free()
    item = bpy.data.objects.new("Cloud", mesh)
    bpy.context.collection.objects.link(item)
    bpy.context.view_layer.objects.active = item
    remesh = item.modifiers.new("Fuse", "REMESH")
    remesh.mode, remesh.voxel_size = "VOXEL", 0.7
    decimate = item.modifiers.new("Simplify", "DECIMATE")
    decimate.ratio = 0.05
    evaluated = item.evaluated_get(bpy.context.evaluated_depsgraph_get())
    result = bpy.data.meshes.new_from_object(evaluated)
    item.modifiers.clear()
    item.data = result
    for vertex in result.vertices:
        vertex.co.z = max(vertex.co.z, -1.4 + vertex.co.z * 0.12)
    for polygon in result.polygons:
        polygon.use_smooth = False
    result.materials.clear()
    result.materials.append(material_named("Cloud"))


# ---------------------------------------------------------------- Export

def export(name, make):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make()
    bpy.context.view_layer.update()
    triangles = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUTPUT, name + ".fbx"), object_types={"MESH", "EMPTY"}, axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", bake_anim=False, add_leaf_bones=False)
    print(f"MODEL {name}: {triangles} triangles")
    if PREVIEW:
        render(name)


def render(name):
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    points = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    low = Vector(min(p[i] for p in points) for i in range(3))
    high = Vector(max(p[i] for p in points) for i in range(3))
    center, size = (low + high) / 2, (high - low).length
    scene = bpy.context.scene
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(camera)
    direction = Vector((0.75, -1.0, 0.35)).normalized()
    camera.location = center + direction * size * 3
    camera.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    camera.data.type, camera.data.ortho_scale, camera.data.clip_end = "ORTHO", size * 1.02, size * 10
    camera.data.clip_start = size * 0.01
    scene.camera = camera
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light, scene.display.shading.color_type = "STUDIO", "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.render.resolution_x = scene.render.resolution_y = 600
    scene.render.filepath = os.path.join(PREVIEW, name + ".png")
    bpy.ops.render.render(write_still=True)


os.makedirs(OUTPUT, exist_ok=True)
for model, make in {
    "Pistol": pistol, "AirCon": aircon, "WaterTank": water_tank, "Dish": dish, "Antenna": antenna,
    "Generator": generator, "FloodLight": flood_light, "Speaker": speaker,
    "Cloud1": lambda: cloud(1), "Cloud2": lambda: cloud(2), "Cloud3": lambda: cloud(3),
}.items():
    export(model, make)
