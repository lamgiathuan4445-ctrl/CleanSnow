import math
import os
import sys
from pathlib import Path

LIB_DIR = r"C:\Users\lamgi\.gemini\config\plugins\blender-3d\lib"
if LIB_DIR not in sys.path:
    sys.path.insert(0, LIB_DIR)

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

import blender_kit as kit

PROJECT_ROOT = Path(r"c:\UnityFile\CleanSnow")
TOOLS_DIR = PROJECT_ROOT / "Assets" / "Models" / "Tools"
ICONS_DIR = PROJECT_ROOT / "Assets" / "UI" / "Icons"
PREVIEW_DIR = PROJECT_ROOT / "Temp"
BLEND_PATH = PROJECT_ROOT / "tools" / "retro_arctic_tools.blend"


def hex_to_linear(hex_str: str, alpha: float = 1.0) -> tuple[float, float, float, float]:
    h = hex_str.lstrip("#")
    sr = int(h[0:2], 16) / 255.0
    sg = int(h[2:4], 16) / 255.0
    sb = int(h[4:6], 16) / 255.0

    def to_lin(c: float) -> float:
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(sr), to_lin(sg), to_lin(sb), alpha)


def make_hazard_preview_material(name: str) -> bpy.types.Material:
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name=name)
    if mat.node_tree is None:
        mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.58
    bsdf.inputs["Metallic"].default_value = 0.12

    tex_coord = nt.nodes.new("ShaderNodeTexCoord")
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.inputs["Rotation"].default_value = (0.0, 0.0, math.radians(45.0))
    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type = "BANDS"
    wave.bands_direction = "X"
    wave.inputs["Scale"].default_value = 1.6
    wave.inputs["Distortion"].default_value = 0.0

    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].position = 0.0
    ramp.color_ramp.elements[0].color = hex_to_linear("#1E293B")
    ramp.color_ramp.elements[1].position = 0.5
    ramp.color_ramp.elements[1].color = hex_to_linear("#EAB308")

    nt.links.new(tex_coord.outputs["UV"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], wave.inputs["Vector"])
    nt.links.new(wave.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def create_material_library() -> dict[str, bpy.types.Material]:
    mats = {
        "yellow": kit.make_material(
            "Mat_Retro_YellowBody",
            color=hex_to_linear("#EAB308"),
            roughness=0.60,
            metallic=0.10,
            specular=0.45,
        ),
        "orange": kit.make_material(
            "Mat_Retro_OrangeAccent",
            color=hex_to_linear("#EA580C"),
            roughness=0.58,
            metallic=0.12,
            specular=0.48,
        ),
        "slate": kit.make_material(
            "Mat_Retro_DarkSlate",
            color=hex_to_linear("#1E293B"),
            roughness=0.72,
            metallic=0.08,
            specular=0.35,
        ),
        "cream": kit.make_material(
            "Mat_Retro_CreamNozzle",
            color=hex_to_linear("#F2EDE0"),
            roughness=0.62,
            metallic=0.05,
            specular=0.42,
        ),
        "titanium": kit.make_material(
            "Mat_Retro_Titanium",
            color=hex_to_linear("#64748B"),
            roughness=0.42,
            metallic=0.65,
            specular=0.65,
        ),
        "hazard": make_hazard_preview_material("Mat_Retro_HazardStripe"),
        "cyan": kit.make_material(
            "Mat_Retro_CyanLED",
            color=hex_to_linear("#06B6D4"),
            roughness=0.25,
            metallic=0.0,
            emission=hex_to_linear("#06B6D4"),
            emission_strength=2.6,
        ),
        "diegetic": kit.make_material(
            "Mat_Retro_DiegeticBar",
            color=hex_to_linear("#0F172A"),
            roughness=0.30,
            metallic=0.0,
            emission=hex_to_linear("#06B6D4"),
            emission_strength=2.2,
        ),
        "arm_parka": kit.make_material(
            "Mat_Arm_ParkaSlate",
            color=hex_to_linear("#1E293B"),
            roughness=0.76,
            metallic=0.02,
            specular=0.25,
        ),
        "arm_cuff": kit.make_material(
            "Mat_Arm_CuffOrange",
            color=hex_to_linear("#EA580C"),
            roughness=0.66,
            metallic=0.05,
            specular=0.35,
        ),
        "arm_armor": kit.make_material(
            "Mat_Arm_ArmorYellow",
            color=hex_to_linear("#EAB308"),
            roughness=0.58,
            metallic=0.14,
            specular=0.45,
        ),
        "arm_glove": kit.make_material(
            "Mat_Arm_GloveSlate",
            color=hex_to_linear("#283548"),
            roughness=0.78,
            metallic=0.02,
            specular=0.28,
        ),
        "arm_palm": kit.make_material(
            "Mat_Arm_PalmPad",
            color=hex_to_linear("#334155"),
            roughness=0.84,
            metallic=0.0,
            specular=0.22,
        ),
    }
    return mats


def link_obj(obj: bpy.types.Object) -> bpy.types.Object:
    scene = bpy.context.scene
    if obj.name not in scene.objects:
        scene.collection.objects.link(obj)
    return obj


def new_mesh_obj(name: str, bm: bmesh.types.BMesh, mat: bpy.types.Material) -> bpy.types.Object:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    link_obj(obj)
    kit.assign_material(obj, mat, replace=True)
    return obj


def add_bevel_box(
    name: str,
    size: tuple[float, float, float],
    center: tuple[float, float, float],
    mat: bpy.types.Material,
    bevel: float = 0.008,
    segments: int = 2,
    rot_deg: tuple[float, float, float] = (0.0, 0.0, 0.0),
) -> bpy.types.Object:
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0 and len(bm.edges) > 0:
        bmesh.ops.bevel(
            bm,
            geom=list(bm.edges),
            offset=min(bevel, min(size) * 0.38),
            segments=segments,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    obj = new_mesh_obj(name, bm, mat)
    obj.location = center
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    return obj


def add_cylinder(
    name: str,
    radius1: float,
    radius2: float,
    depth: float,
    segments: int,
    center: tuple[float, float, float],
    mat: bpy.types.Material,
    rot_deg: tuple[float, float, float] = (90.0, 0.0, 0.0),
    bevel_caps: float = 0.0,
    cap_ends: bool = True,
) -> bpy.types.Object:
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=cap_ends,
        cap_tris=False,
        segments=segments,
        radius1=radius1,
        radius2=radius2,
        depth=depth,
    )
    if bevel_caps > 0.0 and cap_ends:
        cap_edges = [
            e for e in bm.edges
            if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.dot(e.link_faces[1].normal)) < 0.35
        ]
        if cap_edges:
            bmesh.ops.bevel(
                bm,
                geom=cap_edges,
                offset=bevel_caps,
                segments=2,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    obj = new_mesh_obj(name, bm, mat)
    obj.location = center
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    return obj


def add_hazard_collar(
    name: str,
    r_front: float,
    r_back: float,
    length: float,
    center: tuple[float, float, float],
    mat: bpy.types.Material,
    segments: int = 24,
) -> bpy.types.Object:
    """Cylinder aligned along Y axis (-Y is front) with cylindrical UV coords for hazard stripes."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    ring_front = []
    ring_back = []
    for i in range(segments + 1):
        ang = (2.0 * math.pi * i) / segments
        ca = math.cos(ang)
        sa = math.sin(ang)
        ring_front.append(bm.verts.new((r_front * ca, -0.5 * length, r_front * sa)))
        ring_back.append(bm.verts.new((r_back * ca, 0.5 * length, r_back * sa)))

    for i in range(segments):
        f = bm.faces.new((ring_back[i], ring_back[i + 1], ring_front[i + 1], ring_front[i]))
        u0 = (i / segments) * 2.0
        u1 = ((i + 1) / segments) * 2.0
        f.loops[0][uv_layer].uv = (u0, 0.0)
        f.loops[1][uv_layer].uv = (u1, 0.0)
        f.loops[2][uv_layer].uv = (u1, 1.0)
        f.loops[3][uv_layer].uv = (u0, 1.0)

    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    obj = new_mesh_obj(name, bm, mat)
    obj.location = center
    return obj


def add_corrugated_hose(
    name: str,
    points,
    radius: float,
    rib_count: int,
    mat: bpy.types.Material,
) -> bpy.types.Object:
    """Create a chunky ribbed corrugated hose sweeping along a quadratic/cubic Bezier or polyline."""
    bm = bmesh.new()
    segs = 14
    samples = []
    n_pts = len(points)
    total_steps = max(rib_count * 3, 18)

    def eval_curve(t: float) -> Vector:
        # Catmull/piecewise linear smoothed by Bezier interpolation if 3-4 pts
        if n_pts == 3:
            p0, p1, p2 = [Vector(p) for p in points]
            u = 1.0 - t
            return u * u * p0 + 2.0 * u * t * p1 + t * t * p2
        if n_pts == 4:
            p0, p1, p2, p3 = [Vector(p) for p in points]
            u = 1.0 - t
            return (u ** 3) * p0 + 3.0 * (u ** 2) * t * p1 + 3.0 * u * (t ** 2) * p2 + (t ** 3) * p3
        scaled = t * (n_pts - 1)
        idx = min(n_pts - 2, int(scaled))
        frac = scaled - idx
        return Vector(points[idx]).lerp(Vector(points[idx + 1]), frac)

    for i in range(total_steps + 1):
        t = i / total_steps
        samples.append(eval_curve(t))

    rings = []
    prev_up = Vector((0.0, 0.0, 1.0))
    for i, pt in enumerate(samples):
        if i == 0:
            tangent = (samples[1] - samples[0]).normalized()
        elif i == len(samples) - 1:
            tangent = (samples[-1] - samples[-2]).normalized()
        else:
            tangent = (samples[i + 1] - samples[i - 1]).normalized()

        if abs(tangent.dot(prev_up)) > 0.96:
            prev_up = Vector((1.0, 0.0, 0.0))
        side = tangent.cross(prev_up).normalized()
        up = side.cross(tangent).normalized()
        prev_up = up

        t = i / total_steps
        # Alternating thick bellows ribs!
        wave = 0.5 - 0.5 * math.cos(t * rib_count * 2.0 * math.pi)
        taper = 0.88 if (i == 0 or i == total_steps) else 1.0
        r = radius * taper * (0.82 + 0.30 * wave)

        ring = []
        for s in range(segs):
            ang = (2.0 * math.pi * s) / segs
            v = pt + (side * math.cos(ang) + up * math.sin(ang)) * r
            ring.append(bm.verts.new(v))
        rings.append(ring)

    for i in range(len(rings) - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))

    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    return new_mesh_obj(name, bm, mat)


def add_uv_panel(
    name: str,
    width: float,
    height: float,
    depth: float,
    center: tuple[float, float, float],
    rot_deg: tuple[float, float, float],
    mat: bpy.types.Material,
) -> bpy.types.Object:
    """Create a planar LED display panel with exact 0..1 UVs on its top (+Z) face."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    hw, hh, hd = width * 0.5, height * 0.5, depth * 0.5
    v_bot = [
        bm.verts.new((-hw, -hh, -hd)),
        bm.verts.new((hw, -hh, -hd)),
        bm.verts.new((hw, hh, -hd)),
        bm.verts.new((-hw, hh, -hd)),
    ]
    v_top = [
        bm.verts.new((-hw, -hh, hd)),
        bm.verts.new((hw, -hh, hd)),
        bm.verts.new((hw, hh, hd)),
        bm.verts.new((-hw, hh, hd)),
    ]
    f_top = bm.faces.new((v_top[0], v_top[1], v_top[2], v_top[3]))
    # UV.x runs left-to-right (0..1) so Diegetic Bar fills cleanly left-to-right!
    uv_coords = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    for loop, uv in zip(f_top.loops, uv_coords):
        loop[uv_layer].uv = uv

    bm.faces.new((v_bot[3], v_bot[2], v_bot[1], v_bot[0]))
    for i in range(4):
        ni = (i + 1) % 4
        bm.faces.new((v_bot[i], v_bot[ni], v_top[ni], v_top[i]))

    obj = new_mesh_obj(name, bm, mat)
    obj.location = center
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    return obj


def add_diegetic_pod(
    parts: list[bpy.types.Object],
    led_name: str,
    center: tuple[float, float, float],
    rot_deg: tuple[float, float, float],
    pod_size: tuple[float, float, float],
    mats: dict[str, bpy.types.Material],
) -> bpy.types.Object:
    """Build a beveled housing pod + recessed bezel and return the separate DiegeticLED panel."""
    w, h, d = pod_size
    frame = add_bevel_box(
        f"{led_name}_Pod",
        (w, h, d),
        center,
        mats["slate"],
        bevel=0.005,
        segments=2,
        rot_deg=rot_deg,
    )
    parts.append(frame)

    # Tiny orange indicator rivet on corner of pod
    rot_m = Euler(tuple(math.radians(a) for a in rot_deg), "XYZ").to_matrix()
    rivet_off = rot_m @ Vector((-w * 0.36, -h * 0.32, d * 0.52))
    rivet = add_cylinder(
        f"{led_name}_Rivet",
        0.005,
        0.005,
        0.006,
        10,
        tuple(Vector(center) + rivet_off),
        mats["orange"],
        rot_deg=rot_deg,
    )
    parts.append(rivet)

    led_off = rot_m @ Vector((0.0, 0.0, d * 0.50 + 0.002))
    led = add_uv_panel(
        led_name,
        width=w * 0.78,
        height=h * 0.52,
        depth=0.004,
        center=tuple(Vector(center) + led_off),
        rot_deg=rot_deg,
        mat=mats["diegetic"],
    )
    kit.apply_all_transforms(led)
    return led


def add_cyan_ring(
    name: str,
    major_r: float,
    minor_r: float,
    center: tuple[float, float, float],
    mat: bpy.types.Material,
    rot_deg: tuple[float, float, float] = (90.0, 0.0, 0.0),
) -> bpy.types.Object:
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r,
        minor_radius=minor_r,
        major_segments=28,
        minor_segments=10,
        location=center,
        rotation=tuple(math.radians(a) for a in rot_deg),
    )
    obj = bpy.context.active_object
    obj.name = name
    kit.assign_material(obj, mat, replace=True)
    return obj


