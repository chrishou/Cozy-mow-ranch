# -*- coding: utf-8 -*-
"""生成真正的 Unity SpriteAtlas 资产 UI_Atlas_Main（Resources/Jelly/ 下，可 Resources.Load），
包含 Style2_Jelly 25 张切图的 sprite 引用（fileID 21300000 + 各 PNG meta 的 GUID）。
"""
import base64, hashlib, os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(ROOT, 'Project/Assets/_Game/Art/UI/Style2_Jelly')
OUT = os.path.join(ROOT, 'Project/Assets/_Game/Resources/Jelly')

def guid_for(name):
    return base64.b64encode(hashlib.sha256(('Style2Jelly:' + name).encode()).digest()).decode()

SPRITES = []
for sub in ('Components', 'Icons'):
    d = os.path.join(ART, sub)
    for fn in sorted(os.listdir(d)):
        if fn.lower().endswith('.png'):
            SPRITES.append(fn[:-4])
# 4 张白色 9-Slice 回退切片（Row/Ribbon 白/Btn 白/Progress Bar）并入图集，退役离线贴图
for fn in ('UI_Row_Sub_9Slice', 'UI_Ribbon_Header_White_9Slice',
           'UI_Btn_Jelly_White_9Slice', 'UI_Progress_Bar_9Slice'):
    SPRITES.append(fn)

entries = '\n'.join('  - {fileID: 21300000, guid: %s, type: 3}' % guid_for(n) for n in SPRITES)
names = '\n'.join('  - %s' % n for n in SPRITES)
atlas_guid = base64.b64encode(hashlib.sha256(b'SpriteAtlas:UI_Atlas_Main').digest()).decode()

ATLAS = """%%YAML 1.1
%%TAG !u! tag:unity3d.com,2011:
--- !u!687441490 &9072921208759409508
SpriteAtlas:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: UI_Atlas_Main
  m_EditorData:
    serializedVersion: 2
    textureSettings:
      serializedVersion: 2
      anisoLevel: 1
      compressionQuality: 50
      maxTextureSize: 1024
      textureCompression: 0
      filterMode: 1
      generateMipMap: 0
      readable: 0
      crunchedCompression: 0
      sRGB: 1
    platformSettings: []
    packingSettings:
      serializedVersion: 3
      padding: 2
      blockOffset: 1
      allowAlphaSplitting: 0
      enableRotation: 1
      enableTightPacking: 0
      enableAlphaDilation: 0
    variantMultiplier: 1
    bindAsDefault: 1
    isAtlasV2: 0
    cachedData:
  m_MasterAtlas: {fileID: 0}
  m_PackedSprites:
%s
  m_PackedSpriteNamesToIndex:
%s
  m_RenderDataMap: {}
  m_Tag: UI_Atlas_Main
  m_IsVariant: 0
""" % (entries, names)

META = """fileFormatVersion: 2
guid: %s
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 9072921208759409508
  userData:
  assetBundleName:
  assetBundleVariant:
""" % atlas_guid

with open(os.path.join(OUT, 'UI_Atlas_Main.spriteatlas'), 'w', encoding='utf-8', newline='\n') as f:
    f.write(ATLAS)
with open(os.path.join(OUT, 'UI_Atlas_Main.spriteatlas.meta'), 'w', encoding='utf-8', newline='\n') as f:
    f.write(META)
print('atlas written with', len(SPRITES), 'sprites')
