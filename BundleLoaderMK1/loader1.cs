using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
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
    [BepInPlugin("com.luzrroxx.bundleloader", "BundleLoader", "0.2.1.2")]
    public class BundleLoader : BaseUnityPlugin
    {
        public readonly Dictionary<string, UnityEngine.Object> Loaded =
            new Dictionary<string, UnityEngine.Object>();
        //! VAR, notice Dictionary and string.
        //Creates an empty Dictionary called Loaded, meant to hold all of the loaded objects which get sent to this... 
        //Effectively, map a name to every asset, so MiG-15 = the Gameobject of ID 555 (or more specifically, however unity references it itself)
        //I find it weird how, in comparison to GScript, variables and classes are created using such similar typing. I will mark what is a class and what is a variable with //CLASS or //VAR or //METHOD
        public readonly List<AssetBundle> Bundles =
            new List<AssetBundle>();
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
            Harmony harmony = new Harmony("com.luzrroxx.bundleloader");
            harmony.PatchAll();
            Logger.LogInfo("BundleLoader started successfully.");
        }

        [HarmonyPatch(typeof(Chainloader), nameof(Chainloader.Start))]
        public class ChainloaderStartPatch
        {
            static void Postfix()
            {
                var plugin = (BundleLoader)BepInEx.Bootstrap.Chainloader.PluginInfos
                    //whenever Chainloader.Start finishes executing, do things
                    .Values
                    .First(p => p.Instance is BundleLoader)
                    .Instance;
                //run ScanPlugins
                plugin.ScanPlugins(plugin.Logger);
            }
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
        public bool LoadBundle(byte[] data, ManualLogSource logger)
        {
            AssetBundle bundle =
                AssetBundle.LoadFromMemory(data);
            //VVhen this succeeds, the asset is registered inside Unity.
            if (bundle == null)
            {
                logger.LogError("'AssetBundle " + data + " failed as bundle is null.");
                return false;
                //logging
            }
            Bundles.Add(bundle);

            UnityEngine.Object[] assets =
                bundle.LoadAllAssets();
            //loads everything out of a bundle

            foreach (UnityEngine.Object asset in assets)
            {
                string key =
                    asset.GetType().Name +
                    "-" +
                    asset.name;
                //Creates a unique key string using the asset type and name, so say, mig15 is a gameobject, this makes GameObject-MiG15
                if (Loaded.ContainsKey(key))
                {
                    logger.LogWarning("Duplicate asset skipped, consider renaming your asset | " + key);
                    continue;
                }
                Loaded.Add(key, asset);
                //adds the asset to the game

                logger.LogInfo("Loaded asset | " + key);
            }
            return true;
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

                            LoadBundle(buffer, logger);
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