def bake_crevice_ao(obj: bpy.types.Object, min_ao: float = 0.44) -> None:
    """Bake fast geometric crevice/cavity AO into BYTE_COLOR attribute 'Col'."""
    if obj is None or obj.type != "MESH" or obj.data is None:
        return
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.normal_update()

    vert_ao = {}
    for v in bm.verts:
        concavity = 0.0
        count = 0
        for e in v.link_edges:
            if len(e.link_faces) == 2:
                other = e.other_vert(v)
                edge_dir = (other.co - v.co)
                if edge_dir.length > 1e-6:
                    # Positive if neighbor bends toward vertex normal => concave crevice!
                    bend = edge_dir.normalized().dot(v.normal)
                    if bend > 0.02:
                        concavity += bend
                f0, f1 = e.link_faces[0], e.link_faces[1]
                mid = 0.5 * (f0.calc_center_median() + f1.calc_center_median()) - v.co
                if mid.length > 1e-6 and mid.normalized().dot(v.normal) > 0.05:
                    ang = 1.0 - max(-1.0, min(1.0, f0.normal.dot(f1.normal)))
                    concavity += ang * 0.45
                count += 1
        avg_conc = concavity / max(1, count)
        ao = max(min_ao, min(1.0, 1.0 - avg_conc * 0.55))
        vert_ao[v.index] = ao

    bm.free()

    if "Col" in mesh.color_attributes:
        mesh.color_attributes.remove(mesh.color_attributes["Col"])
    attr = mesh.color_attributes.new(name="Col", type="BYTE_COLOR", domain="CORNER")
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            vi = mesh.loops[li].vertex_index
            val = vert_ao.get(vi, 1.0)
            attr.data[li].color = (val, val, val, 1.0)
    mesh.update()


