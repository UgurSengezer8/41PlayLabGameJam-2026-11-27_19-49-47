using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DenekMenuKit.EditorTools
{
    // DenekMenu/Resources altındaki dokular: piksel sanatı için nearest-neighbour, sıkıştırmasız, okunabilir, mipmap'siz.
    public class MenuTexturePostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/DenekMenu/Resources/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.isReadable = true;                 // yazı tipi pikselleri koddan okunur
            ti.sRGBTexture = true;
            ti.maxTextureSize = 4096;
        }
    }

    // Paket içe aktarılınca bir kez kendiliğinden çalışır:
    //  1) dokuları doğru ayarlarla yeniden içe aktarır
    //  2) Assets/DenekMenu/AnaMenu.unity sahnesini kurar (tek GameObject + MenuController)
    //  3) Build Settings'te ilk sahne yapar (oyun ana menüden açılır)
    // Sonra istenirse menüden: Denek Menü > Sahneyi Kur / Sahneyi Aç
    [InitializeOnLoad]
    public static class MenuSetup
    {
        const string PrefKey = "DenekMenuKit.Setup.v1";
        public const string Root = "Assets/DenekMenu";
        public const string ScenePath = Root + "/AnaMenu.unity";

        static MenuSetup()
        {
            if (EditorPrefs.GetBool(PrefKey + "." + Application.dataPath.GetHashCode(), false)) return;
            EditorApplication.delayCall += () => Build(true);
        }

        [MenuItem("Denek Menü/Sahneyi Kur")]
        public static void BuildMenu() => Build(true);

        [MenuItem("Denek Menü/Sahneyi Aç")]
        public static void OpenMenu()
        {
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        static void Build(bool openScene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += () => Build(openScene);
                return;
            }
            AssetDatabase.ImportAsset(Root + "/Resources", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);

            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var go = new GameObject("AnaMenu");
                go.AddComponent<MenuController>();
                SceneManager.MoveGameObjectToScene(go, scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorSceneManager.CloseScene(scene, true);
            }

            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            // 41PlayLab: bölüm sahneleri menüden açılabilsin diye listeye eklenir (zaten varsa dokunulmaz)
            int at = 1;
            foreach (var lvl in new[] { "Assets/Scenes/Level01.unity", "Assets/Scenes/Level02.unity" })
            {
                if (!File.Exists(lvl)) continue;
                if (list.Any(x => x.path == lvl)) continue;
                list.Insert(Mathf.Min(at++, list.Count), new EditorBuildSettingsScene(lvl, true));
            }
            EditorBuildSettings.scenes = list.ToArray();

            AssetDatabase.SaveAssets();
            EditorPrefs.SetBool(PrefKey + "." + Application.dataPath.GetHashCode(), true);
            Debug.Log("[DenekMenu] Ana menü hazır: " + ScenePath + " (Build Settings'te ilk sahne). " +
                      "Oyun sahnesinin adını AnaMenu > MenuController > Game Scene alanına yazın.");

            if (openScene && EditorSceneManager.GetActiveScene().path != ScenePath && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
