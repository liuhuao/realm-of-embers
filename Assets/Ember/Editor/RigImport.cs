using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ember.Editor
{
    public class RigImport : AssetPostprocessor
    {
        internal const string Folder = "Assets/Ember/Models/";
        internal static readonly string[] Heroes = { "Warden", "Hollow", "Sentinel", "CinderKing" };
        internal static readonly string[] Clips =
            { "Idle", "Run", "Slash", "Return", "Cleave", "Evade", "Stagger", "Smash", "Fall" };

        Material OnAssignMaterialModel(Material material, Renderer renderer)
        {
            if (!assetPath.StartsWith(Folder+"Resources/")) return null;
            return AssetDatabase.LoadAssetAtPath<Material>("Assets/Ember/Generated/"+material.name+".mat");
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.importAnimation = Heroes.Any(h => assetPath == Folder + h + ".fbx");
            importer.animationType = importer.importAnimation ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (importer.importAnimation) importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            var raw = importer.defaultClipAnimations.Single();
            int[] first = {0,31,48,67,86,111,123,135,172,190};
            Debug.Log($"Rig {assetPath} {raw.takeName} frames {raw.firstFrame}..{raw.lastFrame}");
            importer.clipAnimations = Clips.Select((name, i) => new ModelImporterClipAnimation {
                name = name, takeName = raw.takeName, firstFrame = first[i], lastFrame = first[i+1]-1,
                loopTime = i < 2, keepOriginalOrientation = true, keepOriginalPositionXZ = true,
                keepOriginalPositionY = true, lockRootRotation = true, lockRootHeightY = true, lockRootPositionXZ = true
            }).ToArray();
        }

        public static void Check()
        {
            foreach (string key in Heroes.Concat(new[] {"Starblade","Maul","Island"}))
            {
                string path = Folder + key + ".fbx";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var o = Object.Instantiate(asset);
                var r = o.GetComponentInChildren<Renderer>();
                Debug.Log($"CHECK {key} {r.bounds} {string.Join(",",r.sharedMaterials.Select(m => m.name))}");
                foreach (var bone in o.GetComponentsInChildren<Transform>().Where(t =>
                    t.name == "PalmR" || t.name == "SwordUp" || t.name == "SwordAim" || t.name == "Head"))
                    Debug.Log($"JOINT {bone.name} {bone.position:F3} scale:{bone.lossyScale:F3}");
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__"));
                Debug.Log("CLIPS " + string.Join(" ",clips.Select(c => c.name + ":" + c.length)));
                Object.DestroyImmediate(o);
            }
        }
    }
}
