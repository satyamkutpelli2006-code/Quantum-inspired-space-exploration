import math
import os

def write_obj_file(filepath, groups):
    """
    groups: list of tuples (group_name, material_name, vertices, normals, uvs, faces)
    """
    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    with open(filepath, 'w') as f:
        f.write("# QuantumVerse 3D Asset Generator\n")
        f.write(f"# File: {os.path.basename(filepath)}\n\n")
        
        v_offset = 0
        vn_offset = 0
        vt_offset = 0
        
        for g_name, mat_name, verts, norms, uvs, faces in groups:
            f.write(f"g {g_name}\n")
            if mat_name:
                f.write(f"usemtl {mat_name}\n")
            
            for v in verts:
                f.write(f"v {v[0]:.4f} {v[1]:.4f} {v[2]:.4f}\n")
            for vn in norms:
                f.write(f"vn {vn[0]:.4f} {vn[1]:.4f} {vn[2]:.4f}\n")
            for vt in uvs:
                f.write(f"vt {vt[0]:.4f} {vt[1]:.4f}\n")
                
            for face in faces:
                f_str = "f " + " ".join(f"{v_idx + 1 + v_offset}/{vt_idx + 1 + vt_offset}/{vn_idx + 1 + vn_offset}" for v_idx, vt_idx, vn_idx in face)
                f.write(f_str + "\n")
                
            v_offset += len(verts)
            vn_offset += len(norms)
            vt_offset += len(uvs)
            f.write("\n")

def create_box(center, size, transform_fn=None):
    cx, cy, cz = center
    sx, sy, sz = size[0]*0.5, size[1]*0.5, size[2]*0.5
    
    verts = []
    norms = []
    uvs = []
    faces = []
    
    face_defs = [
        ([(cx-sx, cy-sy, cz+sz), (cx+sx, cy-sy, cz+sz), (cx+sx, cy+sy, cz+sz), (cx-sx, cy+sy, cz+sz)], (0, 0, 1)),
        ([(cx+sx, cy-sy, cz-sz), (cx-sx, cy-sy, cz-sz), (cx-sx, cy+sy, cz-sz), (cx+sx, cy+sy, cz-sz)], (0, 0, -1)),
        ([(cx-sx, cy+sy, cz+sz), (cx+sx, cy+sy, cz+sz), (cx+sx, cy+sy, cz-sz), (cx-sx, cy+sy, cz-sz)], (0, 1, 0)),
        ([(cx-sx, cy-sy, cz-sz), (cx+sx, cy-sy, cz-sz), (cx+sx, cy-sy, cz+sz), (cx-sx, cy-sy, cz+sz)], (0, -1, 0)),
        ([(cx+sx, cy-sy, cz+sz), (cx+sx, cy-sy, cz-sz), (cx+sx, cy+sy, cz-sz), (cx+sx, cy+sy, cz+sz)], (1, 0, 0)),
        ([(cx-sx, cy-sy, cz-sz), (cx-sx, cy-sy, cz+sz), (cx-sx, cy+sy, cz+sz), (cx-sx, cy+sy, cz-sz)], (-1, 0, 0)),
    ]
    
    uv_coords = [(0, 0), (1, 0), (1, 1), (0, 1)]
    for quad_verts, norm in face_defs:
        start_idx = len(verts)
        for i, pt in enumerate(quad_verts):
            if transform_fn:
                pt = transform_fn(pt)
            verts.append(pt)
            norms.append(norm)
            uvs.append(uv_coords[i])
        faces.append([(start_idx, start_idx, start_idx),
                      (start_idx+1, start_idx+1, start_idx+1),
                      (start_idx+2, start_idx+2, start_idx+2),
                      (start_idx+3, start_idx+3, start_idx+3)])
    return verts, norms, uvs, faces

