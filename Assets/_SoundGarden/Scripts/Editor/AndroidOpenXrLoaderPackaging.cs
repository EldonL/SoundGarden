using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.XR.Management;

namespace SoundGarden.Editor
{
    // Unity exports both vendor AARs. In native PICO builds, PICO owns the
    // OpenXR loader. Keep Meta's remaining files available to its installed SDK.
    public sealed class AndroidOpenXrLoaderPackaging : IPostGenerateGradleAndroidProject
    {
        const string Original = "OVRPlugin";
        const string PicoVariant = "OVRPlugin-SoundGardenPico";
        const string PicoLoaderArchive = "LoaderForUnitySDK.aar";
        static readonly Regex MetaDependency = new(
            @"(\bimplementation\s*\(\s*name\s*:\s*['""])(OVRPlugin(?:-SoundGardenPico)?)(['""]\s*,\s*ext\s*:\s*['""]aar['""]\s*\))");

        public int callbackOrder => int.MaxValue;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manager = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android)?.Manager;
            bool pico = manager && manager.activeLoaders.Any(
                loader => loader && loader.GetType().FullName == "ByteDance.PICO.XR.PXR_Loader");
            Configure(path, pico);
        }

        // Unity calls this for the generated unityLibrary module.
        public static void Configure(string modulePath, bool pico)
        {
            string gradle = Path.Combine(modulePath, "build.gradle");
            string libs = Path.Combine(modulePath, "libs");
            string original = Path.Combine(libs, Original + ".aar");
            string variant = Path.Combine(libs, PicoVariant + ".aar");
            string picoArchive = Path.Combine(libs, PicoLoaderArchive);
            string contents = File.ReadAllText(gradle);
            var bindings = MetaDependency.Matches(contents);
            if (!pico)
            {
                ReplaceDependency(gradle, contents, Original);
                if (File.Exists(variant)) File.Delete(variant);
                return;
            }

            if (!File.Exists(original) || !File.Exists(picoArchive) || !HaveSharedLoader(original, picoArchive))
            {
                // A later SDK may already avoid the conflict. Undo a variant left
                // behind by an incremental build in that case.
                ReplaceDependency(gradle, contents, Original);
                if (File.Exists(variant)) File.Delete(variant);
                return;
            }

            if (bindings.Count != 1)
                throw new BuildFailedException("SoundGarden found duplicate vendor OpenXR loaders, but could not identify one OVRPlugin Gradle dependency to replace.");

            WritePicoVariant(original, picoArchive, variant);
            ReplaceDependency(gradle, contents, PicoVariant);
            UnityEngine.Debug.Log("SoundGarden PICO packaging: using PICO's OpenXR loader and a generated Meta AAR without the duplicate loader.");
        }

        static bool IsLoaderEntry(string name) => name.StartsWith("jni/", StringComparison.Ordinal) &&
            name.EndsWith("/libopenxr_loader.so", StringComparison.Ordinal);

        static bool HaveSharedLoader(string firstPath, string secondPath)
        {
            using var first = new ZipArchive(File.OpenRead(firstPath));
            using var second = new ZipArchive(File.OpenRead(secondPath));
            return first.Entries.Any(entry => IsLoaderEntry(entry.FullName) && second.GetEntry(entry.FullName) != null);
        }

        static void WritePicoVariant(string original, string picoArchive, string variant)
        {
            string temp = variant + ".tmp";
            try
            {
                // Create fresh ZIP entries so Java's streaming ZIP reader gets
                // consistent local headers and data descriptors.
                using (var pico = new ZipArchive(File.OpenRead(picoArchive)))
                using (var source = new ZipArchive(File.OpenRead(original)))
                using (var output = new ZipArchive(File.Create(temp), ZipArchiveMode.Create))
                {
                    foreach (var entry in source.Entries)
                    {
                        if (IsLoaderEntry(entry.FullName) && pico.GetEntry(entry.FullName) != null) continue;
                        var copy = output.CreateEntry(entry.FullName, CompressionLevel.Optimal);
                        copy.LastWriteTime = entry.LastWriteTime;
                        copy.ExternalAttributes = entry.ExternalAttributes;
                        using var inputStream = entry.Open();
                        using var outputStream = copy.Open();
                        inputStream.CopyTo(outputStream);
                    }
                }
                if (File.Exists(variant)) File.Replace(temp, variant, null);
                else File.Move(temp, variant);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        static void ReplaceDependency(string path, string contents, string archive)
        {
            string updated = MetaDependency.Replace(contents, m => m.Groups[1].Value + archive + m.Groups[3].Value);
            if (!string.Equals(contents, updated, StringComparison.Ordinal)) File.WriteAllText(path, updated);
        }
    }
}
