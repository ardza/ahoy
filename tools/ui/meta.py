#!/usr/bin/env python3
"""Writes Unity .meta files for the UI and audio assets so they import with the right settings the first time
(no resizing, good compression, music streamed, short sounds ready in memory). Unity fills in anything left out.
    python3 tools/ui/meta.py"""
import os, hashlib
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); RES = ROOT + '/Assets/Resources'

TEX = """TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  isReadable: 0
  streamingMipmaps: 0
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 1
    mipBias: -0.5
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  compressionQuality: 100
  spriteMode: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 2
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
"""
FONT = """TrueTypeFontImporter:
  externalObjects: {}
  serializedVersion: 4
  fontSize: 32
  forceTextureCase: -2
  characterSpacing: 0
  characterPadding: 1
  includeFontData: 1
  fontNames: []
  fallbackFontReferences: []
  customCharacters: 
  fontRenderingMode: 0
  ascentCalculationMode: 1
  useLegacyBoundsCalculation: 0
  shouldRoundAdvanceValue: 0
"""


def audio(load, fmt, quality, mono=0, preload=1, background=0):
    # load: 0 decompress on load, 1 compressed in memory, 2 streaming. fmt: 0 PCM, 1 Vorbis, 2 ADPCM
    return f"""AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {load}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: {fmt}
    quality: {quality}
    conversionMode: 0
    preloadAudioData: {preload}
  platformSettingOverrides: {{}}
  forceToMono: {mono}
  normalize: 0
  loadInBackground: {background}
  ambisonic: 0
  3D: 1
"""


def main():
    n = 0
    for base in (RES + '/UI', RES + '/Audio'):
        for dp, dn, fn in os.walk(base):
            for f in fn:
                p = os.path.join(dp, f); rel = os.path.relpath(p, ROOT).replace('\\', '/')
                if f.endswith('.png'): body = TEX
                elif f.endswith('.ttf'): body = FONT
                elif '/Music/' in rel and f.endswith(('.ogg', '.wav')): body = audio(1, 1, 0.8, background=1)
                elif '/Loops/' in rel and f.endswith(('.ogg', '.wav')): body = audio(1, 1, 0.75, background=1)
                elif '/Sfx/' in rel and f.endswith('.wav'): body = audio(0, 1, 0.9)
                else: continue
                guid = hashlib.md5(rel.encode()).hexdigest()
                open(p + '.meta', 'w').write(f'fileFormatVersion: 2\nguid: {guid}\n{body}  userData: \n  assetBundleName: \n  assetBundleVariant: \n'); n += 1
    print(n, 'meta files')


if __name__ == '__main__': main()