def create_cylinder(center, radius_top, radius_bot, height, segments=12, transform_fn=None):
    cx, cy, cz = center
    h_half = height * 0.5
    verts = []
    norms = []
    uvs = []
    faces = []
    
    top_y = cy + h_half
    bot_y = cy - h_half
    
    for i in range(segments):
        a1 = (i / segments) * 2.0 * math.pi
        a2 = ((i + 1) / segments) * 2.0 * math.pi
        
        c1, s1 = math.cos(a1), math.sin(a1)
        c2, s2 = math.cos(a2), math.sin(a2)
        
        p_b1 = (cx + radius_bot * c1, bot_y, cz + radius_bot * s1)
        p_b2 = (cx + radius_bot * c2, bot_y, cz + radius_bot * s2)
        p_t2 = (cx + radius_top * c2, top_y, cz + radius_top * s2)
        p_t1 = (cx + radius_top * c1, top_y, cz + radius_top * s1)
        
        n1 = (c1, 0, s1)
        n2 = (c2, 0, s2)
        
        idx = len(verts)
        for p, n, u in [(p_b1, n1, (i/segments, 0)), (p_b2, n2, ((i+1)/segments, 0)),
                        (p_t2, n2, ((i+1)/segments, 1)), (p_t1, n1, (i/segments, 1))]:
            if transform_fn:
                p = transform_fn(p)
            verts.append(p)
            norms.append(n)
            uvs.append(u)
        faces.append([(idx, idx, idx), (idx+1, idx+1, idx+1), (idx+2, idx+2, idx+2), (idx+3, idx+3, idx+3)])
        
    top_center_idx = len(verts)
    tc = (cx, top_y, cz)
    if transform_fn: tc = transform_fn(tc)
    verts.append(tc)
    norms.append((0, 1, 0))
    uvs.append((0.5, 0.5))
    
    for i in range(segments):
        a = (i / segments) * 2.0 * math.pi
        p = (cx + radius_top * math.cos(a), top_y, cz + radius_top * math.sin(a))
        if transform_fn: p = transform_fn(p)
        verts.append(p)
        norms.append((0, 1, 0))
        uvs.append((0.5 + 0.5*math.cos(a), 0.5 + 0.5*math.sin(a)))
        
    for i in range(segments):
        p1 = top_center_idx + 1 + i
        p2 = top_center_idx + 1 + ((i + 1) % segments)
        faces.append([(top_center_idx, top_center_idx, top_center_idx),
                      (p1, p1, p1), (p2, p2, p2)])
        
    bot_center_idx = len(verts)
    bc = (cx, bot_y, cz)
    if transform_fn: bc = transform_fn(bc)
    verts.append(bc)
    norms.append((0, -1, 0))
    uvs.append((0.5, 0.5))
    
    for i in range(segments):
        a = (i / segments) * 2.0 * math.pi
        p = (cx + radius_bot * math.cos(a), bot_y, cz + radius_bot * math.sin(a))
        if transform_fn: p = transform_fn(p)
        verts.append(p)
        norms.append((0, -1, 0))
        uvs.append((0.5 + 0.5*math.cos(a), 0.5 + 0.5*math.sin(a)))
        
    for i in range(segments):
        p1 = bot_center_idx + 1 + i
        p2 = bot_center_idx + 1 + ((i + 1) % segments)
        faces.append([(bot_center_idx, bot_center_idx, bot_center_idx),
                      (p2, p2, p2), (p1, p1, p1)])
        
    return verts, norms, uvs, faces

def create_sphere(center, radius, rings=10, sectors=14, transform_fn=None, phi_range=(0, math.pi), theta_range=(0, 2*math.pi)):
    cx, cy, cz = center
    verts = []
    norms = []
    uvs = []
    faces = []
    
    p_min, p_max = phi_range
    t_min, t_max = theta_range
    
    grid = []
    for r in range(rings + 1):
        row = []
        phi = p_min + (p_max - p_min) * (r / rings)
        for s in range(sectors + 1):
            theta = t_min + (t_max - t_min) * (s / sectors)
            
            x = radius * math.sin(phi) * math.cos(theta)
            y = radius * math.cos(phi)
            z = radius * math.sin(phi) * math.sin(theta)
            
            p = (cx + x, cy + y, cz + z)
            n = (math.sin(phi) * math.cos(theta), math.cos(phi), math.sin(phi) * math.sin(theta))
            u = (s / sectors, r / rings)
            
            if transform_fn:
                p = transform_fn(p)
            
            idx = len(verts)
            verts.append(p)
            norms.append(n)
            uvs.append(u)
            row.append(idx)
        grid.append(row)
        
    for r in range(rings):
        for s in range(sectors):
            p1 = grid[r][s]
            p2 = grid[r+1][s]
            p3 = grid[r+1][s+1]
            p4 = grid[r][s+1]
            faces.append([(p1, p1, p1), (p2, p2, p2), (p3, p3, p3), (p4, p4, p4)])
            
    return verts, norms, uvs, faces

def merge_mesh_components(components):
    all_verts = []
    all_norms = []
    all_uvs = []
    all_faces = []
    
    for verts, norms, uvs, faces in components:
        offset = len(all_verts)
        all_verts.extend(verts)
        all_norms.extend(norms)
        all_uvs.extend(uvs)
        for f in faces:
            new_f = [(v + offset, vt + offset, vn + offset) for v, vt, vn in f]
            all_faces.append(new_f)
            
    return all_verts, all_norms, all_uvs, all_faces