def add_rivets(parts: list[bpy.types.Object], prefix: str, coords, mat, r=0.008, rot_deg=(0, 0, 0)):
    for i, c in enumerate(coords):
        parts.append(add_cylinder(f"{prefix}_Rivet_{i}", r, r * 0.85, 0.014, 10, c, mat, rot_deg=rot_deg))


# ==============================================================================
# 1. TOOL_SNOWSHOVEL (Thermal Chunky Shovel)
# ==============================================================================
def build_snow_shovel(mats: dict[str, bpy.types.Material]) -> list[bpy.types.Object]:
    parts: list[bpy.types.Object] = []

    # Origin (0,0,0) = D-grip bar where hand holds.
    # Cross bar inside D-grip
    parts.append(add_cylinder("D_Bar", 0.017, 0.017, 0.115, 14, (0.0, 0.0, 0.0), mats["slate"], rot_deg=(0.0, 90.0, 0.0), bevel_caps=0.003))
    parts.append(add_bevel_box("D_SideL", (0.022, 0.095, 0.026), (-0.056, -0.042, 0.0), mats["orange"], bevel=0.006))
    parts.append(add_bevel_box("D_SideR", (0.022, 0.095, 0.026), (0.056, -0.042, 0.0), mats["orange"], bevel=0.006))
    parts.append(add_bevel_box("D_Bridge", (0.132, 0.036, 0.036), (0.0, -0.088, 0.0), mats["yellow"], bevel=0.008))

    # Main chunky shaft along -Y
    parts.append(add_cylinder("Shaft", 0.022, 0.021, 0.62, 16, (0.0, -0.39, 0.0), mats["slate"], rot_deg=(90.0, 0.0, 0.0)))
    parts.append(add_cylinder("MidGripSleeve", 0.027, 0.027, 0.15, 16, (0.0, -0.40, 0.0), mats["orange"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.004))

    # Diegetic power/heat display pod mounted on upper neck facing player camera
    led_obj = add_diegetic_pod(
        parts,
        "DiegeticLED",
        center=(0.0, -0.56, 0.046),
        rot_deg=(-46.0, 0.0, 0.0),
        pod_size=(0.085, 0.056, 0.028),
        mats=mats,
    )

    # Flexible ribbed cable from mid-grip to blade heating block
    parts.append(add_corrugated_hose(
        "ThermalCable",
        [(-0.022, -0.42, 0.015), (-0.052, -0.56, 0.035), (-0.035, -0.71, 0.025)],
        radius=0.011,
        rib_count=12,
        mat=mats["slate"],
    ))

    # Heavy chunky blade collar + hazard stripe band + fasteners
    parts.append(add_bevel_box("NeckHousing", (0.115, 0.135, 0.056), (0.0, -0.68, 0.004), mats["yellow"], bevel=0.010))
    parts.append(add_hazard_collar("NeckHazard", 0.042, 0.042, 0.065, (0.0, -0.61, 0.004), mats["hazard"], segments=20))
    add_rivets(parts, "Shovel", [(-0.040, -0.68, 0.033), (0.040, -0.68, 0.033)], mats["orange"], r=0.007, rot_deg=(0, 0, 0))

    # Wide curved chunky scoop blade (built cleanly with bmesh extrusion)
    bm = bmesh.new()
    # Profile cross section from x = -0.175 .. +0.175 with upturned chunky rim edges
    xs = [-0.175, -0.165, -0.135, -0.06, 0.0, 0.06, 0.135, 0.165, 0.175]
    zs = [0.056, 0.020, 0.002, -0.005, -0.006, -0.005, 0.002, 0.020, 0.056]
    ys_back = -0.73
    ys_front = -1.07
    rows = []
    for y_val in (ys_back, -0.84, -0.96, ys_front):
        t = (ys_back - y_val) / (ys_back - ys_front)
        width_scale = 0.72 + 0.30 * math.sin(t * math.pi * 0.65)
        dip = -0.022 * math.sin(t * math.pi)
        row = []
        for x, z in zip(xs, zs):
            row.append(bm.verts.new((x * width_scale, y_val, z + dip)))
        rows.append(row)

    faces = []
    for r in range(len(rows) - 1):
        for c in range(len(xs) - 1):
            faces.append(bm.faces.new((rows[r][c], rows[r][c + 1], rows[r + 1][c + 1], rows[r + 1][c])))
    bmesh.ops.solidify(bm, geom=faces, thickness=0.022)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.005, segments=2, affect="EDGES", clamp_overlap=True)
    parts.append(new_mesh_obj("ScoopBlade", bm, mats["yellow"]))

    # Reinforced center ribs & dark slate ice-breaker cutting edge
    parts.append(add_bevel_box("RibCenter", (0.028, 0.24, 0.022), (0.0, -0.85, 0.010), mats["titanium"], bevel=0.005))
    parts.append(add_bevel_box("IceBreakerLip", (0.355, 0.044, 0.028), (0.0, -1.072, -0.006), mats["slate"], bevel=0.006))
    parts.append(add_bevel_box("BladeCyanStrip", (0.21, 0.016, 0.012), (0.0, -0.76, 0.016), mats["cyan"], bevel=0.003))

    body = kit.join_and_finalize(parts, "SnowShovelBody", origin="KEEP", smooth=True, auto_angle_deg=35)
    bake_crevice_ao(body)
    bake_crevice_ao(led_obj, min_ao=0.88)
    return [body, led_obj]


