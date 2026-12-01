"""Build ArcticFabricatorTerminal.fbx and tools/arctic_fabricator.blend in Blender 5.3.

Creates an automated Sci-Fi Polar Industrial 3D Fabricator & Supply Terminal
(Width=2.40m, Height=2.30m, Depth~1.00m, Front=-Y) with separate Chassis &
Glass door meshes plus PreviewAnchor and LaserEmitterTip empties.
"""

from __future__ import annotations

import math
from pathlib import Path
import sys

import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

LIB_DIR = r"C:\Users\lamgi\.gemini\config\plugins\blender-3d\lib"
if LIB_DIR not in sys.path:
    sys.path.insert(0, LIB_DIR)

import blender_kit as kit  # noqa: E402

PROJECT_ROOT = Path(r"C:\UnityFile\CleanSnow")
BLEND_OUT = PROJECT_ROOT / "tools" / "arctic_fabricator.blend"
FBX_OUT = PROJECT_ROOT / "Assets" / "Models" / "Props" / "ArcticFabricatorTerminal.fbx"
PREVIEW_OUT = PROJECT_ROOT / "Temp" / "preview_fabricator_4view.png"


def make_beveled_box(
    name: str,
    size: tuple[float, float, float],
    center: tuple[float, float, float],
    mat: bpy.types.Material,
    bevel: float = 0.015,
    bevel_segs: int = 2,
    rot_euler: tuple[float, float, float] = (0.0, 0.0, 0.0),
    taper_top_xy: tuple[float, float] = (1.0, 1.0),
) -> bpy.types.Object:
    """Create a chamfered/beveled box via bmesh with optional top taper."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    tx, ty = taper_top_xy
    for v in bm.verts:
        scale_x = sx * (tx if v.co.z > 0 else 1.0)
        scale_y = sy * (ty if v.co.z > 0 else 1.0)
        v.co.x *= scale_x
        v.co.y *= scale_y
        v.co.z *= sz

    bm.normal_update()
    if bevel > 0.0005:
        bmesh.ops.bevel(
            bm,
            geom=list(bm.edges),
            offset=bevel,
            offset_type="OFFSET",
            segments=bevel_segs,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(center)
    obj.rotation_euler = Euler(rot_euler, "XYZ")
    kit.assign_material(obj, mat)
    return obj


def make_beveled_cylinder(
    name: str,
    radius1: float,
    radius2: float,
    depth: float,
    center: tuple[float, float, float],
    mat: bpy.types.Material,
    segments: int = 28,
    bevel: float = 0.008,
    rot_euler: tuple[float, float, float] = (0.0, 0.0, 0.0),
) -> bpy.types.Object:
    """Create a tapered cylinder with beveled caps."""
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segments,
        radius1=radius1,
        radius2=radius2,
        depth=depth,
    )
    bm.normal_update()
    if bevel > 0.0005:
        cap_edges = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > 0.5]
        if cap_edges:
            bmesh.ops.bevel(
                bm,
                geom=cap_edges,
                offset=bevel,
                offset_type="OFFSET",
                segments=2,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(center)
    obj.rotation_euler = Euler(rot_euler, "XYZ")
    kit.assign_material(obj, mat)
    return obj


def make_hollow_ring(
    name: str,
    outer_r: float,
    inner_r: float,
    height: float,
    center: tuple[float, float, float],
    mat: bpy.types.Material,
    segments: int = 36,
    rot_euler: tuple[float, float, float] = (0.0, 0.0, 0.0),
) -> bpy.types.Object:
    """Create a solid rectangular-profile torus/collar ring."""
    bm = bmesh.new()
    top_out, top_in, bot_out, bot_in = [], [], [], []
    hz = height * 0.5
    for i in range(segments):
        a = (2.0 * math.pi * i) / segments
        ca, sa = math.cos(a), math.sin(a)
        top_out.append(bm.verts.new((outer_r * ca, outer_r * sa, hz)))
        top_in.append(bm.verts.new((inner_r * ca, inner_r * sa, hz)))
        bot_out.append(bm.verts.new((outer_r * ca, outer_r * sa, -hz)))
        bot_in.append(bm.verts.new((inner_r * ca, inner_r * sa, -hz)))

    for i in range(segments):
        n = (i + 1) % segments
        bm.faces.new((top_out[i], top_out[n], top_in[n], top_in[i]))
        bm.faces.new((bot_in[i], bot_in[n], bot_out[n], bot_out[i]))
        bm.faces.new((bot_out[i], bot_out[n], top_out[n], top_out[i]))
        bm.faces.new((top_in[i], top_in[n], bot_in[n], bot_in[i]))

    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(center)
    obj.rotation_euler = Euler(rot_euler, "XYZ")
    kit.assign_material(obj, mat)
    return obj


def make_bezier_cable(
    name: str,
    points: list[tuple[Vector, Vector, Vector]],
    radius: float,
    mat: bpy.types.Material,
) -> bpy.types.Object:
    """Create a smooth thick Bezier conduit cable and convert to mesh."""
    curve_data = bpy.data.curves.new(name=name + "_Curve", type="CURVE")
    curve_data.dimensions = "3D"
    curve_data.resolution_u = 16
    curve_data.bevel_depth = radius
    curve_data.bevel_resolution = 5

    spline = curve_data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for idx, (pt, h_left, h_right) in enumerate(points):
        bp = spline.bezier_points[idx]
        bp.co = pt
        bp.handle_left_type = "FREE"
        bp.handle_right_type = "FREE"
        bp.handle_left = h_left
        bp.handle_right = h_right

    obj = bpy.data.objects.new(name, curve_data)
    bpy.context.scene.collection.objects.link(obj)
    kit.assign_material(obj, mat)
    return obj


def build_terminal() -> None:
    kit.clear_scene()

    # Polar Industrial Palette
    m_dark = kit.make_material("Mat_Fab_DarkSteel", (0.078, 0.114, 0.169, 1.0), roughness=0.40, metallic=0.58)
    m_slate = kit.make_material("Mat_Fab_SlateArmor", (0.145, 0.204, 0.286, 1.0), roughness=0.44, metallic=0.42)
    m_amber = kit.make_material("Mat_Fab_AmberArmor", (0.961, 0.620, 0.043, 1.0), roughness=0.36, metallic=0.22)
    m_haz_yel = kit.make_material("Mat_Fab_HazardYellow", (0.955, 0.635, 0.060, 1.0), roughness=0.46, metallic=0.15)
    m_haz_blk = kit.make_material("Mat_Fab_HazardBlack", (0.045, 0.065, 0.095, 1.0), roughness=0.52, metallic=0.18)
    m_titan = kit.make_material("Mat_Fab_Titanium", (0.420, 0.490, 0.575, 1.0), roughness=0.28, metallic=0.86)
    m_glow_cyan = kit.make_material(
        "Mat_Fab_GlowCyan", (0.220, 0.741, 0.973, 1.0), roughness=0.20, emission=(0.220, 0.741, 0.973, 1.0), emission_strength=3.8
    )
    m_screen = kit.make_material(
        "Mat_Fab_ScreenCyan", (0.047, 0.240, 0.380, 1.0), roughness=0.16, metallic=0.10, emission=(0.180, 0.680, 0.950, 1.0), emission_strength=1.7
    )
    m_glow_amber = kit.make_material(
        "Mat_Fab_GlowAmber", (0.961, 0.620, 0.043, 1.0), roughness=0.22, emission=(0.961, 0.620, 0.043, 1.0), emission_strength=3.2
    )
    m_worklight = kit.make_material(
        "Mat_Fab_WorkLight", (0.878, 0.949, 0.996, 1.0), roughness=0.15, emission=(0.878, 0.949, 0.996, 1.0), emission_strength=4.5
    )
    m_cable = kit.make_material("Mat_Fab_RubberCable", (0.055, 0.070, 0.090, 1.0), roughness=0.82, metallic=0.05)
    m_glass = kit.make_material("Mat_Fab_Glass", (0.72, 0.90, 0.99, 1.0), roughness=0.08, metallic=0.05, alpha=0.22, specular=0.85)

    chassis_parts: list[bpy.types.Object] = []
    add = chassis_parts.append

    # =========================================================================
    # 1. HEAVY ARMORED BASE PLINTH & HAZARD STRIPES (Z = 0.00 .. 0.32)
    # =========================================================================
    add(make_beveled_box("Foot_SubBase", (2.34, 0.92, 0.06), (0.0, 0.0, 0.03), m_haz_blk, bevel=0.01))
    add(make_beveled_box("MainPlinth", (2.40, 0.96, 0.20), (0.0, 0.0, 0.16), m_dark, bevel=0.022, taper_top_xy=(0.985, 0.96)))
    add(make_beveled_box("PlinthCapPlate", (2.34, 0.90, 0.06), (0.0, -0.01, 0.29), m_slate, bevel=0.015))

    # Corner anchor shoes
    for sx in (-1.10, 1.10):
        for sy in (-0.42, 0.40):
            add(make_beveled_box(f"Shoe_{sx:.1f}_{sy:.1f}", (0.18, 0.14, 0.09), (sx, sy, 0.045), m_titan, bevel=0.01))

    # Diagonal hazard warning kickplate along front face (Y = -0.485)
    stripe_count = 15
    stripe_span = 2.08
    for i in range(stripe_count):
        t = (i + 0.5) / stripe_count - 0.5
        px = t * stripe_span
        mat_s = m_haz_yel if (i % 2 == 0) else m_haz_blk
        add(
            make_beveled_box(
                f"HazardStripe_{i}",
                (0.095, 0.028, 0.155),
                (px, -0.478, 0.155),
                mat_s,
                bevel=0.004,
                rot_euler=(0.0, math.radians(24.0), 0.0),
            )
        )

    # =========================================================================
    # 2. CHAMBER STRUCTURE, PILLARS & UPPER CANOPY (Left/Center Bay)
    #    Chamber cavity: X = -0.96 .. +0.26 (center -0.35, width 1.22)
    # =========================================================================
    # Left armored pillar (X = -1.17 .. -0.96) + chamfered dual-tone side armor trim
    add(make_beveled_box("LeftPillar", (0.24, 0.88, 1.72), (-1.08, 0.01, 1.17), m_dark, bevel=0.022))
    add(make_beveled_box("LeftAmberGuard", (0.07, 0.70, 1.38), (-1.18, 0.01, 1.17), m_amber, bevel=0.02, taper_top_xy=(0.86, 0.88)))
    add(make_beveled_box("LeftSideInset", (0.04, 0.50, 1.06), (-1.20, 0.01, 1.16), m_slate, bevel=0.012))

    # Center dividing bulkhead separating Print Bay from Terminal Console (X = +0.26 .. +0.44)
    add(make_beveled_box("CenterBulkhead", (0.18, 0.88, 1.72), (0.35, 0.01, 1.17), m_dark, bevel=0.018))
    add(make_beveled_box("CenterRibFront", (0.08, 0.12, 1.56), (0.35, -0.42, 1.17), m_amber, bevel=0.012))

    # Rear backing wall behind chamber + console (Y = +0.30 .. +0.46)
    add(make_beveled_box("RearWall", (2.34, 0.20, 1.72), (0.0, 0.36, 1.17), m_dark, bevel=0.018))

    # Horizontal Titanium thermal ribs inside rear of print chamber
    for idx in range(7):
        rz = 0.56 + idx * 0.18
        add(make_beveled_box(f"ChamberBackRib_{idx}", (1.06, 0.05, 0.055), (-0.35, 0.26, rz), m_slate, bevel=0.008))

    # Chamber floor tray & frame lip
    add(make_beveled_box("ChamberFloor", (1.24, 0.74, 0.05), (-0.35, -0.04, 0.335), m_slate, bevel=0.01))
    add(make_beveled_box("ChamberBottomFrame", (1.28, 0.10, 0.07), (-0.35, -0.39, 0.345), m_titan, bevel=0.01))
    add(make_beveled_box("ChamberTopFrame", (1.28, 0.10, 0.07), (-0.35, -0.39, 1.92), m_titan, bevel=0.01))

    # Inner vertical cyan calibration strips inside chamber
    for lx in (-0.93, 0.23):
        add(make_beveled_box(f"ChamberLEDStrip_{lx:.2f}", (0.035, 0.04, 1.44), (lx, -0.30, 1.13), m_glow_cyan, bevel=0.005))

    # Door hinge tabs on left frame + industrial door latch handle on right
    for hz in (0.64, 1.62):
        add(make_beveled_cylinder(f"DoorHinge_{hz:.2f}", 0.025, 0.025, 0.12, (-0.96, -0.41, hz), m_titan, bevel=0.004))
    add(make_beveled_box("DoorHandleBar", (0.035, 0.055, 0.32), (0.21, -0.425, 1.12), m_titan, bevel=0.008))
    add(make_beveled_box("DoorHandleGrip", (0.042, 0.035, 0.18), (0.21, -0.445, 1.12), m_amber, bevel=0.008))

    # =========================================================================
    # 3. TITANIUM PRINT PLATTER & OVERHEAD LASER GANTRY
    # =========================================================================
    add(make_beveled_cylinder("PlatterBase", 0.45, 0.43, 0.06, (-0.35, -0.02, 0.385), m_dark, segments=36, bevel=0.008))
    add(make_beveled_cylinder("PlatterDeck", 0.39, 0.39, 0.035, (-0.35, -0.02, 0.43), m_titan, segments=36, bevel=0.006))
    add(make_hollow_ring("PlatterCyanRing", 0.43, 0.395, 0.018, (-0.35, -0.02, 0.425), m_glow_cyan, segments=36))

    # Overhead gantry twin rails & moving print carriage
    for gy in (-0.18, 0.14):
        add(make_beveled_cylinder(f"GantryRail_{gy:.2f}", 0.024, 0.024, 1.18, (-0.35, gy, 1.88), m_titan, segments=16, rot_euler=(0.0, math.pi * 0.5, 0.0)))
    add(make_beveled_box("GantryCarriage", (0.34, 0.42, 0.10), (-0.35, -0.02, 1.86), m_dark, bevel=0.015))
    add(make_beveled_box("GantryAmberTrim", (0.36, 0.14, 0.05), (-0.35, -0.02, 1.87), m_amber, bevel=0.01))
    add(make_beveled_cylinder("LaserCollar", 0.10, 0.08, 0.10, (-0.35, -0.02, 1.77), m_titan, segments=12, bevel=0.008))
    add(make_beveled_cylinder("LaserNozzle", 0.032, 0.068, 0.10, (-0.35, -0.02, 1.68), m_slate, segments=10, bevel=0.005))
    add(make_beveled_cylinder("LaserEmitterLens", 0.026, 0.028, 0.022, (-0.35, -0.02, 1.635), m_glow_cyan, segments=16, bevel=0.003))

    # =========================================================================
    # 4. RIGHT-SIDE 35-DEG ANGLED CONSOLE, KEYPAD, CARD SLOT & POWER SWITCH
    #    Console bay: X = +0.44 .. +1.18 (center +0.81)
    # =========================================================================
    add(make_beveled_box("RightLowerCabinet", (0.76, 0.86, 0.64), (0.81, 0.01, 0.62), m_slate, bevel=0.022))
    add(make_beveled_box("RightCabinetDoor", (0.60, 0.04, 0.46), (0.81, -0.415, 0.61), m_dark, bevel=0.01))
    add(make_beveled_box("RightAmberSideArmor", (0.07, 0.70, 1.38), (1.18, 0.01, 1.17), m_amber, bevel=0.02, taper_top_xy=(0.86, 0.88)))
    add(make_beveled_box("RightSideInset", (0.04, 0.50, 1.06), (1.20, 0.01, 1.16), m_slate, bevel=0.012))

    # Angled Keypad Deck (+20 deg around X so +Z top face tilts toward player at -Y)
    keypad_tilt = math.radians(20.0)
    add(make_beveled_box("KeypadDeck", (0.72, 0.38, 0.10), (0.80, -0.26, 0.98), m_dark, bevel=0.016, rot_euler=(keypad_tilt, 0.0, 0.0)))

    # 3x4 Mechanical Beveled Keys
    deck_mat = Matrix.Translation(Vector((0.80, -0.26, 0.98))) @ Euler((keypad_tilt, 0.0, 0.0), "XYZ").to_matrix().to_4x4()
    for row in range(3):
        for col in range(4):
            kx = -0.22 + col * 0.082
            ky = -0.09 + row * 0.072
            p = deck_mat @ Vector((kx, ky, 0.056))
            add(make_beveled_box(f"Key_{row}_{col}", (0.058, 0.048, 0.022), (p.x, p.y, p.z), m_titan, bevel=0.005, rot_euler=(keypad_tilt, 0.0, 0.0)))

    # Wide Amber ENTER Bar
    p_ent = deck_mat @ Vector((-0.09, -0.155, 0.056))
    add(make_beveled_box("KeyEnterAmber", (0.24, 0.046, 0.024), (p_ent.x, p_ent.y, p_ent.z), m_amber, bevel=0.005, rot_euler=(keypad_tilt, 0.0, 0.0)))

    # Card / Credit Reader Slot + Toggle Switch on Right Side of Deck
    p_slot = deck_mat @ Vector((0.20, -0.06, 0.058))
    add(make_beveled_box("CardSlotFrame", (0.14, 0.18, 0.032), (p_slot.x, p_slot.y, p_slot.z), m_slate, bevel=0.006, rot_euler=(keypad_tilt, 0.0, 0.0)))
    p_glow = deck_mat @ Vector((0.20, -0.06, 0.072))
    add(make_beveled_box("CardSlotGlow", (0.022, 0.12, 0.014), (p_glow.x, p_glow.y, p_glow.z), m_glow_amber, bevel=0.002, rot_euler=(keypad_tilt, 0.0, 0.0)))

    p_sw = deck_mat @ Vector((0.22, 0.11, 0.06))
    add(make_beveled_box("PowerSwitchBase", (0.07, 0.07, 0.028), (p_sw.x, p_sw.y, p_sw.z), m_titan, bevel=0.004, rot_euler=(keypad_tilt, 0.0, 0.0)))
    p_swl = deck_mat @ Vector((0.22, 0.11, 0.085))
    add(make_beveled_cylinder("PowerSwitchLever", 0.010, 0.014, 0.045, (p_swl.x, p_swl.y, p_swl.z), m_amber, bevel=0.002, rot_euler=(keypad_tilt + 0.35, 0.0, 0.0)))

    # -26 deg Tilted Screen Housing (-Y front face angled UP toward standing player's eyes)
    scr_tilt = math.radians(-26.0)
    scr_center = Vector((0.80, -0.14, 1.44))
    add(make_beveled_box("ConsoleBackPod", (0.72, 0.44, 0.56), (0.80, 0.10, 1.46), m_dark, bevel=0.022))
    add(make_beveled_box("ScreenBezel", (0.68, 0.14, 0.50), (scr_center.x, scr_center.y, scr_center.z), m_slate, bevel=0.018, rot_euler=(scr_tilt, 0.0, 0.0)))

    scr_mat = Matrix.Translation(scr_center) @ Euler((scr_tilt, 0.0, 0.0), "XYZ").to_matrix().to_4x4()
    p_face = scr_mat @ Vector((0.0, -0.068, 0.0))
    add(make_beveled_box("ScreenDisplay", (0.56, 0.018, 0.38), (p_face.x, p_face.y, p_face.z), m_screen, bevel=0.004, rot_euler=(scr_tilt, 0.0, 0.0)))
    p_hdr = scr_mat @ Vector((0.0, -0.078, 0.145))
    add(make_beveled_box("ScreenHeaderGlow", (0.50, 0.010, 0.026), (p_hdr.x, p_hdr.y, p_hdr.z), m_glow_cyan, bevel=0.002, rot_euler=(scr_tilt, 0.0, 0.0)))
    p_visor = scr_mat @ Vector((0.0, -0.125, 0.255))
    add(make_beveled_box("ScreenVisor", (0.68, 0.12, 0.032), (p_visor.x, p_visor.y, p_visor.z), m_amber, bevel=0.006, rot_euler=(math.radians(10.0), 0.0, 0.0)))

    # Status LEDs beside console
    add(make_beveled_box("ConsoleLED_Cyan", (0.04, 0.02, 0.09), (0.48, -0.34, 1.82), m_glow_cyan, bevel=0.003))
    add(make_beveled_box("ConsoleLED_Amber", (0.04, 0.02, 0.09), (0.48, -0.34, 1.70), m_glow_amber, bevel=0.003))

    # =========================================================================
    # 5. TOP ARMORED CANOPY, WORK-LIGHT BROW, COOLING LOUVERS & POWER CABLES
    # =========================================================================
    add(make_beveled_box("UpperCanopy", (2.40, 1.00, 0.28), (0.0, -0.03, 2.15), m_dark, bevel=0.030, taper_top_xy=(0.94, 0.90)))
    add(make_beveled_box("CanopyAmberBand", (2.42, 0.24, 0.085), (0.0, -0.43, 2.12), m_amber, bevel=0.015))
    add(make_beveled_box("WorkLightBar", (1.84, 0.06, 0.032), (0.0, -0.48, 2.02), m_worklight, bevel=0.006))

    # Roof Cooling Louvers (left & right vent banks)
    for bank_x in (-0.56, 0.56):
        add(make_beveled_box(f"VentHousing_{bank_x:.2f}", (0.76, 0.52, 0.055), (bank_x, 0.04, 2.295), m_slate, bevel=0.012))
        for j in range(5):
            vy = -0.14 + j * 0.088
            add(
                make_beveled_box(
                    f"Louver_{bank_x:.2f}_{j}",
                    (0.64, 0.048, 0.024),
                    (bank_x, vy, 2.322),
                    m_titan,
                    bevel=0.004,
                    rot_euler=(math.radians(-22.0), 0.0, 0.0),
                )
            )

    # Rear Junction Manifold + 2 Curved Heavy Power Cables
    add(make_beveled_box("RearManifold", (0.78, 0.14, 0.42), (-0.10, 0.47, 1.56), m_slate, bevel=0.018))
    for cx in (-0.30, 0.10):
        add(make_beveled_cylinder(f"RearUpperCollar_{cx:.2f}", 0.075, 0.068, 0.10, (cx, 0.52, 1.48), m_titan, rot_euler=(math.pi * 0.5, 0.0, 0.0)))
        add(make_beveled_cylinder(f"RearLowerCollar_{cx:.2f}", 0.075, 0.085, 0.10, (cx * 1.15, 0.50, 0.14), m_titan))

        cable = make_bezier_cable(
            f"PowerCable_{cx:.2f}",
            [
                (Vector((cx, 0.50, 1.48)), Vector((cx, 0.46, 1.48)), Vector((cx, 0.66, 1.45))),
                (Vector((cx * 1.08, 0.66, 0.85)), Vector((cx * 1.05, 0.68, 1.15)), Vector((cx * 1.12, 0.64, 0.52))),
                (Vector((cx * 1.15, 0.50, 0.14)), Vector((cx * 1.15, 0.60, 0.28)), Vector((cx * 1.15, 0.44, 0.08))),
            ],
            radius=0.042,
            mat=m_cable,
        )
        add(cable)

    # Join Chassis cleanly keeping exact world origin (Z=0, Front=-Y)
    chassis = kit.join_and_finalize(
        chassis_parts,
        name="FabricatorChassis",
        origin="KEEP",
        smooth=True,
        auto_angle_deg=35.0,
    )
    kit.apply_all_transforms(chassis)

    # =========================================================================
    # 6. SEPARATE GLASS CHAMBER DOOR & EMPTIES (PreviewAnchor, LaserEmitterTip)
    # =========================================================================
    glass = make_beveled_box(
        "FabricatorGlass",
        (1.16, 0.024, 1.50),
        (-0.35, -0.38, 1.13),
        m_glass,
        bevel=0.008,
        bevel_segs=2,
    )
    kit.set_smooth(glass, smooth=True, auto_angle_deg=35.0)
    kit.apply_all_transforms(glass)

    # Anchors inside chamber (in Blender coordinates before FBX_UNITY rotation)
    preview_anchor = bpy.data.objects.new("PreviewAnchor", None)
    preview_anchor.empty_display_type = "PLAIN_AXES"
    preview_anchor.empty_display_size = 0.20
    preview_anchor.location = Vector((-0.35, -0.02, 0.90))
    bpy.context.scene.collection.objects.link(preview_anchor)

    laser_tip = bpy.data.objects.new("LaserEmitterTip", None)
    laser_tip.empty_display_type = "PLAIN_AXES"
    laser_tip.empty_display_size = 0.14
    laser_tip.location = Vector((-0.35, -0.02, 1.63))
    bpy.context.scene.collection.objects.link(laser_tip)

    # Diagnostics & Bounds Check
    summary = kit.get_scene_summary([chassis, glass])
    print("[BuildFabricator] Scene Summary:", summary)

    # Save .blend source
    BLEND_OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_OUT))
    print(f"[BuildFabricator] Saved blend: {BLEND_OUT}")

    # Render 4-angle studio preview
    PREVIEW_OUT.parent.mkdir(parents=True, exist_ok=True)
    kit.render_preview(str(PREVIEW_OUT), objects=[chassis, glass], mode="4view", size=512, engine="BLENDER_EEVEE")
    print(f"[BuildFabricator] Rendered 4-view preview: {PREVIEW_OUT}")

    # Export clean Unity FBX (both meshes + both Empty anchors)
    FBX_OUT.parent.mkdir(parents=True, exist_ok=True)
    kit.export_model(str(FBX_OUT), preset="fbx_unity", objects=[chassis, glass, preview_anchor, laser_tip])
    print(f"[BuildFabricator] Exported Unity FBX: {FBX_OUT}")


if __name__ == "__main__":
    build_terminal()