# =========================================================================
# 1. PERSONALIZED HUMAN ASTRONAUT AVATAR
# =========================================================================
def build_astronaut_obj(filepath):
    groups = []
    
    # A. Human Head, Face & Facial Features (Realistic Astronaut Avatar)
    head_parts = []
    # Cranium / Head base
    head_parts.append(create_sphere((0, 1.62, 0.02), 0.19, rings=12, sectors=16))
    # Forehead & Brow
    head_parts.append(create_box((0, 1.68, 0.12), (0.17, 0.08, 0.12)))
    # Jawline and Chin
    head_parts.append(create_box((0, 1.50, 0.08), (0.15, 0.10, 0.15)))
    head_parts.append(create_box((0, 1.48, 0.16), (0.09, 0.06, 0.06))) # Chin prominence
    # Cheeks
    head_parts.append(create_box((0.08, 1.58, 0.11), (0.06, 0.08, 0.10)))
    head_parts.append(create_box((-0.08, 1.58, 0.11), (0.06, 0.08, 0.10)))
    # Sculpted Nose Bridge & Tip
    head_parts.append(create_box((0, 1.61, 0.20), (0.035, 0.07, 0.05)))
    head_parts.append(create_box((0, 1.57, 0.21), (0.045, 0.03, 0.04)))
    # Mouth and Lips
    head_parts.append(create_box((0, 1.52, 0.18), (0.075, 0.025, 0.025)))
    # Left and Right Ears
    head_parts.append(create_box((0.185, 1.60, 0.02), (0.025, 0.07, 0.045)))
    head_parts.append(create_box((-0.185, 1.60, 0.02), (0.025, 0.07, 0.045)))
    # Neck
    head_parts.append(create_cylinder((0, 1.42, 0.02), 0.105, 0.115, 0.14, segments=12))
    v, n, u, f = merge_mesh_components(head_parts)
    groups.append(("Astronaut_HumanHead", "AstronautSkin", v, n, u, f))
    
    # B. Styled Human Hair
    hair_parts = []
    # Hair Top Volume (Modern astronaut cut)
    hair_parts.append(create_sphere((0, 1.69, 0.01), 0.20, rings=10, sectors=14,
                                    phi_range=(0, math.pi * 0.48)))
    # Front styled hair crest / swept quiff
    hair_parts.append(create_box((0, 1.74, 0.10), (0.18, 0.06, 0.14)))
    # Temples & Sides
    hair_parts.append(create_box((0.175, 1.67, 0.02), (0.03, 0.09, 0.16)))
    hair_parts.append(create_box((-0.175, 1.67, 0.02), (0.03, 0.09, 0.16)))
    # Back Taper
    hair_parts.append(create_box((0, 1.62, -0.15), (0.18, 0.12, 0.05)))
    v, n, u, f = merge_mesh_components(hair_parts)
    groups.append(("Astronaut_HumanHair", "AstronautHair", v, n, u, f))
    
    # C. Realistic Human Eyes
    eye_parts = []
    eye_parts.append(create_sphere((0.065, 1.64, 0.17), 0.025, rings=6, sectors=8))
    eye_parts.append(create_sphere((-0.065, 1.64, 0.17), 0.025, rings=6, sectors=8))
    v, n, u, f = merge_mesh_components(eye_parts)
    groups.append(("Astronaut_HumanEyes", "AstronautEyes", v, n, u, f))
    
    # D. Toggleable Astronaut Helmet Dome (Can be toggled ON/OFF in gameplay!)
    helmet_parts = []
    helmet_parts.append(create_sphere((0, 1.62, 0.02), 0.285, rings=14, sectors=18))
    helmet_parts.append(create_cylinder((0, 1.38, 0.02), 0.27, 0.29, 0.08, segments=16)) # Neck ring
    helmet_parts.append(create_cylinder((0.29, 1.62, 0.02), 0.05, 0.05, 0.05, segments=8)) # Comms pod
    helmet_parts.append(create_cylinder((-0.29, 1.62, 0.02), 0.05, 0.05, 0.05, segments=8))
    v, n, u, f = merge_mesh_components(helmet_parts)
    groups.append(("Astronaut_HelmetSuit", "AstronautSuit", v, n, u, f))
    
    # E. Reflective Visor Dome
    visor_parts = []
    visor_parts.append(create_sphere((0, 1.62, 0.05), 0.275, rings=10, sectors=14,
                                     phi_range=(math.pi*0.20, math.pi*0.70),
                                     theta_range=(-math.pi*0.40, math.pi*0.40)))
    v, n, u, f = merge_mesh_components(visor_parts)
    groups.append(("Astronaut_Visor", "AstronautVisor", v, n, u, f))
    
    # F. Spacesuit Torso & Limbs
    torso_parts = []
    torso_parts.append(create_box((0, 1.15, 0.02), (0.54, 0.42, 0.34)))
    torso_parts.append(create_cylinder((0, 0.88, 0.01), 0.22, 0.24, 0.24, segments=14))
    torso_parts.append(create_sphere((0.33, 1.28, 0.02), 0.14, rings=8, sectors=10))
    torso_parts.append(create_sphere((-0.33, 1.28, 0.02), 0.14, rings=8, sectors=10))
    torso_parts.append(create_cylinder((0.36, 1.08, 0.05), 0.10, 0.09, 0.32, segments=10))
    torso_parts.append(create_cylinder((-0.36, 1.08, 0.05), 0.10, 0.09, 0.32, segments=10))
    torso_parts.append(create_cylinder((0.36, 0.82, 0.16), 0.09, 0.08, 0.30, segments=10))
    torso_parts.append(create_cylinder((-0.34, 0.84, 0.16), 0.09, 0.08, 0.30, segments=10))
    torso_parts.append(create_box((0.36, 0.68, 0.28), (0.12, 0.10, 0.16))) # Right glove
    torso_parts.append(create_box((-0.32, 0.70, 0.26), (0.12, 0.10, 0.16))) # Left glove
    torso_parts.append(create_cylinder((0.16, 0.54, 0.0), 0.13, 0.11, 0.44, segments=12))
    torso_parts.append(create_cylinder((-0.16, 0.54, 0.0), 0.13, 0.11, 0.44, segments=12))
    torso_parts.append(create_cylinder((0.16, 0.22, 0.01), 0.12, 0.12, 0.38, segments=12))
    torso_parts.append(create_cylinder((-0.16, 0.22, 0.01), 0.12, 0.12, 0.38, segments=12))
    v, n, u, f = merge_mesh_components(torso_parts)
    groups.append(("Astronaut_SuitBody", "AstronautSuit", v, n, u, f))
    
    # G. Dark Armor, Backpack Life-Support & Boots
    armor_parts = []
    armor_parts.append(create_box((0, 0.76, 0.01), (0.50, 0.09, 0.32))) # Belt
    armor_parts.append(create_box((0.24, 0.75, 0.02), (0.08, 0.10, 0.28)))
    armor_parts.append(create_box((-0.24, 0.75, 0.02), (0.08, 0.10, 0.28)))
    armor_parts.append(create_box((0.16, 0.38, 0.12), (0.16, 0.14, 0.06))) # Knee pads
    armor_parts.append(create_box((-0.16, 0.38, 0.12), (0.16, 0.14, 0.06)))
    armor_parts.append(create_box((0.16, 0.06, 0.06), (0.18, 0.13, 0.34))) # Heavy Boots
    armor_parts.append(create_box((-0.16, 0.06, 0.06), (0.18, 0.13, 0.34)))
    armor_parts.append(create_box((0, 1.16, -0.25), (0.46, 0.54, 0.22))) # PLSS frame
    armor_parts.append(create_box((0, 1.44, -0.24), (0.36, 0.08, 0.16)))
    v, n, u, f = merge_mesh_components(armor_parts)
    groups.append(("Astronaut_DarkArmor", "AstronautDarkArmor", v, n, u, f))
    
    # H. Oxygen Cylinders
    tank_parts = []
    tank_parts.append(create_cylinder((-0.13, 1.16, -0.36), 0.075, 0.075, 0.44, segments=12))
    tank_parts.append(create_sphere((-0.13, 1.38, -0.36), 0.075, rings=6, sectors=10))
    tank_parts.append(create_sphere((-0.13, 0.94, -0.36), 0.075, rings=6, sectors=10))
    tank_parts.append(create_cylinder((0.13, 1.16, -0.36), 0.075, 0.075, 0.44, segments=12))
    tank_parts.append(create_sphere((0.13, 1.38, -0.36), 0.075, rings=6, sectors=10))
    tank_parts.append(create_sphere((0.13, 0.94, -0.36), 0.075, rings=6, sectors=10))
    v, n, u, f = merge_mesh_components(tank_parts)
    groups.append(("Astronaut_OxygenTanks", "AstronautTank", v, n, u, f))
    
    # I. LED Telemetry & Visor Light
    glow_parts = []
    glow_parts.append(create_box((0, 1.20, 0.195), (0.20, 0.14, 0.02)))
    glow_parts.append(create_box((-0.14, 1.22, 0.192), (0.04, 0.02, 0.01)))
    glow_parts.append(create_box((-0.14, 1.18, 0.192), (0.04, 0.02, 0.01)))
    glow_parts.append(create_cylinder((0.27, 1.72, 0.19), 0.025, 0.025, 0.02, segments=8))
    v, n, u, f = merge_mesh_components(glow_parts)
    groups.append(("Astronaut_LEDLights", "AstronautGlow", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated realistic astronaut avatar model at {filepath}.")

# =========================================================================
# 2. SIX USABLE WEAPONS (Visible 3D Models)
# =========================================================================

# Weapon 1: Standard Energy Gun (Compact sidearm pistol)
def build_standard_energy_gun_obj(filepath):
    groups = []
    chassis = []
    chassis.append(create_box((0, 0.02, 0.05), (0.05, 0.08, 0.28))) # Slide
    chassis.append(create_box((0, -0.06, -0.05), (0.045, 0.14, 0.08))) # Grip
    chassis.append(create_box((0, -0.02, 0.02), (0.03, 0.04, 0.08))) # Trigger guard
    v, n, u, f = merge_mesh_components(chassis)
    groups.append(("EnergyGun_Chassis", "WeaponChassis", v, n, u, f))
    
    core = []
    core.append(create_cylinder((0, 0.02, 0.04), 0.02, 0.02, 0.18, segments=8,
                                transform_fn=lambda p: (p[0], p[2], p[1]))) # Plasma emitter tube
    core.append(create_box((0, 0.07, 0.02), (0.015, 0.02, 0.08))) # Holographic sight
    v, n, u, f = merge_mesh_components(core)
    groups.append(("EnergyGun_PlasmaCore", "WeaponCorePlasma", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated Standard Energy Gun at {filepath}.")

# Weapon 2: Assault Rifle (Tactical automatic rifle)
def build_assault_rifle_obj(filepath):
    groups = []
    chassis = []
    chassis.append(create_box((0, 0, 0), (0.07, 0.12, 0.52))) # Receiver
    chassis.append(create_box((0, -0.10, -0.12), (0.05, 0.14, 0.08))) # Pistol grip
    chassis.append(create_box((0, 0.02, -0.26), (0.06, 0.11, 0.18))) # Tactical stock
    chassis.append(create_box((0, 0.02, 0.28), (0.06, 0.08, 0.22))) # Barrel shroud handguard
    chassis.append(create_cylinder((0, 0.02, 0.44), 0.02, 0.02, 0.14, segments=8,
                                  transform_fn=lambda p: (p[0], p[2], p[1]))) # Muzzle compensator
    v, n, u, f = merge_mesh_components(chassis)
    groups.append(("AssaultRifle_Chassis", "WeaponChassis", v, n, u, f))
    
    steel = []
    steel.append(create_box((0, -0.12, 0.08), (0.045, 0.18, 0.09))) # Curved magazine
    steel.append(create_box((0, 0.08, 0.02), (0.04, 0.03, 0.32))) # Picatinny top rail
    steel.append(create_box((0, 0.11, -0.04), (0.04, 0.05, 0.12))) # Holographic optic sight
    v, n, u, f = merge_mesh_components(steel)
    groups.append(("AssaultRifle_Steel", "WeaponSteel", v, n, u, f))
    
    plasma = []
    plasma.append(create_box((0, 0.03, 0.14), (0.075, 0.03, 0.12))) # Side heat vent indicators
    v, n, u, f = merge_mesh_components(plasma)
    groups.append(("AssaultRifle_EnergyGlow", "WeaponCorePlasma", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated Assault Rifle at {filepath}.")

# Weapon 3: Heavy Machine Gun (Rotary multi-barrel minigun)
def build_heavy_machine_gun_obj(filepath):
    groups = []
    chassis = []
    chassis.append(create_box((0, 0, -0.10), (0.16, 0.18, 0.42))) # Motor casing / receiver
    chassis.append(create_box((0, 0.15, -0.06), (0.08, 0.12, 0.24))) # Heavy carry handle
    chassis.append(create_box((0, -0.14, -0.22), (0.06, 0.16, 0.08))) # Rear control spade grip
    v, n, u, f = merge_mesh_components(chassis)
    groups.append(("HMG_Chassis", "WeaponChassis", v, n, u, f))
    
    steel = []
    # 4 Rotary Gatling Barrels
    for ang in [0, math.pi*0.5, math.pi, math.pi*1.5]:
        bx = 0.045 * math.cos(ang)
        by = 0.045 * math.sin(ang)
        steel.append(create_cylinder((bx, by, 0.35), 0.016, 0.016, 0.58, segments=8,
                                     transform_fn=lambda p: (p[0], p[2], p[1])))
    steel.append(create_cylinder((0, 0, 0.20), 0.075, 0.075, 0.04, segments=12,
                                transform_fn=lambda p: (p[0], p[2], p[1]))) # Front barrel collar ring
    steel.append(create_cylinder((0, 0, 0.55), 0.075, 0.075, 0.04, segments=12,
                                transform_fn=lambda p: (p[0], p[2], p[1])))
    v, n, u, f = merge_mesh_components(steel)
    groups.append(("HMG_RotaryBarrels", "WeaponSteel", v, n, u, f))
    
    orange = []
    # Large Ammo Drum Magazine
    orange.append(create_cylinder((0, -0.18, -0.04), 0.12, 0.12, 0.18, segments=14))
    orange.append(create_box((0.09, 0, -0.08), (0.03, 0.08, 0.26))) # Heat shield fins
    orange.append(create_box((-0.09, 0, -0.08), (0.03, 0.08, 0.26)))
    v, n, u, f = merge_mesh_components(orange)
    groups.append(("HMG_DrumMag", "WeaponOrange", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated Heavy Machine Gun at {filepath}.")

# Weapon 4: Rocket Launcher (Shoulder-mounted missile tube)
def build_rocket_launcher_obj(filepath):
    groups = []
    chassis = []
    # Main Launch Tube
    chassis.append(create_cylinder((0, 0, 0.10), 0.085, 0.085, 0.88, segments=14,
                                  transform_fn=lambda p: (p[0], p[2], p[1])))
    # Rear exhaust bell
    chassis.append(create_cylinder((0, 0, -0.38), 0.11, 0.085, 0.14, segments=12,
                                  transform_fn=lambda p: (p[0], p[2], p[1])))
    chassis.append(create_box((0, -0.14, 0.08), (0.05, 0.16, 0.08))) # Forward grip
    chassis.append(create_box((0, -0.14, -0.14), (0.05, 0.16, 0.08))) # Rear grip
    chassis.append(create_box((0, -0.08, -0.22), (0.12, 0.07, 0.18))) # Padded shoulder rest
    v, n, u, f = merge_mesh_components(chassis)
    groups.append(("RocketLauncher_Body", "WeaponRocket", v, n, u, f))
    
    optics = []
    # Digital target computer optic sensor on side
    optics.append(create_box((0.11, 0.06, 0.12), (0.08, 0.09, 0.16)))
    optics.append(create_cylinder((0.11, 0.06, 0.21), 0.03, 0.03, 0.04, segments=8,
                                 transform_fn=lambda p: (p[0], p[2], p[1]))) # Optical lens
    v, n, u, f = merge_mesh_components(optics)
    groups.append(("RocketLauncher_Optics", "WeaponChassis", v, n, u, f))
    
    warhead = []
    # Loaded Rocket Warhead in muzzle
    warhead.append(create_sphere((0, 0, 0.54), 0.075, rings=8, sectors=12,
                                transform_fn=lambda p: (p[0], p[1], (p[2]-0.54)*1.4 + 0.54)))
    v, n, u, f = merge_mesh_components(warhead)
    groups.append(("RocketLauncher_Warhead", "WeaponOrange", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated Rocket Launcher at {filepath}.")

# Weapon 5: Grenade Launcher (Semi-auto 6-round revolving launcher)
def build_grenade_launcher_obj(filepath):
    groups = []
    chassis = []
    chassis.append(create_box((0, 0, -0.12), (0.08, 0.14, 0.34))) # Frame
    chassis.append(create_box((0, -0.12, -0.20), (0.05, 0.15, 0.08))) # Grip
    chassis.append(create_box((0, -0.04, -0.34), (0.06, 0.10, 0.22))) # Folding stock
    # Wide-bore launch barrel
    chassis.append(create_cylinder((0, 0.04, 0.26), 0.055, 0.055, 0.42, segments=12,
                                  transform_fn=lambda p: (p[0], p[2], p[1])))
    v, n, u, f = merge_mesh_components(chassis)
    groups.append(("GrenadeLauncher_Chassis", "WeaponSteel", v, n, u, f))
    
    cylinder_parts = []
    # Revolving 6-round Drum
    cylinder_parts.append(create_cylinder((0, 0.02, -0.02), 0.11, 0.11, 0.22, segments=12,
                                          transform_fn=lambda p: (p[0], p[2], p[1])))
    for ang in range(6):
        a = (ang / 6.0) * math.pi * 2.0
        gx = 0.06 * math.cos(a)
        gy = 0.02 + 0.06 * math.sin(a)
        cylinder_parts.append(create_cylinder((gx, gy, 0.09), 0.022, 0.022, 0.04, segments=8,
                                              transform_fn=lambda p: (p[0], p[2], p[1])))
    v, n, u, f = merge_mesh_components(cylinder_parts)
    groups.append(("GrenadeLauncher_Drum", "WeaponOrange", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated Grenade Launcher at {filepath}.")

# Weapon 6: Hand Grenade (Futuristic throwable explosive grenade)
def build_hand_grenade_obj(filepath):
    groups = []
    body = []
    # Segmented fragmentation sphere
    body.append(create_sphere((0, 0, 0), 0.065, rings=8, sectors=10))
    body.append(create_cylinder((0, 0.06, 0), 0.035, 0.04, 0.05, segments=8)) # Neck
    v, n, u, f = merge_mesh_components(body)
    groups.append(("Grenade_Body", "WeaponGrenade", v, n, u, f))
    
    steel = []
    steel.append(create_box((0.02, 0.08, 0), (0.02, 0.06, 0.02))) # Fuse top
    steel.append(create_box((0.04, 0.04, 0), (0.015, 0.08, 0.02))) # Safety spoon lever
    steel.append(create_cylinder((-0.03, 0.09, 0), 0.02, 0.02, 0.008, segments=8,
                                 transform_fn=lambda p: (p[0], p[2], p[1]))) # Pull ring
    v, n, u, f = merge_mesh_components(steel)
    groups.append(("Grenade_LeverRing", "WeaponSteel", v, n, u, f))
    
    glow = []
    # Blinking Central Armed LED Indicator
    glow.append(create_cylinder((0, 0, 0), 0.067, 0.067, 0.018, segments=10))
    v, n, u, f = merge_mesh_components(glow)
    groups.append(("Grenade_GlowRing", "WeaponCorePlasma", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated Hand Grenade at {filepath}.")

# =========================================================================
# 3. ALIEN BOSS: KEPLER LEVIATHAN (Colossal Dread Behemoth)
# =========================================================================
def build_alien_leviathan_boss_obj(filepath):
    groups = []
    
    # 1. Colossal Armored Carapace & Spines (Scale ~3.5x human)
    carapace_parts = []
    # Massive Armored Thorax
    carapace_parts.append(create_sphere((0, 2.6, 0), 1.60, rings=12, sectors=18,
                                        transform_fn=lambda p: (p[0]*1.25, p[1]*1.05, p[2]*1.55)))
    # Triple-Layered Heavy Shoulder Armor Plates
    carapace_parts.append(create_box((1.65, 3.10, 0.20), (0.90, 0.70, 1.10)))
    carapace_parts.append(create_box((-1.65, 3.10, 0.20), (0.90, 0.70, 1.10)))
    carapace_parts.append(create_box((1.85, 3.45, 0.15), (0.65, 0.55, 0.85)))
    carapace_parts.append(create_box((-1.85, 3.45, 0.15), (0.65, 0.55, 0.85)))
    
    # Horned Ramming Crest / Dread Crown
    carapace_parts.append(create_box((0, 3.40, 1.45), (1.50, 0.85, 1.10)))
    carapace_parts.append(create_box((0.75, 4.05, 1.35), (0.35, 0.95, 0.40))) # Right Horn
    carapace_parts.append(create_box((-0.75, 4.05, 1.35), (0.35, 0.95, 0.40))) # Left Horn
    carapace_parts.append(create_box((0, 4.25, 1.25), (0.45, 1.10, 0.45))) # Center Horn
    
    # Dorsal Spine Ridge (5 massive sharp dorsal plates)
    for i in range(5):
        zp = -0.90 + i * 0.55
        carapace_parts.append(create_box((0, 3.75 + (2-abs(i-2))*0.25, zp), (0.22, 0.85 + (2-abs(i-2))*0.35, 0.35)))
    
    # 4 Colossal Pillar Legs
    for lx, lz in [(1.35, 0.90), (-1.35, 0.90), (1.45, -0.90), (-1.45, -0.90)]:
        carapace_parts.append(create_cylinder((lx, 1.70, lz), 0.42, 0.48, 1.90, segments=12))
        carapace_parts.append(create_cylinder((lx, 0.55, lz), 0.46, 0.58, 1.10, segments=12))
        carapace_parts.append(create_box((lx, 0.15, lz + 0.20), (0.85, 0.45, 1.10))) # Crusher Hoof
        
    # Gaping Double Jaws
    carapace_parts.append(create_box((0, 2.50, 2.30), (0.95, 0.65, 0.95))) # Upper Jaw
    carapace_parts.append(create_box((0, 2.05, 2.15), (0.85, 0.45, 0.85))) # Lower Jaw
    v, n, u, f = merge_mesh_components(carapace_parts)
    groups.append(("Boss_Carapace", "BossCarapace", v, n, u, f))
    
    # 2. Glowing Fiery Crimson Eyes Cluster
    eyes_parts = []
    # 6 Glowing Eyes
    eyes_parts.append(create_sphere((0.45, 3.10, 2.05), 0.18, rings=6, sectors=8))
    eyes_parts.append(create_sphere((-0.45, 3.10, 2.05), 0.18, rings=6, sectors=8))
    eyes_parts.append(create_sphere((0.68, 2.95, 1.85), 0.15, rings=6, sectors=8))
    eyes_parts.append(create_sphere((-0.68, 2.95, 1.85), 0.15, rings=6, sectors=8))
    eyes_parts.append(create_sphere((0.25, 3.35, 2.15), 0.13, rings=6, sectors=8))
    eyes_parts.append(create_sphere((-0.25, 3.35, 2.15), 0.13, rings=6, sectors=8))
    v, n, u, f = merge_mesh_components(eyes_parts)
    groups.append(("Boss_GlowingEyes", "BossEyes", v, n, u, f))
    
    # 3. Bio-Luminescent Organ Sac & Plasma Nodes (Glowing Magenta/Purple)
    core_parts = []
    # Huge Ventral Heart Sac (Vulnerable weak point!)
    core_parts.append(create_sphere((0, 2.10, -0.70), 0.95, rings=10, sectors=14))
    # Dorsal Plasma Channels
    for i in range(4):
        core_parts.append(create_box((0.55, 3.20 - i*0.25, -0.40 + i*0.45), (0.12, 0.14, 0.45)))
        core_parts.append(create_box((-0.55, 3.20 - i*0.25, -0.40 + i*0.45), (0.12, 0.14, 0.45)))
    v, n, u, f = merge_mesh_components(core_parts)
    groups.append(("Boss_BioPlasmaCore", "BossCoreGlow", v, n, u, f))
    
    # 4. Giant Crusher Claws & Obsidian Teeth
    claw_parts = []
    # 2 Colossal Front Crusher Scythe Arms
    for sign in [1, -1]:
        # Upper arm
        claw_parts.append(create_cylinder((sign*1.85, 2.60, 1.25), 0.35, 0.40, 1.45, segments=10))
        # Forearm blade
        claw_parts.append(create_box((sign*1.75, 1.80, 2.10), (0.24, 0.65, 1.30)))
        # Scythe Blade Tip
        claw_parts.append(create_box((sign*1.65, 1.25, 2.85), (0.16, 0.55, 1.10)))
        
    # Massive Fangs
    for t in range(6):
        claw_parts.append(create_box((-0.35 + t*0.14, 2.35, 2.40), (0.06, 0.22, 0.08)))
        claw_parts.append(create_box((-0.35 + t*0.14, 2.20, 2.35), (0.06, 0.22, 0.08)))
    v, n, u, f = merge_mesh_components(claw_parts)
    groups.append(("Boss_CrusherScythes", "AlienClaws", v, n, u, f))
    
    write_obj_file(filepath, groups)
    print(f"Generated Colossal Alien Leviathan Boss at {filepath}.")

if __name__ == '__main__':
    dirs = [
        r"c:\Users\tusha\OneDrive\Desktop\space exploration\Assets\QuantumVerse\Models",
        r"c:\Users\tusha\OneDrive\Desktop\space exploration\Assets\QuantumVerse\Resources\Models"
    ]
    
    for base_dir in dirs:
        # 1. Astronaut Avatar with Human Face, Hair, and Toggleable Helmet
        build_astronaut_obj(os.path.join(base_dir, "Astronaut", "Astronaut.obj"))
        
        # 2. All 6 Usable 3D Weapons
        build_standard_energy_gun_obj(os.path.join(base_dir, "Weapon", "StandardEnergyGun.obj"))
        build_assault_rifle_obj(os.path.join(base_dir, "Weapon", "AssaultRifle.obj"))
        build_heavy_machine_gun_obj(os.path.join(base_dir, "Weapon", "HeavyMachineGun.obj"))
        build_rocket_launcher_obj(os.path.join(base_dir, "Weapon", "RocketLauncher.obj"))
        build_grenade_launcher_obj(os.path.join(base_dir, "Weapon", "GrenadeLauncher.obj"))
        build_hand_grenade_obj(os.path.join(base_dir, "Weapon", "HandGrenade.obj"))
        build_assault_rifle_obj(os.path.join(base_dir, "Weapon", "EnergyRifle.obj"))
        
        # 3. Boss
        build_alien_leviathan_boss_obj(os.path.join(base_dir, "Aliens", "AlienLeviathanBoss.obj"))
    
    print("All 3D assets generated in Models/ and Resources/Models/ successfully!")
