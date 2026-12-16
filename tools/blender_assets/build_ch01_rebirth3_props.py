"""Build CH01 Rebirth III Phase 1 props in Blender 4.5 LTS:
- CTCC_PROP_GateMailbox.fbx: Weathered painted iron hospital mailbox (0.26m W x 0.34m H x 0.14m D)
  mounted flush on the South (-Y in Blender / -Z in Unity) face of the East Gate Pillar at (5.36, 1.12, -20.17).
  Exported with separate parts (MailboxBody, MailboxLid, MailboxPackageVisual) so the lid swings cleanly
  outward and the damp kraft envelope + note + exterior brass gate key hide on atomic pickup.
- CTCC_PROP_MinhPhone.fbx: Authentic 2012 Vietnamese bar-style mobile phone (0.054m x 0.116m x 0.014m)
  for 3D inspection and B01 SMS/call framing.
"""

from pathlib import Path
import math
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bmesh
import bpy
from mathutils import Euler, Matrix, Vector
import common as C


def _get_doc_material(mat_key: str, tex_name: str | None = None, roughness: float = 0.88, metallic: float = 0.0, base_color=(0.64, 0.53, 0.36)):
    """Create or fetch a named Blender material slot matching Unity HospitalAuthoring PBR material remapping."""
    mat = bpy.data.materials.get(mat_key)
    if mat is not None:
        return mat
    mat = bpy.data.materials.new(mat_key)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if tex_name:
        tex_path = C.TEX_DIR / f"{tex_name}.png"
        if tex_path.exists():
            tn = nodes.new("ShaderNodeTexImage")
            tn.image = bpy.data.images.load(str(tex_path), check_existing=True)
            links.new(tn.outputs["Color"], bsdf.inputs["Base Color"])
        norm_path = C.TEX_DIR / f"{tex_name}_Normal.png"
        if norm_path.exists():
            tn_n = nodes.new("ShaderNodeTexImage")
            tn_n.image = bpy.data.images.load(str(norm_path), check_existing=True)
            tn_n.image.colorspace_settings.name = "Non-Color"
            nmap = nodes.new("ShaderNodeNormalMap")
            nmap.inputs["Strength"].default_value = 0.75
            links.new(tn_n.outputs["Color"], nmap.inputs["Color"])
            links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def _make_grid_surface(name: str, nx: int, ny: int, pos_fn, uv_fn, mat, flip_winding: bool = False):
    """Build a smoothly subdivided 3D curved surface with explicit guaranteed winding and exact planar UVs."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    grid = []
    for j in range(ny + 1):
        row = []
        for i in range(nx + 1):
            row.append(bm.verts.new(pos_fn(i / float(nx), j / float(ny))))
        grid.append(row)
    for j in range(ny):
        for i in range(nx):
            v00, v10, v11, v01 = grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]
            quad = (v00, v01, v11, v10) if flip_winding else (v00, v10, v11, v01)
            f = bm.faces.new(quad)
            f.smooth = True
            coords = ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)) if flip_winding else ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
            for loop, (ci, cj) in zip(f.loops, coords):
                loop[uv_layer].uv = uv_fn(ci / float(nx), cj / float(ny))
    mesh = bpy.data.meshes.new(name + "_mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    C.set_smooth_by_angle(obj, 55.0)
    return obj


def _make_strip(name: str, edge_a, edge_b, mat, flip_winding: bool = False):
    """Connect two equal-length 3D point loops/polylines into a thin beveled paper edge wall."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    va = [bm.verts.new(p) for p in edge_a]
    vb = [bm.verts.new(p) for p in edge_b]
    n = len(edge_a)
    for i in range(n - 1):
        quad = (va[i], vb[i], vb[i + 1], va[i + 1]) if flip_winding else (va[i], va[i + 1], vb[i + 1], vb[i])
        f = bm.faces.new(quad)
        f.smooth = True
        u0, u1 = i / max(1.0, n - 1.0), (i + 1) / max(1.0, n - 1.0)
        uvs = ((u0, 0.0), (u0, 1.0), (u1, 1.0), (u1, 0.0)) if flip_winding else ((u0, 0.0), (u1, 0.0), (u1, 1.0), (u0, 1.0))
        for loop, uv in zip(f.loops, uvs):
            loop[uv_layer].uv = uv
    mesh = bpy.data.meshes.new(name + "_mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    C.set_smooth_by_angle(obj, 50.0)
    return obj


def _triangulate_ngons(obj):
    """Triangulate any >4-gon caps so Blender FBX exports clean MikkTSpace tangents with zero warnings."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        bmesh.ops.triangulate(bm, faces=ngons)
        bm.to_mesh(obj.data)
        obj.data.update()
    bm.free()
    return obj


def _make_clasp_button(prefix: str, center_xz: tuple[float, float], base_y: float, mat_disk, mat_brass, mat_dark):
    """Authentic burgundy pressed-fiberboard archival clasp washer button + tarnished brass eyelet rivet + string spacer post."""
    cx, cz = center_xz
    parts = []
    # Narrow hidden spacer post (height 2.2mm) so cotton string physically wraps cleanly UNDERNEATH the fiberboard washer!
    post = _triangulate_ngons(C.make_cylinder(f"{prefix}Post", (cx, base_y - 0.0005, cz), (cx, base_y + 0.0023, cz), 0.0034, "Brass", segments=14))
    post.data.materials[0] = mat_brass
    parts.append(post)
    # Layered pressed-fiberboard burgundy washer disk sitting cleanly ABOVE the wrapped twine
    disk = _triangulate_ngons(C.make_cylinder(f"{prefix}Disk", (cx, base_y + 0.0021, cz), (cx, base_y + 0.0036, cz), 0.0094, "RedPaint", segments=24, bevel=0.00045))
    disk.data.materials[0] = mat_disk
    parts.append(disk)
    # Outer brass rivet eyelet ring
    eyelet = _triangulate_ngons(C.make_cylinder(f"{prefix}Eyelet", (cx, base_y + 0.0035, cz), (cx, base_y + 0.0041, cz), 0.0035, "Brass", segments=16, bevel=0.00025))
    eyelet.data.materials[0] = mat_brass
    parts.append(eyelet)
    # Recessed dark center punch of brass eyelet
    hole = _triangulate_ngons(C.make_cylinder(f"{prefix}Hole", (cx, base_y + 0.0040, cz), (cx, base_y + 0.0042, cz), 0.0016, "Black", segments=12))
    hole.data.materials[0] = mat_dark
    parts.append(hole)
    return parts


def _make_folded_packet(
    name: str,
    width: float,
    height: float,
    thickness: float,
    uv_rect: tuple[float, float, float, float],
    mat_face,
    mat_edge,
    torn_top: bool = False,
    torn_amp: float = 0.0014,
    torn_seed: float = 1.7,
    layers: int = 2,
    loc=(0.0, 0.0, 0.0),
    rot_euler=(0.0, 0.0, 0.0),
):
    """Build a realistic folded paper packet with fine hand-torn contour, curved spine, and exact planar UVs on both faces."""
    nx = 24 if torn_top else 12
    ny = 10
    u0, v0, u1, v1 = uv_rect
    half_t = thickness * 0.5

    def top_jitter(u: float) -> float:
        if not torn_top:
            return 0.0
        # Fine organic paper tear (subtle irregular wave, never cartoonish sawteeth!)
        raw = (
            0.52 * math.sin(u * 23.0 + torn_seed)
            + 0.30 * math.cos(u * 53.0 - torn_seed * 1.7)
            + 0.18 * math.sin(u * 97.0 + torn_seed * 2.9)
        )
        return raw * torn_amp

    def pt_face(u: float, v: float, side: float):
        x = (u - 0.5) * width
        z_top_off = top_jitter(u) * (v ** 3)
        z = (v - 0.5) * height + z_top_off
        # Subtle organic folded-paper softness (stays strictly inside envelope pouch!)
        pillow = math.sin(u * math.pi) * math.sin(v * math.pi) * 0.00055
        curl = ((u - 0.5) ** 2) * 0.0008
        y = side * (half_t + pillow) - curl
        return Vector((x, y, z))

    front = _make_grid_surface(
        f"{name}_Front", nx, ny,
        lambda u, v: pt_face(u, v, -1.0),
        lambda u, v: (u0 + u * (u1 - u0), v0 + v * (v1 - v0)),
        mat_face,
        flip_winding=False,
    )
    back = _make_grid_surface(
        f"{name}_Back", nx, ny,
        lambda u, v: pt_face(u, v, +1.0),
        lambda u, v: (u1 - u * (u1 - u0), v0 + v * (v1 - v0)),
        mat_face,
        flip_winding=True,
    )

    top_f = [pt_face(i / float(nx), 1.0, -1.0) for i in range(nx + 1)]
    top_b = [pt_face(i / float(nx), 1.0, +1.0) for i in range(nx + 1)]
    bot_f = [pt_face(i / float(nx), 0.0, -1.0) for i in range(nx + 1)]
    bot_b = [pt_face(i / float(nx), 0.0, +1.0) for i in range(nx + 1)]
    lft_f = [pt_face(0.0, j / float(ny), -1.0) for j in range(ny + 1)]
    lft_b = [pt_face(0.0, j / float(ny), +1.0) for j in range(ny + 1)]
    rgt_f = [pt_face(1.0, j / float(ny), -1.0) for j in range(ny + 1)]
    rgt_b = [pt_face(1.0, j / float(ny), +1.0) for j in range(ny + 1)]

    parts = [
        front,
        back,
        _make_strip(f"{name}_EdgeTop", top_f, top_b, mat_edge, flip_winding=False),
        _make_strip(f"{name}_EdgeBot", bot_f, bot_b, mat_edge, flip_winding=True),
        _make_strip(f"{name}_EdgeL", lft_f, lft_b, mat_edge, flip_winding=False),
        _make_strip(f"{name}_EdgeR", rgt_f, rgt_b, mat_edge, flip_winding=True),
    ]

    rot_m = Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    trans_m = Matrix.Translation(Vector(loc)) @ rot_m
    for o in parts:
        o.data.transform(trans_m)
        o.data.update()
    return parts


def _build_hero_wingc_key_assembly(loc=(0.0, 0.0, 0.0), rot_euler=(0.0, 0.0, 0.0), tag_swing_deg: float = -12.0, flat_for_pouch: bool = False):
    """High-craft sculpted oxidized antique iron Wing-C mortise key + helical split steel keyring
    + twisted hemp twine knot + curved clipped-corner manila archival tag with brass grommet & planar front/back UVs!
    Returns dict {'metal': [...], 'tag': [...]} transformed to (loc, rot_euler)."""
    mat_iron = _get_doc_material("EnvIronKey", None, roughness=0.46, metallic=0.86, base_color=(0.14, 0.145, 0.155))
    mat_steel = C.get_material("Steel")
    mat_brass = _get_doc_material("EnvBrassHardware", None, roughness=0.38, metallic=0.88, base_color=(0.56, 0.41, 0.17))
    mat_twine = _get_doc_material("EnvClaspTwine", None, roughness=0.92, metallic=0.0, base_color=(0.74, 0.67, 0.52))
    mat_tag_f = _get_doc_material("EnvDocKeyCTagFront", "Doc_KeyCTag", roughness=0.86, metallic=0.0, base_color=(0.82, 0.74, 0.56))
    mat_tag_b = _get_doc_material("EnvDocKeyCTagBack", "Doc_KeyCTag_Back", roughness=0.86, metallic=0.0, base_color=(0.80, 0.72, 0.54))
    mat_tag_edge = _get_doc_material("EnvKraftInterior", None, roughness=0.94, metallic=0.0, base_color=(0.56, 0.48, 0.34))

    metal_parts = []
    tag_parts = []

    # 1. TRUE HOLLOW ORNATE KEY BOW (swept oval ring with real open hole + shoulder bolster)
    bow_pts = []
    for k in range(24):
        a = k * math.tau / 24.0
        rx = 0.0145 * (1.0 + 0.08 * math.cos(2.0 * a))
        rz = 0.0124
        bow_pts.append((math.cos(a) * rx, 0.0, 0.032 + math.sin(a) * rz))
    bow = C.make_pipe("WingCBowRing", bow_pts, 0.0020, "MetalOld", bevel_res=4, cyclic=True)
    bow.data.materials[0] = mat_iron
    metal_parts.append(bow)
    bolster = C.make_box("WingCBowShoulder", (0.0, 0.0, 0.0188), (0.0102, 0.0038, 0.0054), "MetalOld", bevel=0.0010)
    bolster.data.materials[0] = mat_iron
    metal_parts.append(bolster)

    # 2. LATHE-TURNED COLLAR & BARREL SHAFT (realistic 5.6-8.0mm vintage iron door key thickness)
    shaft_profile = [
        (0.0, -0.046),
        (0.0022, -0.0455),
        (0.0028, -0.0435),
        (0.0028, 0.008),
        (0.0037, 0.010),
        (0.0040, 0.012),
        (0.0035, 0.014),
        (0.0041, 0.016),
        (0.0032, 0.0185),
        (0.0, 0.019),
    ]
    shaft = C.make_lathe("WingCBarrelShaft", shaft_profile, (0.0, 0.0, 0.0), "MetalOld", segments=18)
    shaft.data.materials[0] = mat_iron
    metal_parts.append(shaft)

    # 3. STEPPED MULTI-WARD MORTISE BIT (authentic vintage iron door key teeth & notches!)
    bit_specs = [
        ("WingCBitSpine", (0.0068, 0.0, -0.0345), (0.0095, 0.0030, 0.0185)),
        ("WingCBitToothLow", (0.0142, 0.0, -0.0405), (0.0095, 0.0028, 0.0062)),
        ("WingCBitToothMid", (0.0126, 0.0, -0.0332), (0.0065, 0.0028, 0.0040)),
        ("WingCBitToothHigh", (0.0150, 0.0, -0.0272), (0.0108, 0.0028, 0.0052)),
        ("WingCBitStopLug", (0.0056, 0.0, -0.0185), (0.0058, 0.0032, 0.0034)),
    ]
    for bname, bloc, bsize in bit_specs:
        bobj = C.make_box(bname, bloc, bsize, "MetalOld", bevel=0.0004)
        bobj.data.materials[0] = mat_iron
        metal_parts.append(bobj)

    # 4. HELICAL 1.4-TURN SPLIT STEEL KEYRING (passing cleanly through top of hollow key bow!)
    ring_pts = []
    ring_cx, ring_cz = 0.0, 0.0525
    for k in range(34):
        t = k / 33.0
        a = t * math.tau * 1.38 - 0.5
        ry = (t - 0.5) * 0.0022
        ring_pts.append((ring_cx + math.cos(a) * 0.0112, ry, ring_cz + math.sin(a) * 0.0112))
    sring = C.make_pipe("WingCSplitRing", ring_pts, 0.00105, "Steel", bevel_res=3, cyclic=False)
    sring.data.materials[0] = mat_steel
    metal_parts.append(sring)

    # 5. CURVED CLIPPED-CORNER MANILA KEY TAG (0.058m W x 0.035m H x 0.0012m) with 3D BRASS GROMMET & PLANAR FRONT/BACK UVs!
    # Positioned clearly to the right of the key bow so the bow NEVER occludes the handwritten text!
    tw, th, tt = 0.058, 0.035, 0.0012
    if flat_for_pouch:
        tag_origin = Vector((0.044, -0.0022, 0.016))
        tag_rot = Euler((0.0, math.radians(-16.0), 0.0), "XYZ").to_matrix().to_4x4()
    else:
        tag_origin = Vector((0.049, 0.0022, 0.015))
        tag_rot = Euler((math.radians(3.0), math.radians(tag_swing_deg), math.radians(-6.0)), "XYZ").to_matrix().to_4x4()

    def tag_pt(u: float, v: float, side: float):
        x = (u - 0.5) * tw
        clip_t = max(0.0, (0.14 - u) / 0.14)
        half_h_local = (th * 0.5) * (1.0 - clip_t * 0.34)
        z = (v * 2.0 - 1.0) * half_h_local
        bend = 0.0 if flat_for_pouch else (math.sin(u * math.pi) * 0.0012 + ((v - 0.5) ** 2) * 0.0008)
        y = side * (tt * 0.5) + bend
        return (Matrix.Translation(tag_origin) @ tag_rot) @ Vector((x, y, z))

    nx_t, ny_t = 10, 6
    t_front = _make_grid_surface(
        "WingCTag_Front", nx_t, ny_t,
        lambda u, v: tag_pt(u, v, -1.0),
        lambda u, v: (u, v),
        mat_tag_f,
        flip_winding=False,
    )
    t_back = _make_grid_surface(
        "WingCTag_Back", nx_t, ny_t,
        lambda u, v: tag_pt(u, v, +1.0),
        lambda u, v: (1.0 - u, v),
        mat_tag_b,
        flip_winding=True,
    )
    # Tag perimeter edges
    tf_top = [tag_pt(i / float(nx_t), 1.0, -1.0) for i in range(nx_t + 1)]
    tb_top = [tag_pt(i / float(nx_t), 1.0, +1.0) for i in range(nx_t + 1)]
    tf_bot = [tag_pt(i / float(nx_t), 0.0, -1.0) for i in range(nx_t + 1)]
    tb_bot = [tag_pt(i / float(nx_t), 0.0, +1.0) for i in range(nx_t + 1)]
    tf_l = [tag_pt(0.0, j / float(ny_t), -1.0) for j in range(ny_t + 1)]
    tb_l = [tag_pt(0.0, j / float(ny_t), +1.0) for j in range(ny_t + 1)]
    tf_r = [tag_pt(1.0, j / float(ny_t), -1.0) for j in range(ny_t + 1)]
    tb_r = [tag_pt(1.0, j / float(ny_t), +1.0) for j in range(ny_t + 1)]
    tag_parts.extend([
        t_front,
        t_back,
        _make_strip("WingCTag_ETop", tf_top, tb_top, mat_tag_edge, flip_winding=False),
        _make_strip("WingCTag_EBot", tf_bot, tb_bot, mat_tag_edge, flip_winding=True),
        _make_strip("WingCTag_EL", tf_l, tb_l, mat_tag_edge, flip_winding=False),
        _make_strip("WingCTag_ER", tf_r, tb_r, mat_tag_edge, flip_winding=True),
    ])

    # 3D Brass Grommet Collar Ring mounted on the tag hole (u=0.114, v=0.50 -> x = -0.386 * tw)
    grom_center = tag_pt(0.114, 0.50, 0.0)
    grom_ring_pts = []
    for k in range(16):
        a = k * math.tau / 16.0
        lp = Vector((-0.386 * tw + math.cos(a) * 0.0022, 0.0005, math.sin(a) * 0.0022))
        grom_ring_pts.append((Matrix.Translation(tag_origin) @ tag_rot) @ lp)
    grom_obj = C.make_pipe("WingCTagGrommet", grom_ring_pts, 0.00085, "Brass", bevel_res=3, cyclic=True)
    grom_obj.data.materials[0] = mat_brass
    tag_parts.append(grom_obj)

    # 6. TWISTED HEMP TWINE THREADING SPLIT KEYRING -> TAG GROMMET + TINY KNOT BEAD
    p_ring_top = Vector((0.0095, 0.0005, 0.0485))
    p_mid_a = Vector((0.0155, -0.0012, 0.0380))
    p_mid_b = Vector((0.0175, 0.0024, 0.0365))
    twine_loop = [
        p_ring_top,
        p_mid_a,
        grom_center + Vector((0.0, -0.0018, 0.0012)),
        grom_center + Vector((0.0, 0.0018, -0.0005)),
        p_mid_b,
        p_ring_top + Vector((0.0005, 0.0012, -0.0010)),
    ]
    twine_obj = C.make_pipe("WingCTagTwine", twine_loop, 0.00072, "CottonOld", bevel_res=3, cyclic=False)
    twine_obj.data.materials[0] = mat_twine
    knot = C.make_sphere("WingCTagKnot", p_mid_a.lerp(p_mid_b, 0.5), (0.0030, 0.0028, 0.0032), "CottonOld", segs=10, rings=6)
    knot.data.materials[0] = mat_twine
    metal_parts.extend([twine_obj, knot])

    # Transform whole assembly cleanly to requested (loc, rot_euler)
    xform = Matrix.Translation(Vector(loc)) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    for o in metal_parts + tag_parts:
        o.data.transform(xform)
        o.data.update()

    return {"metal": metal_parts, "tag": tag_parts}


def build_envelope_interactive():
    """AAA Real-Life C5 Waterproof Kraft Clasp Envelope (0.240m W x 0.162m H x ~0.011m D):
    - Front face (-Y): Unbleached kraft paper with Uncle Bảy's handwritten address + tarnished steel bent-wire paperclip
      clamping Uncle Bảy's folded lined external note (EnvSlot_BayNote) cleanly on the front-left!
    - Back face (+Y): Overlapping glued trapezoid back seams + red pressed-fiberboard clasp buttons with brass eyelets
      + real 3D figure-8 cotton clasp string (EnvClaspStringTied) + loose hanging twine (EnvClaspStringLoose)
      + tapered trapezoidal top flap (EnvelopeFlap) with dried amber mucilage glue strip on its underside!
    - True hollow top-open kraft pocket interior housing 3 realistically folded/sculpted objects:
      quarter-folded Lan 2005 letter, folded torn-edge 19/11/2005 newspaper clipping, and sculpted oxidized Wing-C key + manila tag!"""
    W, H = 0.240, 0.162
    hw, hh = W * 0.5, H * 0.5
    t_edge = 0.0020  # Crisp thin folded kraft edge
    t_mid = 0.0074   # Realistic softly stuffed envelope belly accommodating folded papers + iron key!

    mat_front = _get_doc_material("EnvKraftFront", "Doc_BayEnvelopeFront", roughness=0.84, base_color=(0.68, 0.56, 0.40))
    mat_back = _get_doc_material("EnvKraftBack", "Doc_BayEnvelopeBack", roughness=0.85, base_color=(0.66, 0.54, 0.39))
    mat_flap_out = _get_doc_material("EnvKraftFlapOuter", "Doc_BayEnvelopeFlap", roughness=0.85, base_color=(0.67, 0.55, 0.40))
    mat_flap_in = _get_doc_material("EnvKraftFlapInner", "Doc_BayEnvelopeFlapInner", roughness=0.72, base_color=(0.74, 0.64, 0.48))
    mat_interior = _get_doc_material("EnvKraftInterior", None, roughness=0.95, base_color=(0.30, 0.24, 0.17))
    mat_button = _get_doc_material("EnvClaspButton", None, roughness=0.82, base_color=(0.24, 0.038, 0.035))
    mat_brass = _get_doc_material("EnvBrassHardware", None, roughness=0.38, metallic=0.88, base_color=(0.56, 0.41, 0.17))
    mat_steel = C.get_material("Steel")
    mat_dark = C.get_material("Black")
    mat_twine = _get_doc_material("EnvClaspTwine", None, roughness=0.92, base_color=(0.74, 0.67, 0.52))
    mat_note = _get_doc_material("EnvDocBayNote", "Doc_BayNote", roughness=0.88, base_color=(0.90, 0.87, 0.78))
    mat_letter = _get_doc_material("EnvDocLanLetter", "Doc_LanLetter2005", roughness=0.88, base_color=(0.88, 0.84, 0.75))
    mat_news = _get_doc_material("EnvDocNewspaper", "Doc_Newspaper2005", roughness=0.92, base_color=(0.76, 0.72, 0.62))
    mat_paper_edge = _get_doc_material("Paper", None, roughness=0.90, base_color=(0.78, 0.73, 0.60))

    def env_pillow(u: float, v: float) -> float:
        # Smoothly stuffed envelope belly (thin near left/right/bottom folds, softly open across top mouth!)
        sx = math.sin(u * math.pi) ** 0.72
        sv = math.sin(min(1.0, v * 0.92) * math.pi) ** 0.65
        mouth_open = (v ** 3) * 0.0020 * sx
        return t_edge + (t_mid - t_edge) * sx * sv + mouth_open

    def front_pt(u: float, v: float, inner: bool = False):
        x = (u - 0.5) * W
        z = (v - 0.5) * H
        y = -env_pillow(u, v) + (0.0011 if inner else 0.0)
        return Vector((x, y, z))

    def back_pt(u: float, v: float, inner: bool = False):
        # Back wall top mouth dips gently downward ~6mm at center (classic real-life envelope thumb-cut notch!)
        x = (u - 0.5) * W
        notch = (v ** 4) * 0.0068 * math.exp(-(((u - 0.5) / 0.24) ** 2))
        z = (v - 0.5) * H - notch - (0.0012 if v > 0.99 else 0.0)
        y = +env_pillow(u, v) - (0.0011 if inner else 0.0)
        return Vector((x, y, z))

    nx, ny = 16, 12
    # Front outer (-Y) & Back outer (+Y) with exact 0..1 planar UVs!
    front_outer = _make_grid_surface("EnvFrontOuter", nx, ny, lambda u, v: front_pt(u, v, False), lambda u, v: (u, v), mat_front, flip_winding=False)
    back_outer = _make_grid_surface("EnvBackOuter", nx, ny, lambda u, v: back_pt(u, v, False), lambda u, v: (1.0 - u, v), mat_back, flip_winding=True)
    # Dark raw kraft hollow interior walls (front inner faces +Y, back inner faces -Y)
    front_inner = _make_grid_surface("EnvFrontInner", nx, ny, lambda u, v: front_pt(u, v, True), lambda u, v: (u, v), mat_interior, flip_winding=True)
    back_inner = _make_grid_surface("EnvBackInner", nx, ny, lambda u, v: back_pt(u, v, True), lambda u, v: (1.0 - u, v), mat_interior, flip_winding=False)

    # Folded Left, Right, Bottom outer walls + crisp thin paper mouth lip rims
    edge_bot = _make_strip("EnvBotFold", [front_pt(i / nx, 0.0) for i in range(nx + 1)], [back_pt(i / nx, 0.0) for i in range(nx + 1)], mat_interior, flip_winding=True)
    edge_lft = _make_strip("EnvLeftFold", [front_pt(0.0, j / ny) for j in range(ny + 1)], [back_pt(0.0, j / ny) for j in range(ny + 1)], mat_interior, flip_winding=False)
    edge_rgt = _make_strip("EnvRightFold", [front_pt(1.0, j / ny) for j in range(ny + 1)], [back_pt(1.0, j / ny) for j in range(ny + 1)], mat_interior, flip_winding=True)
    lip_front = _make_strip("EnvFrontMouthLip", [front_pt(i / nx, 1.0, False) for i in range(nx + 1)], [front_pt(i / nx, 1.0, True) for i in range(nx + 1)], mat_interior, flip_winding=False)
    lip_back = _make_strip("EnvBackMouthLip", [back_pt(i / nx, 1.0, True) for i in range(nx + 1)], [back_pt(i / nx, 1.0, False) for i in range(nx + 1)], mat_interior, flip_winding=False)

    # Lower Red Clasp Button + Brass Rivet Eyelet mounted on BACK panel at (0.0, y, -0.005)
    body_btn_y = back_pt(0.5, (-0.005 + hh) / H).y
    body_btn_parts = _make_clasp_button("EnvBodyBtn", (0.0, -0.005), body_btn_y, mat_button, mat_brass, mat_dark)

    # Tarnished Steel Bent-Wire Paperclip clamping Uncle Bảy's folded external note onto the FRONT-LEFT edge!
    clip_z = -0.038
    clip_pts = [
        # Inner front wire end pressing note
        (-0.090, -0.0089, clip_z + 0.0044),
        (-0.115, -0.0084, clip_z + 0.0044),
        (-0.1215, -0.0062, clip_z + 0.0045),
        # Wraps cleanly around left kraft paper fold onto back face
        (-0.1228, -0.0005, clip_z + 0.0045),
        (-0.1215, +0.0048, clip_z + 0.0045),
        (-0.094, +0.0060, clip_z + 0.0045),
        (-0.090, +0.0060, clip_z + 0.0020),
        (-0.090, +0.0060, clip_z - 0.0045),
        (-0.094, +0.0060, clip_z - 0.0066),
        (-0.1215, +0.0048, clip_z - 0.0066),
        # Wraps back around left edge to front face for outer clamping loop
        (-0.1228, -0.0005, clip_z - 0.0066),
        (-0.1215, -0.0064, clip_z - 0.0066),
        (-0.115, -0.0088, clip_z - 0.0066),
        (-0.083, -0.0091, clip_z - 0.0066),
        (-0.079, -0.0091, clip_z - 0.0038),
        (-0.079, -0.0091, clip_z + 0.0042),
        (-0.083, -0.0091, clip_z + 0.0066),
        (-0.110, -0.0088, clip_z + 0.0066),
    ]
    paperclip = C.make_pipe("EnvSteelPaperclip", clip_pts, 0.00084, "Steel", bevel_res=3, cyclic=False)
    paperclip.data.materials[0] = mat_steel

    body = [front_outer, back_outer, front_inner, back_inner, edge_bot, edge_lft, edge_rgt, lip_front, lip_back, *body_btn_parts, paperclip]

    # ------------------------------------------------------------------
    # TAPERED TRAPEZOIDAL TOP FLAP (EnvelopeFlap) — hinged cleanly along top front edge (Z = +0.081, Y = -0.0024)
    # Curves gently over the hollow mouth onto the BACK face (+Y) down to Z = +0.015!
    # ------------------------------------------------------------------
    flap_h = 0.066  # Z from +0.081 down to +0.015
    flap_t = 0.0013

    def flap_pt(u: float, v: float, inner: bool = False):
        # v = 1.0 is top hinge crease (Z = +0.081, Y = -0.0024), v = 0.0 is flap tip (Z = +0.015, Y = +0.0094)
        s = 1.0 - v
        half_span = (0.237 * 0.5) * (1.0 - 0.265 * (s ** 1.08))
        corner_round = (max(0.0, abs(u - 0.5) - 0.36) / 0.14) ** 2 * 0.0045 * (s ** 3)
        x = (u - 0.5) * (half_span * 2.0)

        if s < 0.14:
            a = (s / 0.14) * (math.pi * 0.5)
            y_base = -0.0024 + math.sin(a) * 0.0114
            z_base = hh + math.sin(a) * 0.0028 - (1.0 - math.cos(a)) * 0.0032
        else:
            s_flat = (s - 0.14) / 0.86
            z_base = (hh - 0.0006) - s_flat * (flap_h - 0.0006) + corner_round
            belly = math.sin(u * math.pi) * math.sin(s_flat * math.pi) * 0.0014
            y_base = 0.0090 + belly

        off = -flap_t if inner else 0.0
        return Vector((x, y_base + off, z_base))

    fnx, fny = 14, 10
    flap_outer = _make_grid_surface("EnvFlapOuter", fnx, fny, lambda u, v: flap_pt(u, v, False), lambda u, v: (1.0 - u, v), mat_flap_out, flip_winding=True)
    flap_inner = _make_grid_surface("EnvFlapInner", fnx, fny, lambda u, v: flap_pt(u, v, True), lambda u, v: (1.0 - u, v), mat_flap_in, flip_winding=False)
    flap_e_tip = _make_strip("EnvFlapTipEdge", [flap_pt(i / fnx, 0.0, False) for i in range(fnx + 1)], [flap_pt(i / fnx, 0.0, True) for i in range(fnx + 1)], mat_interior, flip_winding=False)
    flap_e_l = _make_strip("EnvFlapLeftEdge", [flap_pt(0.0, j / fny, False) for j in range(fny + 1)], [flap_pt(0.0, j / fny, True) for j in range(fny + 1)], mat_interior, flip_winding=True)
    flap_e_r = _make_strip("EnvFlapRightEdge", [flap_pt(1.0, j / fny, False) for j in range(fny + 1)], [flap_pt(1.0, j / fny, True) for j in range(fny + 1)], mat_interior, flip_winding=False)

    # Upper Red Fiberboard Clasp Button + Brass Eyelet mounted on the outer BACK tip of the flap at (0.0, y, +0.032)
    flap_btn_v = (0.032 - (hh - flap_h)) / flap_h
    flap_btn_y = flap_pt(0.5, flap_btn_v, False).y
    flap_btn_parts = _make_clasp_button("EnvFlapBtn", (0.0, 0.032), flap_btn_y, mat_button, mat_brass, mat_dark)
    flap = [flap_outer, flap_inner, flap_e_tip, flap_e_l, flap_e_r, *flap_btn_parts]

    # ------------------------------------------------------------------
    # REAL 3D FIGURE-8 COTTON CLASP STRING (EnvClaspStringTied) + LOOSE HANGING STRING (EnvClaspStringLoose)
    # Wraps cleanly UNDERNEATH both burgundy fiberboard disks around their brass spacer posts!
    # ------------------------------------------------------------------
    z_top_btn = 0.032
    z_bot_btn = -0.005
    # Spacer gap sits between base_y and base_y + 0.0021; place twine cleanly inside that gap!
    y_str_top = flap_btn_y + 0.0011
    y_str_bot = body_btn_y + 0.0011
    y_mid_cross = max(y_str_top, flap_pt(0.5, 0.0, False).y + 0.0011)
    r_wrap = 0.0052

    tied_pts = []
    # 1) Anchor loop tucked tightly under upper flap button disk
    for k in range(14):
        a = math.radians(170.0 - k * 19.0)
        tied_pts.append((math.cos(a) * r_wrap, y_str_top, z_top_btn + math.sin(a) * r_wrap))
    # 2) Smooth tensioned span downward across flap lip to lower body button
    for s_i in range(1, 5):
        t = s_i / 5.0
        px = -0.0028 * math.sin(t * math.pi) - 0.0012
        py = y_str_top * (1.0 - t) + y_str_bot * t + 0.0012 * math.sin(t * math.pi)
        pz = (z_top_btn - 0.005) * (1.0 - t) + (z_bot_btn + 0.005) * t
        tied_pts.append((px, max(py, y_mid_cross if 0.25 < t < 0.72 else py), pz))
    # 3) 1.65 tight wraps underneath lower body button disk!
    for k in range(28):
        t = k / 27.0
        a = math.radians(115.0 + t * 540.0)
        tied_pts.append((math.cos(a) * (r_wrap + 0.0003), y_str_bot + t * 0.0004, z_bot_btn + math.sin(a) * (r_wrap + 0.0003)))
    # 4) Return tensioned span upward crossing cleanly in figure-8 to upper button
    for s_i in range(1, 5):
        t = s_i / 5.0
        px = +0.0032 * math.sin(t * math.pi) + 0.0010
        py = y_str_bot * (1.0 - t) + y_str_top * t + 0.0018 * math.sin(t * math.pi)
        pz = (z_bot_btn + 0.005) * (1.0 - t) + (z_top_btn - 0.005) * t
        tied_pts.append((px, max(py, y_mid_cross + 0.0006 if 0.25 < t < 0.72 else py), pz))
    # 5) Final half-turn under upper button + softly curving natural short tail hanging downward
    for k in range(14):
        t = k / 13.0
        a = math.radians(-50.0 + t * 230.0)
        tied_pts.append((math.cos(a) * (r_wrap + 0.0005), y_str_top + 0.0004, z_top_btn + math.sin(a) * (r_wrap + 0.0005)))
    for k in range(1, 8):
        t = k / 7.0
        tied_pts.append((
            -0.0056 - 0.0058 * math.sin(t * math.pi * 0.65),
            y_str_top + 0.0006 + 0.0004 * t,
            z_top_btn - 0.001 - t * 0.017,
        ))
    str_tied = C.make_pipe("EnvClaspStringTiedMesh", tied_pts, 0.00086, "CottonOld", bevel_res=3, cyclic=False)
    str_tied.data.materials[0] = mat_twine

    # Loose hanging string (starts cleanly under upper flap button at (0, y_str_top, z_top_btn) so runtime pivots it directly from the button!)
    loose_pts = []
    for k in range(20):
        t = k / 19.0
        lx = math.sin(t * math.pi * 1.35) * 0.0065 * t + 0.002 * t
        ly = y_str_top + 0.0010 + math.sin(t * math.pi) * 0.0030
        lz = z_top_btn - t * 0.068
        loose_pts.append((lx, ly, lz))
    str_loose = C.make_pipe("EnvClaspStringLooseMesh", loose_pts, 0.00084, "CottonOld", bevel_res=3, cyclic=False)
    str_loose.data.materials[0] = mat_twine

    # ------------------------------------------------------------------
    # 4 REALISTICALLY FOLDED & SCULPTED OBJECTS (External Clipped Note + 3 Inner Pouch Items!)
    # Strictly inside the hollow kraft walls with zero bleed-through!
    # ------------------------------------------------------------------
    # 1) External Folded Note from Uncle Bảy — clamped physically UNDER the front-left steel wire paperclip!
    bay_note = _make_folded_packet(
        "BayNoteFolded",
        width=0.088,
        height=0.054,
        thickness=0.0016,
        uv_rect=(0.0, 0.48, 1.0, 1.0),
        mat_face=mat_note,
        mat_edge=mat_paper_edge,
        torn_top=True,
        torn_amp=0.00065,
        torn_seed=2.4,
        layers=1,
        loc=(-0.064, -0.0072, -0.041),
        rot_euler=(0.0, math.radians(-2.2), 0.0),
    )

    # 2) Quarter-Folded Lan 2005 Letter — nestled inside LEFT hollow pouch (100% inside kraft walls!)
    lan_letter = _make_folded_packet(
        "LanLetterQuarterFolded",
        width=0.088,
        height=0.118,
        thickness=0.0022,
        uv_rect=(0.06, 0.50, 0.54, 0.96),
        mat_face=mat_letter,
        mat_edge=mat_paper_edge,
        torn_top=False,
        layers=1,
        loc=(-0.048, -0.0008, 0.006),
        rot_euler=(0.0, math.radians(1.6), 0.0),
    )

    # 3) Folded Torn-Edge 19/11/2005 Newspaper Clipping — nestled inside CENTER hollow pouch!
    newspaper = _make_folded_packet(
        "NewspaperTornFolded",
        width=0.092,
        height=0.114,
        thickness=0.0020,
        uv_rect=(0.02, 0.50, 0.98, 1.0),
        mat_face=mat_news,
        mat_edge=mat_paper_edge,
        torn_top=True,
        torn_amp=0.0014,
        torn_seed=4.9,
        layers=1,
        loc=(0.014, +0.0016, 0.005),
        rot_euler=(0.0, math.radians(-1.8), 0.0),
    )

    # 4) Sculpted Oxidized Wing-C Iron Key + Split Ring + Twine + Flat Manila Tag — nestled cleanly inside RIGHT pouch!
    # flat_for_pouch=True keeps the cardboard tag pressed naturally flat inside the kraft pouch (zero wall poke-through!).
    key_asm = _build_hero_wingc_key_assembly(
        loc=(0.078, -0.0002, 0.004),
        rot_euler=(0.0, math.radians(-5.0), math.radians(180.0)),
        tag_swing_deg=0.0,
        flat_for_pouch=True,
    )
    wingc_key = key_asm["metal"] + key_asm["tag"]

    return {
        "EnvelopeBody": body,
        "EnvelopeFlap": flap,
        "EnvClaspStringTied": [str_tied],
        "EnvClaspStringLoose": [str_loose],
        "EnvSlot_BayNote": bay_note,
        "EnvSlot_LanLetter": lan_letter,
        "EnvSlot_Newspaper": newspaper,
        "EnvSlot_WingCKey": wingc_key,
    }


def build_gate_key():
    """Sculpted antique brass hospital side-gate mortise key (~0.092m long) for Inventory 3D preview, Held Hand & Inspector."""
    parts = [
        # Ornate oval brass bow (ring handle)
        C.make_cylinder("KeyBowOuter", (0.0, 0.0, 0.032), (0.0, 0.005, 0.032), 0.017, "Brass", segments=20),
        C.make_cylinder("KeyBowInner", (0.0, -0.0006, 0.032), (0.0, 0.0056, 0.032), 0.0085, "Black", segments=16),
        # Turned brass collar & cylindrical barrel shaft
        C.make_cylinder("KeyCollar", (0.0, 0.0025, 0.014), (0.0, 0.0025, 0.018), 0.0052, "Brass", segments=14),
        C.make_cylinder("KeyShaft", (0.0, 0.0025, -0.044), (0.0, 0.0025, 0.015), 0.0034, "Brass", segments=14),
        # Multi-ward mortise teeth bit
        C.make_box("KeyBitMain", (0.010, 0.0025, -0.035), (0.018, 0.0036, 0.016), "Brass", bevel=0.0006),
        C.make_box("KeyBitNotch", (0.015, 0.0025, -0.029), (0.008, 0.0040, 0.006), "Brass", bevel=0.0004),
        # Split steel keyring loop
        C.make_cylinder("KeyRing", (0.0, 0.001, 0.052), (0.0, 0.004, 0.052), 0.012, "Steel", segments=18),
    ]
    return parts


def build_wingc_key():
    """High-craft sculpted oxidized iron Wing-C mortise key + split steel ring + hemp twine + double-sided readable manila tag
    exported with separate WingCKeyMetal & WingCTagCard parts for close-up 3D hotspot inspection!"""
    asm = _build_hero_wingc_key_assembly(loc=(0.0, 0.0, 0.0), rot_euler=(0.0, 0.0, 0.0), tag_swing_deg=-14.0)
    return {
        "WingCKeyMetal": asm["metal"],
        "WingCTagCard": asm["tag"],
    }


def build_gate_mailbox():
    """Dimensions: W=0.26m (X in [-0.13, +0.13]), H=0.34m (Z in [-0.17, +0.17]), D=0.14m (Y in [-0.07, +0.07]).
    Rear plate sits flush at Y=+0.07 (against East Gate Pillar); front access door faces -Y (South toward road)."""
    body = [
        # Rear mounting plate flush against pillar
        C.make_box("MailboxBackPlate", (0.0, 0.064, 0.0), (0.256, 0.012, 0.336), "MetalOld", bevel=0.002),
        # Left, right, bottom, inner back shell
        C.make_box("MailboxSideL", (-0.123, 0.002, -0.008), (0.012, 0.124, 0.308), "MetalPaint", bevel=0.002),
        C.make_box("MailboxSideR", (0.123, 0.002, -0.008), (0.012, 0.124, 0.308), "MetalPaint", bevel=0.002),
        C.make_box("MailboxBottom", (0.0, 0.002, -0.158), (0.258, 0.128, 0.014), "MetalOld", bevel=0.002),
        # Sloped monsoon rain hood extending slightly forward to shield mail slot
        C.make_box(
            "MailboxRainHood",
            (0.0, -0.008, 0.156),
            (0.268, 0.156, 0.016),
            "MetalOld",
            bevel=0.003,
            rot=(math.radians(11.0), 0.0, 0.0),
        ),
        # Upper front mail-slot lip & weathered rust trim bar
        C.make_box("MailboxSlotBar", (0.0, -0.060, 0.120), (0.242, 0.012, 0.022), "MetalOld", bevel=0.002),
        # Four corner mounting bolts on rear flange
        C.make_box("MountBoltTL", (-0.105, 0.055, 0.128), (0.012, 0.008, 0.012), "Steel", bevel=0.001),
        C.make_box("MountBoltTR", (0.105, 0.055, 0.128), (0.012, 0.008, 0.012), "Steel", bevel=0.001),
        C.make_box("MountBoltBL", (-0.105, 0.055, -0.132), (0.012, 0.008, 0.012), "Steel", bevel=0.001),
        C.make_box("MountBoltBR", (0.105, 0.055, -0.132), (0.012, 0.008, 0.012), "Steel", bevel=0.001),
        # Small exterior brass wire hook on right inner lip for hanging gate key outside envelope
        C.make_pipe(
            "MailboxKeyHook",
            [(0.092, -0.010, 0.055), (0.092, -0.036, 0.055), (0.092, -0.044, 0.042), (0.092, -0.038, 0.032)],
            0.0022,
            "Steel",
            bevel_res=3,
        ),
    ]

    # Hinged front access door (side-hinged along EAST vertical seam X = +0.120, Y = -0.062 so it swings outward South-East away from the gate!)
    lid = [
        C.make_box("MailboxDoorPanel", (0.0, -0.062, -0.018), (0.236, 0.010, 0.258), "MetalPaint", bevel=0.002),
        # Embossed horizontal slot rain flap + latch handle on west (gate-facing) side
        C.make_box("MailboxSlotFlap", (0.0, -0.070, 0.082), (0.184, 0.007, 0.026), "MetalOld", bevel=0.002),
        C.make_box("MailboxLatchPlate", (-0.098, -0.071, -0.018), (0.022, 0.012, 0.044), "Steel", bevel=0.002),
        C.make_box("MailboxLatchKnob", (-0.098, -0.080, -0.018), (0.014, 0.012, 0.020), "Brass", bevel=0.002),
        # Hinge barrel cylinders along east edge (+X)
        C.make_cylinder("HingeTop", (0.120, -0.064, 0.062), (0.120, -0.064, 0.098), 0.006, "Steel", segments=10),
        C.make_cylinder("HingeBot", (0.120, -0.064, -0.118), (0.120, -0.064, -0.082), 0.006, "Steel", segments=10),
    ]

    # Atomic package inside mailbox (hidden cleanly once CH01-MAILBOX-PICKUP commits!):
    # Damp kraft envelope + white folded note tucked in front + brass gate key hanging visibly outside envelope!
    package = [
        C.make_box(
            "PackageKraftEnvelope",
            (-0.014, 0.012, -0.030),
            (0.168, 0.018, 0.228),
            "KraftPaper",
            bevel=0.002,
            rot=(math.radians(-6.0), 0.0, math.radians(3.0)),
        ),
        C.make_box(
            "PackageExternalNote",
            (-0.026, -0.004, -0.016),
            (0.115, 0.006, 0.145),
            "Paper",
            bevel=0.001,
            rot=(math.radians(-8.0), 0.0, math.radians(-4.0)),
        ),
        # Visible brass gate key hanging outside the damp kraft envelope (Core 04: "chìa vẫn ngoài bì")
        C.make_cylinder("PackageGateKeyBow", (0.088, -0.036, 0.016), (0.088, -0.032, 0.016), 0.014, "Brass", segments=14),
        C.make_box("PackageGateKeyShaft", (0.088, -0.034, -0.022), (0.006, 0.004, 0.056), "Brass", bevel=0.001),
        C.make_box("PackageGateKeyBit", (0.079, -0.034, -0.042), (0.014, 0.004, 0.016), "Brass", bevel=0.001),
        # Secondary oxidized Wing-C key + manila tag tucked behind gate key
        C.make_box(
            "PackageWingCKeyShaft",
            (0.066, -0.024, -0.028),
            (0.006, 0.004, 0.054),
            "MetalOld",
            bevel=0.001,
            rot=(0.0, math.radians(8.0), 0.0),
        ),
        C.make_box(
            "PackageWingCTag",
            (0.060, -0.022, -0.068),
            (0.026, 0.003, 0.034),
            "Paper",
            bevel=0.001,
            rot=(0.0, math.radians(6.0), 0.0),
        ),
    ]

    return {
        "MailboxBody": body,
        "MailboxLid": lid,
        "MailboxPackageVisual": package,
    }


def build_minh_phone():
    """Authentic 2012 Vietnamese bar-style feature phone (~0.056m W x 0.120m H x 0.014m D), facing -Y.
    Exported with separate clickable key parts for true diegetic 3D hardware interaction (Phase 2.5)."""
    body = [
        # Matte dark-slate chassis + subtle rear battery cover contour
        C.make_box("PhoneChassis", (0.0, 0.0, 0.0), (0.056, 0.013, 0.120), "Black", bevel=0.003),
        # Brushed silver trim bezel around front face
        C.make_box("PhoneBezel", (0.0, -0.0063, 0.002), (0.050, 0.002, 0.110), "Steel", bevel=0.0012),
        # Recessed LCD screen backing (dynamic RenderTexture quad mounts cleanly right in front at y=-0.0079!)
        C.make_box("PhoneScreenBacking", (0.0, -0.0072, 0.023), (0.043, 0.0014, 0.053), "MonitorScreen", bevel=0.0005),
        # Earpiece speaker grille + subtle status LED
        C.make_box("PhoneSpeakerSlot", (0.0, -0.0074, 0.053), (0.016, 0.0012, 0.0024), "Black", bevel=0.0003),
        # Back camera lens ring for 360-degree realism
        C.make_cylinder("PhoneRearCam", (0.0, 0.0062, 0.036), (0.0, 0.0078, 0.036), 0.0055, "Steel", segments=14),
        C.make_cylinder("PhoneRearLens", (0.0, 0.0076, 0.036), (0.0, 0.0082, 0.036), 0.0032, "Black", segments=12),
        # Tactile 4 x 3 T9 numeric keypad (lower grid)
    ]
    for row in range(4):
        for col in range(3):
            kx = -0.0145 + col * 0.0145
            kz = -0.027 - row * 0.0084
            body.append(
                C.make_box(f"PhoneKey_{row}_{col}", (kx, -0.0078, kz), (0.0115, 0.0018, 0.0062), "MetalOld", bevel=0.0006)
            )

    # Distinct physically clickable 3D control buttons (each gets its own collider + inward press animation in Unity!)
    return {
        "PhoneBody": body,
        "PhoneKeyUp": [C.make_box("KeyUpMesh", (0.0, -0.0079, -0.0065), (0.016, 0.0024, 0.0046), "Steel", bevel=0.0006)],
        "PhoneKeyDown": [C.make_box("KeyDownMesh", (0.0, -0.0079, -0.0185), (0.016, 0.0024, 0.0046), "Steel", bevel=0.0006)],
        "PhoneKeyOk": [C.make_box("KeyOkMesh", (0.0, -0.0083, -0.0125), (0.011, 0.0026, 0.0076), "Black", bevel=0.0007)],
        "PhoneKeyCall": [C.make_box("KeyCallMesh", (-0.0165, -0.0079, -0.0155), (0.012, 0.0022, 0.0075), "MetalPaint", bevel=0.0006)],
        "PhoneKeyEnd": [C.make_box("KeyEndMesh", (0.0165, -0.0079, -0.0155), (0.012, 0.0022, 0.0075), "RedPaint", bevel=0.0006)],
        "PhoneKeySoftL": [C.make_box("KeySoftLMesh", (-0.0165, -0.0079, -0.0072), (0.012, 0.0020, 0.0048), "Steel", bevel=0.0005)],
        "PhoneKeyBack": [C.make_box("KeyBackMesh", (0.0165, -0.0079, -0.0072), (0.012, 0.0020, 0.0048), "Steel", bevel=0.0005)],
    }


def _render_envelope_studio_views():
    """Render Cycles Front, Back-Tied, and Back-Open inspection renders of the current Envelope scene."""
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and not o.name.startswith("COL_")]
    for o in bpy.context.scene.objects:
        if o.name.startswith("COL_"):
            o.hide_render = True
    loose = bpy.data.objects.get("EnvClaspStringLoose")
    tied = bpy.data.objects.get("EnvClaspStringTied")
    flap = bpy.data.objects.get("EnvelopeFlap")
    # 1) Front view (already clean with paperclipped BayNote; hide loose twine)
    if loose:
        loose.hide_render = True
    C.render_preview("CTCC_PROP_EnvelopeInteractive", [o for o in meshes if o != loose], cam_dir=(0.24, -1.78, 0.20), resolution=(900, 680))
    # 2) Back Closed & Tied view (rotate all meshes 180 deg around Z so studio key light illuminates the back!)
    for o in meshes:
        o.rotation_euler.z += math.pi
    bpy.context.view_layer.update()
    C.render_preview("CTCC_PROP_EnvelopeInteractive_Back", [o for o in meshes if o != loose], cam_dir=(0.26, -1.78, 0.22), resolution=(900, 680))
    # 3) Back Open view (hide tied string, hinge flap open 148 deg around top crease, hang loose string from open flap button!)
    if tied:
        tied.hide_render = True
    if flap:
        piv = Vector((0.0, 0.0024, 0.081))
        m_open = Matrix.Translation(piv) @ Euler((math.radians(-148.0), 0.0, 0.0), "XYZ").to_matrix().to_4x4() @ Matrix.Translation(-piv)
        flap.matrix_world = m_open @ flap.matrix_world
        if loose:
            loose.hide_render = False
            # Translate loose string top anchor from closed flap button to opened flap button so it dangles downward!
            btn_closed = Vector((0.0, -0.0112, 0.032))
            btn_opened = m_open @ btn_closed
            loose.location += (btn_opened - btn_closed)
    for sname, dz in (("EnvSlot_LanLetter", 0.042), ("EnvSlot_Newspaper", 0.040), ("EnvSlot_WingCKey", 0.046)):
        so = bpy.data.objects.get(sname)
        if so:
            so.location.z += dz
    bpy.context.view_layer.update()
    C.render_preview("CTCC_PROP_EnvelopeInteractive_Open", [o for o in meshes if o != tied], cam_dir=(0.18, -1.85, 0.34), resolution=(900, 740))


if __name__ == "__main__":
    only_env = "--only-envelope" in sys.argv
    if not only_env:
        C.export_asset("CTCC_PROP_GateMailbox", build_gate_mailbox, make_lods=False, render=False, separate_parts=True)
        C.export_asset("CTCC_PROP_MinhPhone", build_minh_phone, make_lods=False, render=False, separate_parts=True)
        C.export_asset("CTCC_PROP_GateKey", build_gate_key, make_lods=False, render=False, separate_parts=False)
    C.export_asset("CTCC_PROP_EnvelopeInteractive", build_envelope_interactive, make_lods=False, render=False, separate_parts=True)
    _render_envelope_studio_views()
    C.export_asset("CTCC_PROP_WingCKey", build_wingc_key, make_lods=False, render=True, cam_dir=(0.25, -1.60, 0.18), separate_parts=True)
