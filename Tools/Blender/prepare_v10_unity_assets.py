#!/usr/bin/env python3
"""
Generates deterministic 32-hex GUID .meta files, 2 Shared Atlas CozyLowPolyToon .mat files
(Mat_Stage1_V10_EnvAtlas.mat + Mat_Stage1_V10_LandmarkAtlas.mat) + Mat_V10_CreekWater.mat,
and Rule-6 PF_V10_*.prefab files for all 26 V10.0 3D assets.
Removes individual per-asset V10 materials/albedos from Assets/ to crush WebGL Batches <= 50 & bundle size!
"""

import hashlib
import json
import re
from pathlib import Path

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
ASSETS = REPO / "Project/Assets"
MODELS_DIR = ASSETS / "_Game/Art/Models/Stage1"
MATS_DIR = ASSETS / "_Game/Art/Materials/Stage1"
PREFABS_DIR = ASSETS / "_Game/Prefabs/Stage1"
TEX_ENV_DIR = ASSETS / "_Game/Art/Textures/Environment"
SHADERS_DIR = ASSETS / "_Game/Art/Shaders"
GUID_MAP_OUT = REPO / "Tools/Blender/v10_asset_guids.json"

COZY_TOON_SHADER_GUID = "e0f70bb57f66ff546ba7036b2b08e950"
FBX_ROOT_TF_ID = -8679921383154817045
FBX_ROOT_GO_ID = 919132149155446097


def make_guid(key: str) -> str:
    return hashlib.md5(f"cozy_mow_v10::{key}".encode("utf-8")).hexdigest()


def make_file_id(key: str) -> int:
    h = int(hashlib.md5(f"fid::{key}".encode("utf-8")).hexdigest()[:15], 16)
    return 100000000000000 + (h % 800000000000000)


# (id, atlas_group, face_south_in_prefab)
V10_ASSETS = [
    ("V10_Canteen_Lv1",     "Landmark", True),
    ("V10_Canteen_Lv2",     "Landmark", True),
    ("V10_Canteen_Lv3",     "Landmark", True),
    ("V10_Canteen_Lv4",     "Landmark", True),
    ("V10_Blacksmith",      "Landmark", True),
    ("V10_Sawmill",         "Landmark", True),
    ("V10_Waterwheel",      "Landmark", False),
    ("V10_WishingWell",     "Landmark", False),
    ("V10_ShopShelter",     "Landmark", True),
    ("V10_WoodBridge",      "Env",      False),
    ("V10_Stage2Arch",      "Env",      False),
    ("V10_CreekBanks",      "Env",      False),
    ("V10_Pallet",          "Env",      False),
    ("V10_Crop_Wheat",      "Env",      False),
    ("V10_Crop_Clover",     "Env",      False),
    ("V10_Crop_Alfalfa",    "Env",      False),
    ("V10_WildRockCluster", "Env",      False),
    ("V10_WildBush",        "Env",      False),
    ("V10_PineTree",        "Env",      False),
    ("V10_AppleTree",       "Env",      False),
    ("V10_FenceSeg_White",  "Env",      False),
    ("V10_FenceSeg_Wood",   "Env",      False),
    ("V10_PadRing",         "Env",      False),
    ("V10_SlotFrame",       "Env",      False),
    ("V10_CashZone",        "Env",      False),
]


def write_png_meta(png_path: Path, guid: str, max_size: int = 1024, clamp: bool = True):
    wrap = 1 if clamp else 0
    txt = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 15
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  webStreaming: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {max_size}
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 4
    mipBias: 0
    wrapU: {wrap}
    wrapV: {wrap}
    wrapW: {wrap}
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {max_size}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 3
    buildTarget: WebGL
    maxTextureSize: {max_size}
    resizeAlgorithm: 0
    textureFormat: 48
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 1
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    (png_path.with_suffix(png_path.suffix + ".meta")).write_text(txt, encoding="utf-8", newline="\n")


def write_shader_meta(shader_path: Path, guid: str):
    txt = f"""fileFormatVersion: 2
guid: {guid}
ShaderImporter:
  externalObjects: {{}}
  defaultTextures: []
  nonModifiableTextures: []
  preprocessorOverride: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    (shader_path.with_suffix(shader_path.suffix + ".meta")).write_text(txt, encoding="utf-8", newline="\n")


def write_native_meta(asset_path: Path, guid: str):
    txt = f"""fileFormatVersion: 2
