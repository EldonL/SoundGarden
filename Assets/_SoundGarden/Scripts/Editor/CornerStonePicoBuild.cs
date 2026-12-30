using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;

namespace SoundGarden.Editor
{
    // Selects Android build settings. Scene interactions select their platform at runtime.
    public static class CornerStonePicoBuild
    {
        const string PicoLoaderPath = "Assets/XR/Loaders/PXR_Loader.asset";
        const string QuestLoaderPath = "Assets/XR/Loaders/OpenXRLoader.asset";
        const string Native = "ENABLE_PICO_XR_SDK";
        const string OpenXR = "ENABLE_PICO_OPENXR_SDK";
        const string InteractionPack = "ENABLE_PICO_INTERACTION_PACK";

        [MenuItem("SoundGarden/Android/Prepare PICO Build")]
        static void PreparePico() => PrepareAndroid(true);

        [MenuItem("SoundGarden/Android/Prepare Quest Build")]
        static void PrepareQuest() => PrepareAndroid(false);

        static XRGeneralSettings AndroidSettings() =>
            XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);

        static void PrepareAndroid(bool pico)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Switch Unity's active build platform to Android first.");

            var settings = AndroidSettings();
            var loader = AssetDatabase.LoadAssetAtPath<XRLoader>(pico ? PicoLoaderPath : QuestLoaderPath);
            if (!settings || !settings.Manager || !loader)
                throw new InvalidOperationException("The requested Android XR settings or loader asset is missing.");

            var manager = settings.Manager;
            var previousLoaders = manager.activeLoaders.ToArray();
            string loaderType = loader.GetType().FullName;
            if (previousLoaders.Length != 1 || previousLoaders[0] != loader)
            {
                try
                {
                    foreach (var previous in previousLoaders)
                    {
                        if (previous == loader) continue;
                        if (!XRPackageMetadataStore.RemoveLoader(manager, previous.GetType().FullName, BuildTargetGroup.Android))
                            throw new InvalidOperationException($"Could not remove Android XR loader {previous.name}.");
                    }

                    if (!manager.activeLoaders.Contains(loader) &&
                        !XRPackageMetadataStore.AssignLoader(manager, loaderType, BuildTargetGroup.Android))
                        throw new InvalidOperationException($"Could not assign Android XR loader {loader.name}.");

                    if (manager.activeLoaders.Count != 1 || manager.activeLoaders[0] != loader)
                        throw new InvalidOperationException($"Android did not switch to {loader.name}.");
                }
                catch
                {
                    manager.TrySetLoaders(previousLoaders.ToList());
                    EditorUtility.SetDirty(manager);
                    AssetDatabase.SaveAssetIfDirty(manager);
                    throw;
                }
            }

            // Persist the loader before changing defines, which can trigger a domain reload.
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(settings);
            var settingsAsset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(settings));
            EditorUtility.SetDirty(settingsAsset);
            AssetDatabase.SaveAssetIfDirty(settingsAsset);
            SettingsService.NotifySettingsProviderChanged();

            var target = NamedBuildTarget.Android;
            var symbols = PlayerSettings.GetScriptingDefineSymbols(target).Split(';')
                .Select(s => s.Trim())
                .Where(s => s.Length > 0 && s != Native && s != OpenXR && s != InteractionPack)
                .Append(pico ? Native : OpenXR);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", symbols));
            AssetDatabase.SaveAssets();
            Debug.Log($"SoundGarden Android target ready for {(pico ? "PICO" : "Quest")}. Let Unity finish compiling, then use Build Profiles.");
        }
    }
}
