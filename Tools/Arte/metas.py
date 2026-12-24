"""Cria os .meta que faltam, com as opções de importação certas para as texturas. Rode na raiz do projeto."""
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
  maxTextureSize: 1024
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
        elif n.endswith(('.png', '.jpg')): w = int(n == 'Nevoa.png'); s += TEX % (int('_cor' in n or w), w, w, w, int('_relevo' in n))
        elif n.endswith('.bytes'): s += "TextScriptImporter:\n  externalObjects: {}\n"
        else: continue
        open(p + '.meta', 'w').write(s + "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
