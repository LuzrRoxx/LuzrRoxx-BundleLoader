using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using Blueprinter;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BundleLoader
{
    
    //versioning goes like major release (starting with 0), minor release (feature updates) and then fixes. Fixes just eternally ticks up. If you make an utterly minor change, add a letter at the end but don't change the number. Remove the letter if ticking up.
    //update to the above, the letter is now the fourth number. Also ticked up fourth number because minor-minor fix.
    [BepInPlugin("com.luzrroxx.bundleloader", "BundleLoader", "0.3.0.0")] //tick up if your code works
    public class BundleLoader : BaseUnityPlugin
    {

        public static BundleLoader Instance;
        public static ManualLogSource Log;
        public readonly Dictionary<string, UnityEngine.Object> Loaded =
            new Dictionary<string, UnityEngine.Object>();
        //! VAR, notice Dictionary and string.
        //Creates an empty Dictionary called Loaded, meant to hold all of the loaded objects which get sent to this... 
        //Effectively, map a name to every asset, so MiG-15 = the Gameobject of ID 555 (or more specifically, however unity references it itself)
        //I find it weird how, in comparison to GScript, variables and classes are created using such similar typing. I will mark what is a class and what is a variable with //CLASS or //VAR or //METHOD
        public readonly List<AssetBundle> Bundles =
            new List<AssetBundle>();
        private readonly Dictionary<string, LoadedBundle> _bundlesByName =
    new Dictionary<string, LoadedBundle>();
        //! VAR, notice List.
        //Creates a strongly-typed (strict, no string "5" + int 3 here) list called Bundles, only contains the assetbundles.
        //Effectively, this keeps the whole thing in memory

        public int NumberOfAssets
        //! VAR, notice int.
        {
            get { return Loaded.Count; }
            //Returns how many things are under "Loaded"
        }

        
        public void Awake()
        {
            Instance = this;
            Harmony harmony = new Harmony("com.luzrroxx.bundleloader");
            harmony.PatchAll();
            Logger.LogInfo("BundleLoader started successfully.");
            Log = Logger;
        }

        public void Start()
        {
            ScanPlugins(Logger);
        }
        //C# is space-insensitive, meaning so long as a bracket has a start and an end it will find its end regardless of how many spaces there are.
        public IEnumerable<T> GetAll<T>()
            //! METHOD
            //<T> is placeholder generic, it lets you simply disregard filetype. For IEnumerable, from wikipedia, An enumeration is a complete, ordered listing of all the items in a collection.
            where T : UnityEngine.Object
            //This just makes sure that T only inherits from Unity's Object class. 
        {
            foreach (var obj in Loaded.Values)
            {
                T asset = obj as T;
                if (asset != null)
                    yield return asset;
                //x else
                //this will be used for debugging later
            }
        }


        //! DONT MANGLE THE ABOVE AND BELOW TOGETHER, I MADE THAT MISTAKE.
        public T Get<T>(string name)
            where T : UnityEngine.Object
            //METHOD
        {
            UnityEngine.Object obj;
            if (Loaded.TryGetValue(name, out obj))
                return obj as T;
            //TL;DR, this is just getting the name and object type, and then telling T to be the object type.
            else
                //x Logger.LogError()
                return null;

            //effectively, if the game tries to call something that doesnt exist, this stops it from crashing by just saying "hey bro, that doesnt exist in the way you called it.".
            //TODO will look into adding a log event for this. Right now, i just want the script functional. 1:20 AM.


        }
        //|
        //alright, big thing coming up, loading the bundle itself. After that is scanning plugins. I'm going to put a big empty space for differentiation.
        //|
        //|
        //|
        //|
        //|
        public bool LoadBundle(byte[] data, ManualLogSource logger, string sourceId)
        {
            AssetBundle bundle = AssetBundle.LoadFromMemory(data);
            if (bundle == null)
            {
                logger.LogError("'AssetBundle " + sourceId + " failed as bundle is null.");
                return false;
            }

            if (!TryRegisterBundle(bundle, sourceId, logger))
            {
                bundle.Unload(false);
                return false;
            }

            Bundles.Add(bundle);

            UnityEngine.Object[] assets = bundle.LoadAllAssets();

            foreach (UnityEngine.Object asset in assets)
            {
                string key = asset.GetType().Name + "-" + asset.name;
                if (Loaded.ContainsKey(key))
                {
                    logger.LogWarning("Duplicate asset skipped, consider renaming your asset | " + key);
                    continue;
                }
                Loaded.Add(key, asset);
                logger.LogInfo("Loaded asset | " + key);
            }
            return true;
        }

        private bool TryRegisterBundle(AssetBundle bundle, string sourceId, ManualLogSource logger)
        {
            bool flag2;
            try
            {
                TextAsset textAsset = bundle.LoadAsset<TextAsset>("patch_manifest");
                bool flag = textAsset == null;
                if (flag)
                {
                    logger.LogWarning("BundleRegistry: Bundle '" + sourceId + "' has no 'patch_manifest', skipping.");
                    flag2 = false;
                }
                else
                {
                    PatchManifest patchManifest = JsonUtilities.Deserialize<PatchManifest>(textAsset.text);
                    bool flag3 = patchManifest == null || string.IsNullOrEmpty(patchManifest.modName);
                    if (flag3)
                    {
                        logger.LogWarning("BundleRegistry: Bundle '" + sourceId + "' has invalid manifest, skipping.");
                        flag2 = false;
                    }
                    else
                    {
                        Version version = SafeParseVersion(patchManifest.modVersion);
                        LoadedBundle loadedBundle;
                        bool flag4 = _bundlesByName.TryGetValue(patchManifest.modName, out loadedBundle);
                        if (flag4)
                        {
                            Version version2 = SafeParseVersion(loadedBundle.bundleVersion);
                            bool flag5 = version <= version2;
                            if (flag5)
                            {
                                logger.LogDebug(string.Concat(new string[] { "BundleRegistry: Skipping '", sourceId, "' (v ", patchManifest.modVersion, ") because we already have '", loadedBundle.filePath, "' (v ", loadedBundle.bundleVersion, ")" }));
                                return false;
                            }
                            logger.LogDebug(string.Concat(new string[] { "BundleRegistry: Replacing '", loadedBundle.filePath, "' (v ", loadedBundle.bundleVersion, ") with newer '", sourceId, "' (v ", patchManifest.modVersion, ")" }));
                            loadedBundle.AssetBundle.Unload(true);
                            _bundlesByName.Remove(patchManifest.modName);
                        }
                        LoadedBundle loadedBundle2 = new LoadedBundle
                        {
                            bundleName = patchManifest.modName,
                            bundleVersion = patchManifest.modVersion,
                            filePath = sourceId,
                            AssetBundle = bundle,
                            Manifest = patchManifest
                        };
                        _bundlesByName.Add(patchManifest.modName, loadedBundle2);
                        logger.LogDebug(string.Concat(new string[] { "BundleRegistry: Registered bundle '", patchManifest.modName, "' from '", sourceId, "' (v ", patchManifest.modVersion, ")" }));
                        flag2 = true;
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(string.Format("BundleRegistry: Exception while loading '{0}': {1}", sourceId, ex));
                flag2 = false;
            }
            return flag2;
        }

        private static Version SafeParseVersion(string s)
        {
            Version version;
            bool flag = Version.TryParse(s, out version);
            Version version2;
            if (flag)
            {
                version2 = version;
            }
            else
            {
                version2 = new Version(0, 0, 0, 0);
            }
            return version2;
        }
        public void ScanPlugins(ManualLogSource logger)
        {
            Assembly[] assemblies =
                AppDomain.CurrentDomain.GetAssemblies();
            //finds assemblies

            foreach (Assembly asm in assemblies)
            {
                logger.LogInfo("Assembly | " + asm.GetName().Name);
                //lists visible assemblies
            }

            foreach (Assembly asm in assemblies)
            //effectively, foreach runs the code automatically for everything considered an assembly.
            {
                try
                {
                    string asmName =
                        asm.GetName().Name;
                    logger.LogInfo("Checking asmName | " + asmName);
                    //grab the assemblies name
                    if (asmName == null ||
                        //make sure it's not empty
                        !asmName.StartsWith("assets-", StringComparison.OrdinalIgnoreCase))
                    //make sure it starts with "assets-"
                    {
                        logger.LogInfo("Skipped | " + asmName);
                        continue;
                        //if it starts with assets- and is not empty, continue. More specifically, skip to the next area outside of this bracket below by one, skipping else{}.
                    }
                    /*  else
                      {
                          if (asmName == null)
                          {
                              logger.LogInfo("Assembly is unnamed, skipping. | " + asmName);
                          }
                          else
                          {
                              logger.LogInfo("Assembly does not start with \'assets-\' or is otherwise invalid. | " + asmName);
                          }

                      }*/ //TODO make this work, i structured it wrong so i think it needs to be its own if block under the upper if block but not firing when successful, only when failing.
                          //TODO  maybe i do an if/elseif around the time of the first logger (checking asmname) explicitly for logging. For now, it can just be commented out.
                    logger.LogInfo("Reading assembly | " + asmName);
                    string[] resources =
                        asm.GetManifestResourceNames();
                    //checks the assembly for its resources

                    foreach (string resource in resources)
                    {
                        logger.LogInfo("Found bundle | " + resource);
                        if (!resource.EndsWith(
                            ".bundle", StringComparison.OrdinalIgnoreCase))
                        //makes sure it ends with .bundle or .BuNdLe or .BUndLE or .BUNDLE

                        {
                            continue;
                        }

                        using (Stream stream =
                            asm.GetManifestResourceStream(resource))
                        //reads the file
                        {
                            if (stream == null)
                                continue;
                            //if the stream is null, skip

                            byte[] buffer =
                                new byte[stream.Length];
                            //TODO crash-prone, fix soon. effectively if a file is too big, it will crash the game, which is bad if anyone ever makes a total overhaul mod. Then again, such a file would have to be as large as the game itself.

                            stream.Read(buffer, 0, buffer.Length);

                            LoadBundle(buffer, logger, resource);
                            //calls LoadBundle from earlier
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning("Failed to scan assembly | " + asm.FullName + " | " + ex.Message);
                }
            }
        }
    }
}
//so tldr, i need to merge blueprinter's TryRegisterBundle into ScanPlugins and LoadBundle.