guid: {guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 2100000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    (asset_path.with_suffix(asset_path.suffix + ".meta")).write_text(txt, encoding="utf-8", newline="\n")


def write_prefab_meta(prefab_path: Path, guid: str):
    txt = f"""fileFormatVersion: 2
guid: {guid}
PrefabImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    (prefab_path.with_suffix(prefab_path.suffix + ".meta")).write_text(txt, encoding="utf-8", newline="\n")


def write_toon_mat(mat_path: Path, mat_name: str, tex_guid: str):
    txt = f"""%YAML 1.1
%TAG !u! tag:yousandi.cn,2023:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {mat_name}
  m_Shader: {{fileID: 4800000, guid: {COZY_TOON_SHADER_GUID}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _BaseMap:
        m_Texture: {{fileID: 2800000, guid: {tex_guid}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints: []
    m_Floats:
    - _ContactAOHeight: 0.25
    - _ContactAOStrength: 0.08
    - _EnableRim: 0
    - _RimPower: 3.5
    - _RimStrength: 0.14
    - _ShadowSmoothness: 0.16
    - _ShadowThreshold: 0.44
    - _TopLightStrength: 0.14
    m_Colors:
    - _BaseColor: {{r: 1, g: 1, b: 1, a: 1}}
    - _RimColor: {{r: 1, g: 0.973, b: 0.91, a: 1}}
    - _ShadowColor: {{r: 0.62, g: 0.651, b: 0.784, a: 1}}
    - _TopLightColor: {{r: 1, g: 0.978, b: 0.925, a: 1}}
  m_BuildTextureStacks: []
"""
    mat_path.write_text(txt, encoding="utf-8", newline="\n")


def write_water_mat(mat_path: Path, shader_guid: str):
    txt = f"""%YAML 1.1
%TAG !u! tag:yousandi.cn,2023:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: Mat_V10_CreekWater
  m_Shader: {{fileID: 4800000, guid: {shader_guid}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs: []
    m_Ints: []
    m_Floats:
    - _BankFoam: 0.11
    - _FlowSpeed: 0.72
    - _RippleScale: 1.65
    - _WaveAmp: 0.018
    m_Colors:
    - _DeepColor: {{r: 0.18, g: 0.56, b: 0.82, a: 1}}
    - _FoamColor: {{r: 0.94, g: 0.99, b: 1, a: 1}}
    - _GlintColor: {{r: 0.64, g: 0.92, b: 0.99, a: 1}}
    - _ShadowTint: {{r: 0.44, g: 0.58, b: 0.82, a: 1}}
    - _ShallowColor: {{r: 0.36, g: 0.82, b: 0.92, a: 1}}
    - _WheelPos: {{r: 3.6, g: 0, b: -1.55, a: 1.95}}
  m_BuildTextureStacks: []
"""
    mat_path.write_text(txt, encoding="utf-8", newline="\n")


def write_fbx_meta(fbx_path: Path, fbx_guid: str, mat_slot_name: str, mat_guid: str):
    txt = f"""fileFormatVersion: 2
guid: {fbx_guid}
ModelImporter:
  serializedVersion: 22361
  internalIDToNameTable: []
  externalObjects:
  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {mat_slot_name}
    second: {{fileID: 2100000, guid: {mat_guid}, type: 2}}
  materials:
    materialImportMode: 1
    materialName: 0
    materialSearch: 1
    materialLocation: 1
  animations:
    legacyGenerateAnimations: 4
    bakeSimulation: 0
    resampleCurves: 1
    optimizeGameObjects: 0
    removeConstantScaleCurves: 0
    motionNodeName: 
    rigImportErrors: 
    rigImportWarnings: 
    animationImportErrors: 
    animationImportWarnings: 
    animationRetargetingWarnings: 
    animationDoRetargetingWarnings: 0
    importAnimatedCustomProperties: 0
    importConstraints: 0
    animationCompression: 1
    aCLCompressionLevel: 3
    aCLCurvePrecision: 0.01
    aCLFastSampleMode: 1
    animationRotationError: 0.5
    animationPositionError: 0.5
    animationScaleError: 0.5
    animationWrapMode: 0
    extraExposedTransformPaths: []
    extraUserProperties: []
    clipAnimations: []
    isReadable: 0
  meshes:
    lODScreenPercentages: []
    globalScale: 1
    meshCompression: 0
    addColliders: 0
    useSRGBMaterialColor: 1
    sortHierarchyByName: 1
    importPhysicalCameras: 1
    importVisibility: 1
    importBlendShapes: 1
    importCameras: 0
    importLights: 0
    nodeNameCollisionStrategy: 1
    fileIdsGeneration: 2
    swapUVChannels: 0
    generateSecondaryUV: 0
    useFileUnits: 1
    keepQuads: 0
    weldVertices: 1
    bakeAxisConversion: 1
    preserveHierarchy: 0
    skinWeightsMode: 0
    maxBonesPerVertex: 4
    minBoneWeight: 0.001
    optimizeBones: 1
    meshOptimizationFlags: -1
    indexFormat: 0
  tangentSpace:
    normalSmoothAngle: 60
    normalImportMode: 0
    tangentImportMode: 3
    normalCalculationMode: 4
    legacyComputeAllNormalsFromSmoothingGroupsWhenMeshHasBlendShapes: 0
    blendShapeNormalImportMode: 1
    normalSmoothingSource: 0
  referencedClips: []
  importAnimation: 0
  overrideDefaultPose: 0
  humanDescription:
    serializedVersion: 3
    human: []
    skeleton: []
    namedPoseList:
    - name: Default
      skeleton: []
    armTwist: 0.5
    foreArmTwist: 0.5
    upperLegTwist: 0.5
    legTwist: 0.5
    armStretch: 0.05
    legStretch: 0.05
    feetSpacing: 0
    globalScale: 1
    rootMotionBoneName: 
    defaultPoseIndex: -1
    hasTranslationDoF: 0
    hasExtraRoot: 0
    skeletonHasParents: 1
  lastHumanDescriptionAvatarSource: {{instanceID: 0}}
  autoGenerateAvatarMappingIfUnspecified: 1
  animationType: 0
  humanoidOversampling: 1
  avatarSetup: 0
  addHumanoidExtraRootOnlyWhenUsingAvatar: 1
  importBlendShapeDeformPercent: 1
  remapMaterialsIfMaterialImportModeIsNone: 0
  additionalBone: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    (fbx_path.with_suffix(fbx_path.suffix + ".meta")).write_text(txt, encoding="utf-8", newline="\n")


def write_prefab(prefab_path: Path, prefab_name: str, fbx_guid: str, face_south: bool):
    # All V10 prefabs stay on Layer 0 (Default) so Cycles Self-AO shines cleanly & Outline pass doesn't double Tris!
    go_id = make_file_id(f"{prefab_name}_go")
    tf_id = make_file_id(f"{prefab_name}_tf")
    pi_id = make_file_id(f"{prefab_name}_pi")
    st_id = make_file_id(f"{prefab_name}_st")
    ry = 1 if face_south else 0
    rw = 0 if face_south else 1
    ey = 180 if face_south else 0
    txt = f"""%YAML 1.1
%TAG !u! tag:yousandi.cn,2023:
--- !u!1 &{go_id}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 7
  m_Component:
  - component: {{fileID: {tf_id}}}
  m_Layer: 0
  m_HasEditorInfo: 1
  m_Name: {prefab_name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{tf_id}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:
  - {{fileID: {st_id}}}
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!1001 &{pi_id}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {{fileID: {tf_id}}}
    m_Modifications:
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalPosition.x
      value: 0
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalPosition.y
      value: 0
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalPosition.z
      value: 0
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalRotation.w
      value: {rw}
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalRotation.x
      value: 0
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalRotation.y
      value: {ry}
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalRotation.z
      value: 0
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalEulerAnglesHint.x
      value: 0
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalEulerAnglesHint.y
      value: {ey}
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_LocalEulerAnglesHint.z
      value: 0
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_GO_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_Name
      value: Model
      objectReference: {{fileID: 0}}
    - target: {{fileID: {FBX_ROOT_GO_ID}, guid: {fbx_guid}, type: 3}}
      propertyPath: m_Layer
      value: 0
      objectReference: {{fileID: 0}}
    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {fbx_guid}, type: 3}}
--- !u!4 &{st_id} stripped
Transform:
  m_CorrespondingSourceObject: {{fileID: {FBX_ROOT_TF_ID}, guid: {fbx_guid}, type: 3}}
  m_PrefabInstance: {{fileID: {pi_id}}}
  m_PrefabAsset: {{fileID: 0}}
"""
    prefab_path.write_text(txt, encoding="utf-8", newline="\n")
    return go_id, tf_id


def main():
    guids = {}

    # 1. Macro Albedo V10 PNG meta + Mat_S1_DynamicGround.mat
    macro_png = TEX_ENV_DIR / "T_Map_MacroAlbedo_V10.png"
    macro_guid = make_guid("T_Map_MacroAlbedo_V10.png")
    write_png_meta(macro_png, macro_guid, max_size=2048, clamp=True)
    guids["T_Map_MacroAlbedo_V10"] = macro_guid

    dyn_mat_path = MATS_DIR / "Mat_S1_DynamicGround.mat"
    dm = dyn_mat_path.read_text(encoding="utf-8")
    dm = re.sub(
        r"(- _BaseMap:\s*\n\s*m_Texture: \{fileID: 2800000, guid: )[a-f0-9]+(, type: 3\}\s*\n\s*m_Scale: \{x: )[^}]+(\}\s*\n\s*m_Offset: \{x: )[^}]+(\})",
        rf"\g<1>{macro_guid}\g<2>1, y: 1\g<3>0, y: 0\g<4>",
        dm,
    )
    dm = re.sub(r"- _ChickenRect: \{[^}]+\}", "- _ChickenRect: {r: 11.2, g: -20.5, b: 2.55, a: 1.95}", dm)
    dm = re.sub(r"- _SheepRect: \{[^}]+\}",   "- _SheepRect: {r: 0, g: 0, b: 0, a: 0}", dm)
    dm = re.sub(r"- _CowRect: \{[^}]+\}",     "- _CowRect: {r: 0, g: 0, b: 0, a: 0}", dm)
    dyn_mat_path.write_text(dm, encoding="utf-8", newline="\n")

    # 2. Two Shared Atlas Textures & Materials (EnvAtlas + LandmarkAtlas -> 2 Materials for ALL 25 V10 meshes!)
    atlas_mats = {}
    for grp in ("Env", "Landmark"):
        tex_name = f"V10_{grp}Atlas_Albedo.png"
        mat_name = f"Mat_Stage1_V10_{grp}Atlas"
        slot_name = f"Mat_V10_{grp}Atlas"
        tex_path = MODELS_DIR / tex_name
        mat_path = MATS_DIR / f"{mat_name}.mat"
        tex_guid = make_guid(tex_name)
        mat_guid = make_guid(f"{mat_name}.mat")
        write_png_meta(tex_path, tex_guid, max_size=1024, clamp=True)
        write_toon_mat(mat_path, mat_name, tex_guid)
        write_native_meta(mat_path, mat_guid)
        atlas_mats[grp] = (slot_name, mat_guid)
        print(f"[ATLAS MAT] {mat_name} -> {tex_name} ({tex_guid})")

    # 3. Creek Water shader, material, FBX meta & prefab
    water_shader = SHADERS_DIR / "CozyRanch_CreekWater.shader"
    water_shader_guid = make_guid("CozyRanch_CreekWater.shader")
    write_shader_meta(water_shader, water_shader_guid)

    water_mat = MATS_DIR / "Mat_V10_CreekWater.mat"
    water_mat_guid = make_guid("Mat_V10_CreekWater.mat")
    write_water_mat(water_mat, water_shader_guid)
    write_native_meta(water_mat, water_mat_guid)

    water_fbx = MODELS_DIR / "V10_CreekWater.fbx"
    water_fbx_guid = make_guid("V10_CreekWater.fbx")
    write_fbx_meta(water_fbx, water_fbx_guid, "Mat_V10_CreekWater", water_mat_guid)

    water_pf = PREFABS_DIR / "PF_V10_CreekWater.prefab"
    water_pf_guid = make_guid("PF_V10_CreekWater.prefab")
    w_go, w_tf = write_prefab(water_pf, "PF_V10_CreekWater", water_fbx_guid, face_south=False)
    write_prefab_meta(water_pf, water_pf_guid)
    guids["PF_V10_CreekWater"] = {"prefab_guid": water_pf_guid, "root_go_id": w_go, "root_tf_id": w_tf, "fbx_guid": water_fbx_guid, "mat_guid": water_mat_guid}

    # 4. Bind all 25 Toon V10 FBX models to their shared Atlas Material & clean up redundant per-asset mats/albedos
    for aid, grp, face_south in V10_ASSETS:
        fbx_path = MODELS_DIR / f"{aid}.fbx"
        pf_name = f"PF_{aid}"
        pf_path = PREFABS_DIR / f"{pf_name}.prefab"
        slot_name, mat_guid = atlas_mats[grp]

        fbx_guid = make_guid(f"{aid}.fbx")
        pf_guid = make_guid(f"{pf_name}.prefab")

        write_fbx_meta(fbx_path, fbx_guid, slot_name, mat_guid)
        go_id, tf_id = write_prefab(pf_path, pf_name, fbx_guid, face_south=face_south)
        write_prefab_meta(pf_path, pf_guid)

        # Clean up individual superseded .mat and _Albedo.png from Assets/ (raw backups remain in Tools/Blender/RawAlbedoBackup!)
        for old_f in [
            MATS_DIR / f"Mat_Stage1_{aid}.mat",
            MATS_DIR / f"Mat_Stage1_{aid}.mat.meta",
            MODELS_DIR / f"{aid}_Albedo.png",
            MODELS_DIR / f"{aid}_Albedo.png.meta",
        ]:
            if old_f.exists():
                old_f.unlink()

        guids[pf_name] = {
            "prefab_guid": pf_guid,
            "root_go_id": go_id,
            "root_tf_id": tf_id,
            "fbx_guid": fbx_guid,
            "mat_guid": mat_guid,
        }

    GUID_MAP_OUT.write_text(json.dumps(guids, indent=2), encoding="utf-8", newline="\n")
    print(f"[DONE] Bound {len(V10_ASSETS)} V10 prefabs to 2 shared Atlas Materials + CreekWater!")


if __name__ == "__main__":
    main()
