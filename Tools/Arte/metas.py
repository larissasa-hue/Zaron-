"""Cria os .meta que faltam, com as opções de importação certas para as texturas e os sons. Rode na raiz do projeto."""
import os, uuid
TEX = """TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: %d
  isReadable: 0
  maxTextureSize: %d
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 6
    mipBias: 0
    wrapU: %d
    wrapV: %d
    wrapW: %d
  alphaUsage: 1
  alphaIsTransparency: 0
  textureType: %d
  textureShape: 1
"""
for d, ds, fs in os.walk('Assets'):
    for n in ds + fs:
        p = os.path.join(d, n).replace(os.sep, '/')
        if n.endswith('.meta') or os.path.exists(p + '.meta'): continue
        s = f"fileFormatVersion: 2\nguid: {uuid.uuid5(uuid.NAMESPACE_URL, 'zaron/' + p).hex}\n"
        if os.path.isdir(p): s += "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
        elif n.endswith('.cs'): s += "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n"
        elif n.endswith('.shader'): s += "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n"
        elif n.endswith(('.png', '.jpg')): i = n in ('Icones.png', 'Poderes.png'); w = int(n in ('Nevoa.png', 'Moldura.png', 'Botao.png', 'Quadro.png') or i); s += TEX % (int('_cor' in n or n == 'Mapa.jpg' or w), 2048 if i else 1024, w, w, w, int('_relevo' in n))
        elif n.endswith('.ttf'): s += "TrueTypeFontImporter:\n  externalObjects: {}\n  serializedVersion: 4\n  fontSize: 16\n  forceTextureCase: -2\n  characterSpacing: 0\n  characterPadding: 1\n  includeFontData: 1\n  fontNames: []\n  fallbackFontReferences: []\n  customCharacters: \n  fontRenderingMode: 0\n  ascentCalculationMode: 1\n  useLegacyBoundsCalculation: 0\n  shouldRoundAdvanceValue: 1\n"
        elif n.endswith(('.bytes', '.txt')): s += "TextScriptImporter:\n  externalObjects: {}\n"
        elif n.endswith('.ogg'): s += "AudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: %d\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 1\n    quality: 0.7\n    conversionMode: 0\n    preloadAudioData: 1\n  forceToMono: 0\n  normalize: 1\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n" % (2 if n.startswith(('musica', 'amb_')) else 0)
        else: continue
        open(p + '.meta', 'w').write(s + "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
