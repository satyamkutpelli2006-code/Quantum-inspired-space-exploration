import os

def create_urp_material(name, base_color, emission_color=(0,0,0,1), metallic=0.0, smoothness=0.5):
    r, g, b, a = base_color
    er, eg, eb, ea = emission_color
    
    mat_content = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Shader: {{fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap:
    RenderType: Opaque
  disabledShaderPasses:
  - MOTIONVECTORS
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _BaseMap:
        m_Texture: {{fileID: 0}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    - _BumpMap:
        m_Texture: {{fileID: 0}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    - _EmissionMap:
        m_Texture: {{fileID: 0}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints: []
    m_Floats:
    - _AddPrecomputedVelocity: 0
    - _AlphaClip: 0
    - _AlphaToMask: 0
    - _Blend: 0
    - _BlendModePreserveSpecular: 1
    - _BumpScale: 1
    - _Cull: 2
    - _Cutoff: 0.5
    - _DstBlend: 0
    - _DstBlendAlpha: 0
    - _EnvironmentReflections: 1
    - _Metallic: {metallic:.3f}
    - _OcclusionStrength: 1
    - _QueueOffset: 0
    - _ReceiveShadows: 1
    - _Smoothness: {smoothness:.3f}
    - _SpecularHighlights: 1
    - _SrcBlend: 1
    - _SrcBlendAlpha: 1
    - _Surface: 0
    - _WorkflowMode: 1
    - _ZWrite: 1
    m_Colors:
    - _BaseColor: {{r: {r:.4f}, g: {g:.4f}, b: {b:.4f}, a: {a:.4f}}}
    - _Color: {{r: {r:.4f}, g: {g:.4f}, b: {b:.4f}, a: {a:.4f}}}
    - _EmissionColor: {{r: {er:.4f}, g: {eg:.4f}, b: {eb:.4f}, a: {ea:.4f}}}
    - _SpecColor: {{r: 0.2, g: 0.2, b: 0.2, a: 1}}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
--- !u!114 &3125557166757506456
MonoBehaviour:
  m_ObjectHideFlags: 11
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: d0353a89b1f911e48b9e16bdc9f2e058, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Unity.RenderPipelines.Universal.Editor::UnityEditor.Rendering.Universal.AssetVersion
  version: 10
"""
    return mat_content

materials = [
    # Astronaut Materials
    ("AstronautSuit", (0.86, 0.89, 0.94, 1.0), (0, 0, 0, 1), 0.15, 0.65),
    ("AstronautVisor", (0.98, 0.76, 0.18, 1.0), (0.35, 0.24, 0.04, 1), 0.95, 0.98),
    ("AstronautDarkArmor", (0.12, 0.14, 0.18, 1.0), (0, 0, 0, 1), 0.65, 0.60),
    ("AstronautGlow", (0.15, 0.85, 1.0, 1.0), (0.4, 2.5, 3.5, 1), 0.10, 0.90),
    ("AstronautTank", (0.72, 0.76, 0.82, 1.0), (0, 0, 0, 1), 0.85, 0.85),
    ("AstronautSkin", (0.78, 0.58, 0.46, 1.0), (0, 0, 0, 1), 0.05, 0.38),
    ("AstronautHair", (0.10, 0.08, 0.07, 1.0), (0, 0, 0, 1), 0.08, 0.22),
    ("AstronautEyes", (0.18, 0.42, 0.65, 1.0), (0, 0, 0, 1), 0.40, 0.95),
    
    # Weapon Materials
    ("WeaponChassis", (0.14, 0.16, 0.20, 1.0), (0, 0, 0, 1), 0.85, 0.75),
    ("WeaponCorePlasma", (0.10, 0.92, 1.0, 1.0), (0.5, 3.2, 4.0, 1), 0.20, 0.95),
    ("WeaponSteel", (0.28, 0.30, 0.34, 1.0), (0, 0, 0, 1), 0.90, 0.80),
    ("WeaponOrange", (0.92, 0.42, 0.08, 1.0), (0.8, 0.3, 0.05, 1), 0.50, 0.70),
    ("WeaponRocket", (0.20, 0.24, 0.18, 1.0), (0, 0, 0, 1), 0.60, 0.55),
    ("WeaponGrenade", (0.18, 0.20, 0.16, 1.0), (0.2, 1.8, 0.2, 1), 0.70, 0.65),
    
    # Alien & Boss Materials
    ("AlienChitin", (0.07, 0.05, 0.11, 1.0), (0.02, 0.01, 0.03, 1), 0.35, 0.78),
    ("AlienVeins", (0.85, 0.10, 0.35, 1.0), (3.5, 0.3, 1.2, 1), 0.10, 0.85),
    ("AlienEyes", (1.0, 0.82, 0.05, 1.0), (4.0, 3.0, 0.1, 1), 0.20, 0.95),
    ("AlienClaws", (0.03, 0.03, 0.04, 1.0), (0, 0, 0, 1), 0.50, 0.90),
    ("BossCarapace", (0.05, 0.04, 0.08, 1.0), (0.05, 0.01, 0.08, 1), 0.75, 0.88),
    ("BossEyes", (1.0, 0.15, 0.05, 1.0), (5.0, 0.8, 0.2, 1), 0.20, 0.98),
    ("BossCoreGlow", (0.85, 0.05, 0.95, 1.0), (4.5, 0.3, 5.0, 1), 0.10, 0.92),
    
    # Environment & Biome Materials
    ("SnowGround", (0.92, 0.95, 1.0, 1.0), (0, 0, 0, 1), 0.10, 0.82),
    ("IceCrystal", (0.45, 0.88, 0.98, 0.9), (0.8, 2.2, 3.0, 1), 0.30, 0.96),
    ("RuinsMetal", (0.18, 0.20, 0.25, 1.0), (0, 0, 0, 1), 0.88, 0.65),
    ("FacilityConsole", (0.10, 0.12, 0.16, 1.0), (0.2, 1.2, 2.4, 1), 0.50, 0.80),
]

target_dir = r"c:\Users\tusha\OneDrive\Desktop\space exploration\Assets\QuantumVerse\Materials"
for name, base, emiss, metal, smooth in materials:
    path = os.path.join(target_dir, f"{name}.mat")
    content = create_urp_material(name, base, emiss, metal, smooth)
    with open(path, "w") as f:
        f.write(content)
    print(f"Created material: {name}.mat")