# ==============================================================================
# 2. TOOL_WIDEPUSHER (Rotary Ice-Breaker + Wide Industrial Plow, Ảnh 3 style)
# ==============================================================================
def build_wide_pusher(mats: dict[str, bpy.types.Material]) -> list[bpy.types.Object]:
    parts: list[bpy.types.Object] = []

    # Rear ergonomic grip at (0,0,0)
    parts.append(add_cylinder("RearGrip", 0.024, 0.022, 0.16, 16, (0.0, -0.03, 0.0), mats["slate"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.004))
    parts.append(add_bevel_box("PommelCap", (0.062, 0.036, 0.062), (0.0, 0.055, 0.0), mats["orange"], bevel=0.008))

    # Main heavy shaft
    parts.append(add_cylinder("MainPole", 0.022, 0.022, 0.86, 16, (0.0, -0.49, 0.0), mats["titanium"], rot_deg=(90.0, 0.0, 0.0)))
    parts.append(add_cylinder("FrontGripCollar", 0.029, 0.029, 0.16, 16, (0.0, -0.45, 0.0), mats["slate"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.004))

    # Heavy strut fork bridge + twin diagonal struts to wide plow wings
    parts.append(add_bevel_box("StrutBridge", (0.16, 0.075, 0.062), (0.0, -0.58, 0.01), mats["yellow"], bevel=0.010))
    parts.append(add_cylinder("StrutL", 0.017, 0.017, 0.42, 12, (-0.11, -0.76, -0.01), mats["orange"], rot_deg=(90.0, 0.0, -24.0)))
    parts.append(add_cylinder("StrutR", 0.017, 0.017, 0.42, 12, (0.11, -0.76, -0.01), mats["orange"], rot_deg=(90.0, 0.0, 24.0)))

    # Corrugated power hose from bridge into central rotary hub
    parts.append(add_corrugated_hose(
        "PowerConduit",
        [(-0.045, -0.32, 0.025), (-0.095, -0.56, 0.055), (-0.042, -0.84, 0.040)],
        radius=0.015,
        rib_count=16,
        mat=mats["slate"],
    ))

    # Diegetic digital screen angled right at player on the bridge
    led_obj = add_diegetic_pod(
        parts,
        "DiegeticLED",
        center=(0.0, -0.57, 0.052),
        rot_deg=(-48.0, 0.0, 0.0),
        pod_size=(0.105, 0.068, 0.028),
        mats=mats,
    )

    # Central chunky rotary disc + glowing cyan energy ring (inspired by Image 3)
    parts.append(add_cylinder("RotaryHub", 0.115, 0.125, 0.065, 24, (0.0, -0.90, 0.032), mats["slate"], rot_deg=(72.0, 0.0, 0.0), bevel_caps=0.008))
    parts.append(add_cylinder("RotaryCap", 0.065, 0.065, 0.075, 20, (0.0, -0.90, 0.038), mats["yellow"], rot_deg=(72.0, 0.0, 0.0), bevel_caps=0.006))
    parts.append(add_cyan_ring("RotaryGlowRing", 0.098, 0.011, (0.0, -0.905, 0.068), mats["cyan"], rot_deg=(18.0, 0.0, 0.0)))

    # Wide C-curve chunky industrial pusher shield (0.56m wide!)
    parts.append(add_bevel_box("PlowShieldCenter", (0.52, 0.055, 0.145), (0.0, -0.985, -0.025), mats["yellow"], bevel=0.012))
    parts.append(add_bevel_box("PlowShieldWingL", (0.085, 0.078, 0.155), (-0.275, -0.955, -0.025), mats["yellow"], bevel=0.012, rot_deg=(0, 0, -24)))
    parts.append(add_bevel_box("PlowShieldWingR", (0.085, 0.078, 0.155), (0.275, -0.955, -0.025), mats["yellow"], bevel=0.012, rot_deg=(0, 0, 24)))
    parts.append(add_bevel_box("BottomScraper", (0.56, 0.042, 0.036), (0.0, -1.005, -0.092), mats["slate"], bevel=0.006))
    parts.append(add_hazard_collar("LeftHazardCap", 0.036, 0.036, 0.090, (-0.235, -0.92, 0.020), mats["hazard"], segments=16))
    parts.append(add_hazard_collar("RightHazardCap", 0.036, 0.036, 0.090, (0.235, -0.92, 0.020), mats["hazard"], segments=16))
    add_rivets(parts, "Plow", [(-0.18, -0.95, 0.045), (0.18, -0.95, 0.045), (-0.18, -0.95, -0.05), (0.18, -0.95, -0.05)], mats["orange"], r=0.009, rot_deg=(90, 0, 0))

    body = kit.join_and_finalize(parts, "WidePusherBody", origin="KEEP", smooth=True, auto_angle_deg=35)
    bake_crevice_ao(body)
    bake_crevice_ao(led_obj, min_ao=0.88)
    return [body, led_obj]


# ==============================================================================
# 3. TOOL_SNOWBLOWER (Hero Tool — Dustronauts Image 1 Retro-Industrial Vacuum/Blower)
# ==============================================================================
def build_snow_blower(mats: dict[str, bpy.types.Material]) -> list[bpy.types.Object]:
    parts: list[bpy.types.Object] = []

    # Origin (0,0,0) = Right hand rear trigger grip center.
    parts.append(add_bevel_box("RearGrip", (0.044, 0.068, 0.115), (0.0, 0.0, -0.015), mats["slate"], bevel=0.010, rot_deg=(14.0, 0.0, 0.0)))
    parts.append(add_bevel_box("TriggerAccent", (0.022, 0.032, 0.040), (0.0, -0.038, 0.010), mats["orange"], bevel=0.005))
    parts.append(add_bevel_box("GripPommel", (0.056, 0.088, 0.030), (0.0, 0.012, -0.074), mats["orange"], bevel=0.007))

    # Main chunky mustard-yellow capsule/turbine body sitting cleanly above/ahead of grip
    parts.append(add_cylinder("MainBodyCore", 0.108, 0.122, 0.44, 24, (0.0, -0.22, 0.085), mats["yellow"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.018))
    parts.append(add_cylinder("RearMotorCap", 0.095, 0.112, 0.11, 24, (0.0, 0.045, 0.085), mats["slate"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.012))
    parts.append(add_cylinder("RearFanHub", 0.055, 0.055, 0.04, 18, (0.0, 0.105, 0.085), mats["orange"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.006))

    # Bold industrial side louvers & top orange carry rail + front left support handle
    for idx, y_off in enumerate((-0.11, -0.17, -0.23, -0.29)):
        parts.append(add_bevel_box(f"VentSlotL_{idx}", (0.024, 0.032, 0.086), (-0.115, y_off, 0.088), mats["slate"], bevel=0.004, rot_deg=(0, 0, 12)))
    parts.append(add_bevel_box("TopSpineRail", (0.068, 0.34, 0.036), (0.0, -0.20, 0.208), mats["slate"], bevel=0.008))
    parts.append(add_bevel_box("CarryHandleFront", (0.052, 0.045, 0.065), (0.0, -0.35, 0.185), mats["orange"], bevel=0.008))
    parts.append(add_bevel_box("CarryHandleRear", (0.052, 0.045, 0.065), (0.0, -0.05, 0.185), mats["orange"], bevel=0.008))

    # Left grab handle protruding where FPPViewmodelController puts leftArm (-0.14, 0.06, 0.08 -> Unity = Blender (-0.14, -0.08, 0.06))
    parts.append(add_cylinder("SideHandleArmA", 0.016, 0.016, 0.075, 12, (-0.125, -0.14, 0.055), mats["orange"], rot_deg=(0.0, 90.0, 0.0)))
    parts.append(add_cylinder("SideHandleArmB", 0.016, 0.016, 0.075, 12, (-0.125, -0.03, 0.055), mats["orange"], rot_deg=(0.0, 90.0, 0.0)))
    parts.append(add_cylinder("SideHandleGrip", 0.022, 0.022, 0.15, 14, (-0.155, -0.085, 0.055), mats["slate"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.004))

    # Orange locking clamps & titanium bolts on left flank (highly visible in FPP!)
    parts.append(add_bevel_box("SideLatch", (0.032, 0.095, 0.048), (-0.112, -0.36, 0.115), mats["orange"], bevel=0.006))
    add_rivets(parts, "Blower", [(-0.118, -0.38, 0.125), (-0.118, -0.34, 0.125), (-0.115, -0.06, 0.135)], mats["titanium"], r=0.008, rot_deg=(0, 90, 0))

    # Real corrugated hose wrapping smoothly along the lower-left side from rear turbine to nozzle!
    parts.append(add_corrugated_hose(
        "MainCorrugatedHose",
        [
            (-0.045, 0.02, 0.015),
            (-0.135, -0.16, 0.005),
            (-0.142, -0.36, 0.035),
            (-0.075, -0.50, 0.080),
        ],
        radius=0.036,
        rib_count=22,
        mat=mats["slate"],
    ))

    # Neck collar with Hazard Stripes + Chunky Cream Flared Suction/Blow Nozzle (#F2EDE0)
    parts.append(add_hazard_collar("NozzleHazardBand", 0.084, 0.098, 0.095, (0.0, -0.475, 0.085), mats["hazard"], segments=26))
    parts.append(add_cylinder("NozzleCreamNeck", 0.078, 0.090, 0.12, 24, (0.0, -0.575, 0.085), mats["cream"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.006))
    parts.append(add_cylinder("NozzleCreamFlare", 0.128, 0.084, 0.15, 24, (0.0, -0.695, 0.085), mats["cream"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.010))
    parts.append(add_cyan_ring("NozzleIntakeGlow", 0.104, 0.010, (0.0, -0.769, 0.085), mats["cyan"], rot_deg=(90.0, 0.0, 0.0)))
    parts.append(add_cylinder("NozzleInnerBore", 0.082, 0.082, 0.020, 22, (0.0, -0.764, 0.085), mats["slate"], rot_deg=(90.0, 0.0, 0.0)))

    # Angled Diegetic UI Pod on upper-left cheek cleanly seated above louvers and clear of TopSpineRail!
    led_obj = add_diegetic_pod(
        parts,
        "DiegeticLED",
        center=(-0.082, -0.18, 0.168),
        rot_deg=(-36.0, 12.0, -28.0),
        pod_size=(0.098, 0.058, 0.026),
        mats=mats,
    )

    body = kit.join_and_finalize(parts, "SnowBlowerBody", origin="KEEP", smooth=True, auto_angle_deg=35)
    bake_crevice_ao(body)
    bake_crevice_ao(led_obj, min_ao=0.88)
    return [body, led_obj]


# ==============================================================================
# 4. TOOL_THERMALMELTER (Chunky Retro-Industrial Plasma/Thermal Lance)
# ==============================================================================
def build_thermal_melter(mats: dict[str, bpy.types.Material]) -> list[bpy.types.Object]:
    parts: list[bpy.types.Object] = []

    # Rear grip (0,0,0)
    parts.append(add_bevel_box("RearGrip", (0.044, 0.068, 0.115), (0.0, 0.0, -0.015), mats["slate"], bevel=0.010, rot_deg=(14.0, 0.0, 0.0)))
    parts.append(add_bevel_box("GripFloor", (0.056, 0.084, 0.028), (0.0, 0.012, -0.074), mats["orange"], bevel=0.007))

    # Main chunky yellow thermal receiver + rear tank
    parts.append(add_bevel_box("ReceiverBody", (0.145, 0.38, 0.165), (0.0, -0.18, 0.095), mats["yellow"], bevel=0.022))
    parts.append(add_cylinder("RearCoreTank", 0.062, 0.062, 0.15, 18, (0.0, 0.05, 0.10), mats["orange"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.010))
    parts.append(add_bevel_box("TopBridgeRail", (0.064, 0.34, 0.028), (0.0, -0.20, 0.188), mats["slate"], bevel=0.006))

    # Stacked orange heat-sink cooling fins along upper barrel
    for i in range(4):
        yf = -0.39 - i * 0.052
        parts.append(add_cylinder(f"CoolingFin_{i}", 0.088, 0.088, 0.020, 20, (0.0, yf, 0.095), mats["orange"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.004))
    parts.append(add_cylinder("InnerBarrel", 0.055, 0.055, 0.34, 18, (0.0, -0.52, 0.095), mats["titanium"], rot_deg=(90.0, 0.0, 0.0)))

    # Underslung corrugated fuel/thermal hose
    parts.append(add_corrugated_hose(
        "MelterConduit",
        [
            (-0.040, 0.01, 0.025),
            (-0.085, -0.22, -0.020),
            (-0.075, -0.48, 0.005),
            (0.0, -0.62, 0.055),
        ],
        radius=0.024,
        rib_count=18,
        mat=mats["slate"],
    ))

    # Front left stabilizer handle (matching leftArm frontGrip)
    parts.append(add_cylinder("ForeGrip", 0.022, 0.022, 0.13, 14, (-0.075, -0.24, -0.010), mats["slate"], rot_deg=(0.0, 0.0, 0.0), bevel_caps=0.004))

    # Hazard band + Cream ceramic heat-shield emitter + Cyan thermal glow ring
    parts.append(add_hazard_collar("EmitterHazard", 0.068, 0.076, 0.085, (0.0, -0.68, 0.095), mats["hazard"], segments=22))
    parts.append(add_cylinder("CeramicEmitter", 0.098, 0.072, 0.12, 22, (0.0, -0.77, 0.095), mats["cream"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.008))
    parts.append(add_cyan_ring("PlasmaRingOuter", 0.072, 0.013, (0.0, -0.832, 0.095), mats["cyan"], rot_deg=(90.0, 0.0, 0.0)))
    parts.append(add_cylinder("PlasmaCoreInner", 0.048, 0.032, 0.03, 18, (0.0, -0.822, 0.095), mats["cyan"], rot_deg=(90.0, 0.0, 0.0)))

    # Angled Diegetic LED gauge pod on upper-left receiver flank clear of TopBridgeRail!
    led_obj = add_diegetic_pod(
        parts,
        "DiegeticLED",
        center=(-0.068, -0.17, 0.172),
        rot_deg=(-36.0, 10.0, -24.0),
        pod_size=(0.096, 0.056, 0.026),
        mats=mats,
    )

    body = kit.join_and_finalize(parts, "ThermalMelterBody", origin="KEEP", smooth=True, auto_angle_deg=35)
    bake_crevice_ao(body)
    bake_crevice_ao(led_obj, min_ao=0.88)
    return [body, led_obj]


# ==============================================================================
# 5. FPP_WINTERARMS (Chunky Industrial Arctic Insulated Arms & Gloves)
# ==============================================================================
def build_single_arm(name: str, side_sign: float, mats: dict[str, bpy.types.Material]) -> bpy.types.Object:
    parts: list[bpy.types.Object] = []

    # Origin (0,0,0) = center of palm grip; forearm extends back toward +Y!
    # Quilted parka sleeve puffs extending along +Y
    for i, (y_pos, r_front, r_back) in enumerate([
        (0.14, 0.066, 0.074),
        (0.24, 0.074, 0.082),
        (0.35, 0.082, 0.090),
    ]):
        parts.append(add_cylinder(f"{name}_Puff_{i}", r_front, r_back, 0.105, 18, (side_sign * 0.015 * i, y_pos, -0.008 * i), mats["arm_parka"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.014))

    # Rescue orange cuff ring around wrist
    parts.append(add_cylinder(f"{name}_Cuff", 0.062, 0.066, 0.048, 18, (0.0, 0.082, 0.0), mats["arm_cuff"], rot_deg=(90.0, 0.0, 0.0), bevel_caps=0.008))

    # Yellow armor wrist/knuckle plate on outer top of glove
    parts.append(add_bevel_box(f"{name}_KnuckleArmor", (0.086, 0.068, 0.024), (0.0, 0.005, 0.038), mats["arm_armor"], bevel=0.007, rot_deg=(8.0, 0.0, 0.0)))

    # Chunky glove palm + curved fingers + distinct opposing thumb
    parts.append(add_bevel_box(f"{name}_GloveBody", (0.092, 0.110, 0.062), (0.0, 0.008, 0.005), mats["arm_glove"], bevel=0.018))
    parts.append(add_bevel_box(f"{name}_PalmPad", (0.078, 0.075, 0.016), (0.0, -0.005, -0.025), mats["arm_palm"], bevel=0.005))
    parts.append(add_bevel_box(f"{name}_Fingers", (0.088, 0.056, 0.052), (0.0, -0.062, -0.012), mats["arm_glove"], bevel=0.016, rot_deg=(28.0, 0.0, 0.0)))
    parts.append(add_bevel_box(f"{name}_Thumb", (0.036, 0.064, 0.038), (-side_sign * 0.054, -0.028, 0.006), mats["arm_glove"], bevel=0.012, rot_deg=(12.0, 0.0, -side_sign * 26.0)))

    arm = kit.join_and_finalize(parts, name, origin="KEEP", smooth=True, auto_angle_deg=38)
    bake_crevice_ao(arm, min_ao=0.55)
    return arm


def build_winter_arms(mats: dict[str, bpy.types.Material]) -> list[bpy.types.Object]:
    left = build_single_arm("LeftArm", -1.0, mats)
    right = build_single_arm("RightArm", 1.0, mats)
    return [left, right]


# ==============================================================================
# TRANSPARENT 512x512 RGBA ICON RENDERER
# ==============================================================================
def render_transparent_icon(
    output_png: Path,
    objects: list[bpy.types.Object],
    az_deg: float = 36.0,
    el_deg: float = 26.0,
    size: int = 512,
) -> None:
    output_png.parent.mkdir(parents=True, exist_ok=True)
    bmin, bmax = kit.compute_world_bounds(objects)
    center = 0.5 * (bmin + bmax)
    extents = bmax - bmin
    radius = max(0.18, 0.5 * extents.length)

    scene = bpy.context.scene
    col = bpy.data.collections.new("__ICON_STUDIO__")
    scene.collection.children.link(col)
    created_objs = []
    created_data = []

    saved_engine = scene.render.engine
    saved_rx = scene.render.resolution_x
    saved_ry = scene.render.resolution_y
    saved_trans = scene.render.film_transparent
    saved_fmt = scene.render.image_settings.file_format
    saved_cm = scene.render.image_settings.color_mode
    saved_cam = scene.camera

    try:
        light_specs = [
            ("Key", 40.0, 48.0, radius * 3.5, (1.0, 0.96, 0.90), 95.0 * (radius ** 2), radius * 1.4),
            ("Fill", -52.0, 22.0, radius * 4.0, (0.85, 0.93, 1.0), 46.0 * (radius ** 2), radius * 2.0),
            ("Rim", 155.0, 35.0, radius * 3.4, (0.95, 0.98, 1.0), 75.0 * (radius ** 2), radius * 1.1),
        ]
        for label, laz, lel, dist, color, energy, area_sz in light_specs:
            ld = bpy.data.lights.new(f"__ICON_LIGHT_{label}", type="AREA")
            ld.energy = energy
            ld.color = color
            ld.size = area_sz
            lo = bpy.data.objects.new(f"__ICON_LIGHT_{label}", ld)
            az, el = math.radians(laz), math.radians(lel)
            eye = center + Vector((dist * math.cos(el) * math.sin(az), -dist * math.cos(el) * math.cos(az), dist * math.sin(el)))
            kit._look_at(lo, eye, center)
            col.objects.link(lo)
            created_objs.append(lo)
            created_data.append((bpy.data.lights, ld))

        cd = bpy.data.cameras.new("__ICON_CAM")
        cd.lens = 50.0
        cd.clip_start = 0.01
        cd.clip_end = 100.0
        co = bpy.data.objects.new("__ICON_CAM", cd)
        az, el = math.radians(az_deg), math.radians(el_deg)
        dist = radius * 2.95
        eye = center + Vector((dist * math.cos(el) * math.sin(az), -dist * math.cos(el) * math.cos(az), dist * math.sin(el)))
        kit._look_at(co, eye, center)
        col.objects.link(co)
        created_objs.append(co)
        created_data.append((bpy.data.cameras, cd))
        scene.camera = co

        scene.render.engine = "BLENDER_EEVEE"
        scene.render.resolution_x = size
        scene.render.resolution_y = size
        scene.render.resolution_percentage = 100
        scene.render.film_transparent = True
        scene.render.image_settings.file_format = "PNG"
        scene.render.image_settings.color_mode = "RGBA"
        scene.render.filepath = str(output_png)
        kit._render_with_fallback(scene, str(output_png))
    finally:
        scene.camera = saved_cam
        scene.render.engine = saved_engine
        scene.render.resolution_x = saved_rx
        scene.render.resolution_y = saved_ry
        scene.render.film_transparent = saved_trans
        scene.render.image_settings.file_format = saved_fmt
        scene.render.image_settings.color_mode = saved_cm
        for o in created_objs:
            if o.name in bpy.data.objects:
                bpy.data.objects.remove(o, do_unlink=True)
        for pool, db in created_data:
            if db.users == 0:
                pool.remove(db)
        if col.name in bpy.data.collections:
            bpy.data.collections.remove(col)


def build_all(export_assets: bool = True, render_previews: bool = True, render_icons: bool = True):
    TOOLS_DIR.mkdir(parents=True, exist_ok=True)
    ICONS_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)

    mats = create_material_library()

    specs = [
        ("shovel", build_snow_shovel, TOOLS_DIR / "Tool_SnowShovel.fbx", PREVIEW_DIR / "preview_retro_shovel.png", ICONS_DIR / "Icon_SnowShovel.png", 38.0, 28.0),
        ("pusher", build_wide_pusher, TOOLS_DIR / "Tool_WidePusher.fbx", PREVIEW_DIR / "preview_retro_pusher.png", ICONS_DIR / "Icon_WideSnowPusher.png", 36.0, 30.0),
        ("blower", build_snow_blower, TOOLS_DIR / "Tool_SnowBlower.fbx", PREVIEW_DIR / "preview_retro_blower.png", ICONS_DIR / "Icon_SnowBlower.png", -42.0, 24.0),
        ("melter", build_thermal_melter, TOOLS_DIR / "Tool_ThermalMelter.fbx", PREVIEW_DIR / "preview_retro_melter.png", ICONS_DIR / "Icon_ThermalMelter.png", -40.0, 22.0),
        ("arms", build_winter_arms, TOOLS_DIR / "FPP_WinterArms.fbx", PREVIEW_DIR / "preview_retro_arms.png", ICONS_DIR / "Icon_WinterGlove.png", 28.0, 24.0),
    ]

    summaries = {}
    for key, builder_fn, fbx_path, preview_path, icon_path, iaz, iel in specs:
        kit.clear_scene()
        mats = create_material_library()
        objs = builder_fn(mats)
        summaries[key] = kit.get_scene_summary(objs)

        if key == "arms":
            # Keep LeftArm & RightArm separated slightly in preview/icon, zeroed on export!
            objs[0].location = (-0.16, 0.0, 0.0)
            objs[1].location = (0.16, 0.0, 0.0)
            if render_previews:
                kit.render_preview(str(preview_path), objects=objs, mode="4view", size=512)
            if render_icons:
                render_transparent_icon(icon_path, [objs[1]], az_deg=34.0, el_deg=26.0, size=512)
            objs[0].location = (0.0, 0.0, 0.0)
            objs[1].location = (0.0, 0.0, 0.0)
        else:
            if render_previews:
                kit.render_preview(str(preview_path), objects=objs, mode="4view", size=512)
            if render_icons:
                render_transparent_icon(icon_path, objs, az_deg=iaz, el_deg=iel, size=512)

        if export_assets:
            kit.export_model(str(fbx_path), preset="fbx_unity", objects=objs)

    # Save master .blend holding all 5 assets side-by-side for archival inspection
    kit.clear_scene()
    mats = create_material_library()
    all_objs = []
    offsets_x = [-1.4, -0.6, 0.3, 1.1, 1.9]
    for (key, builder_fn, *_), ox in zip(specs, offsets_x):
        built = builder_fn(mats)
        for idx, o in enumerate(built):
            o.name = f"{key}_{o.name}"
            o.location.x += ox + (0.18 * idx if key == "arms" else 0.0)
            all_objs.append(o)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))

    print("RETRO ARCTIC TOOLS SUMMARY:", summaries)


if __name__ == "__main__":
    build_all(export_assets=True, render_previews=True, render_icons=True)
