using System;
using UnityEngine;

//! from https://github.com/Dev1-bit/Blueprinter-NO/blob/main/com.nikkorap.blueprinter/
namespace Blueprinter
{
    [Serializable]
    public class LoadedBundle
    {
        public string bundleName;

        public string bundleVersion;

        public string filePath;

        public AssetBundle AssetBundle;

        public PatchManifest Manifest;
    }
}