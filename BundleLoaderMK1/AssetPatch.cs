using System;
using System.Collections.Generic;

//! from https://github.com/Dev1-bit/Blueprinter-NO/blob/main/com.nikkorap.blueprinter/
namespace Blueprinter
{
    [Serializable]
    public class AssetPatch
    {
        public LocationRef GameAsset;

        public List<LocationRef> PatchLocations = new List<LocationRef>();
    }
}