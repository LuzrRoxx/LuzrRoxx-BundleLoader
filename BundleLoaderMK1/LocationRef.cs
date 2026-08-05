using System;

//! from https://github.com/Dev1-bit/Blueprinter-NO/blob/main/com.nikkorap.blueprinter/
namespace Blueprinter
{
    [Serializable]
    public class LocationRef
    {
        public string id;

        public AssetRef asset;

        public string hierarchyPath;

        public string componentType;

        public int componentIndex = 0;

        public string memberPath;
    }
}

//it feels like a lot of these classes can be merged into one file..