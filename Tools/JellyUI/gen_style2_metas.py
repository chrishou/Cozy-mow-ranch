# -*- coding: utf-8 -*-
"""为 Style2_Jelly 下 25 张新 PNG 生成 Tuanjie/Unity TextureImporter .meta：
Sprite 类型 + Alpha Is Transparency + 按 README 填九宫格 spriteBorder + spritePackingTag 记录 UI_Atlas_Main 意图。
GUID 必须是 Unity 标准 32 位十六进制（16 字节）——由 sha256(name) 前 16 字节转 hex，
严禁 base64（引擎校验 GUID 非法会忽略整个贴图资产）。
"""
import hashlib, os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(ROOT, 'Project/Assets/_Game/Art/UI/Style2_Jelly')

BORDERS = {
    'UI_Card_Main_9Slice': (64, 64, 64, 64),
    'UI_Row_Pill_9Slice': (72, 48, 72, 48),
    'UI_Btn_Green_9Slice': (56, 48, 56, 48),
    'UI_Btn_Orange_9Slice': (56, 48, 56, 48),
    'UI_Btn_Grey_9Slice': (56, 48, 56, 48),
}
SIMPLE = {'UI_Ribbon_Orange', 'UI_Ribbon_Blue', 'UI_Ribbon_Green', 'UI_Btn_Close_Red'}
MAXSIZE = {'Components': 512, 'Icons': 256}

def guid_for(name):
    return hashlib.sha256(('Style2Jelly:' + name).encode()).digest()[:16].hex()

TEMPLATE = """fileFormatVersion: 2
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
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: {bl}, y: {bb}, z: {br}, w: {bt}}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 3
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
    maxPlaceholderSize: 32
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
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: {sprite_id}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  spritePackingTag: UI_Atlas_Main
  userData:
  assetBundleName:
  assetBundleVariant:
"""

def main():
    count = 0
    for sub in ('Components', 'Icons'):
        d = os.path.join(ART, sub)
        for fn in sorted(os.listdir(d)):
            if not fn.lower().endswith('.png'):
                continue
            name = fn[:-4]
            bl, bb, br, bt = BORDERS.get(name, (0, 0, 0, 0))
            meta = TEMPLATE.format(guid=guid_for(name), max_size=MAXSIZE[sub],
                                   bl=bl, bb=bb, br=br, bt=bt,
                                   sprite_id=hashlib.md5(('sid:' + name).encode()).hexdigest())
            with open(os.path.join(d, fn + '.meta'), 'w', encoding='utf-8', newline='\n') as f:
                f.write(meta)
            count += 1
    print('metas written:', count)

if __name__ == '__main__':
    main()
