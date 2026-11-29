using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Denek > Arkaplani Sahnelere Ekle
/// 1) arkaplan_960x240.png'nin import ayarlarını yapar (PPU 32, Point, Full Rect, Bottom Left)
/// 2) Background prefab'ını oluşturur (Tiled, 120 birim, Order -10)
/// 3) Adı "Level" ile başlayan bütün sahnelere ekler ve Main Camera rengini arka planla eşler
/// Tekrar çalıştırılabilir: varsa eski "Background" objesini yenisiyle değiştirir.
/// </summary>
public static class ArkaplanKurucu
{
    const string TextureName = "arkaplan_960x240";
    const float PPU = 32f;
    static readonly Vector2 TiledSize = new Vector2(120f, 7.5f);
    static readonly Vector3 BgPosition = new Vector3(-30f, -2.1f, 0f);
    const int SortingOrder = -10;
    static readonly Color CameraColor = new Color32(4, 6, 8, 255);

    [MenuItem("Tools/Denek/Arkaplani Sahnelere Ekle")]
    public static void Kur()
    {
        // 1) Resmi bul
        string texPath = null;
        foreach (var guid in AssetDatabase.FindAssets(TextureName + " t:Texture2D"))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == TextureName) { texPath = p; break; }
        }
        if (texPath == null)
        {
            EditorUtility.DisplayDialog("Arkaplan", TextureName + ".png projede bulunamadı. Assets içine koyduğundan emin ol.", "Tamam");
            return;
        }

        // 2) Import ayarları
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PPU;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteAlignment = (int)SpriteAlignment.BottomLeft;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("Arkaplan", "Sprite yüklenemedi: " + texPath, "Tamam");
            return;
        }

        // 3) Prefab
        string prefabPath = Path.GetDirectoryName(texPath).Replace('\\', '/') + "/Background.prefab";
        var temp = new GameObject("Background");
        var sr = temp.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = TiledSize;
        sr.sortingOrder = SortingOrder;
        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        Object.DestroyImmediate(temp);

        // 4) Sahneler
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string startScene = EditorSceneManager.GetActiveScene().path;

        var scenes = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var n = Path.GetFileNameWithoutExtension(p);
            if (n.StartsWith("Level") && !n.ToLower().Contains("eski")) scenes.Add(p);
        }
        scenes.Sort();

        var log = new List<string>();
        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Background") Object.DestroyImmediate(root);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            inst.name = "Background";
            inst.transform.position = BgPosition;
            inst.transform.SetAsFirstSibling();

            int cams = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var cam in root.GetComponentsInChildren<Camera>(true))
                    if (cam.CompareTag("MainCamera"))
                    {
                        Undo.RecordObject(cam, "Arkaplan rengi");
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = CameraColor;
                        EditorUtility.SetDirty(cam);
                        cams++;
                    }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.Add(Path.GetFileNameWithoutExtension(path) + (cams > 0 ? "" : "  (Main Camera bulunamadı, rengi elle ayarla)"));
        }

        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

        EditorUtility.DisplayDialog("Arkaplan",
            scenes.Count == 0 ? "Adı 'Level' ile başlayan sahne bulunamadı." :
            "Arka plan eklendi:\n\n" + string.Join("\n", log) + "\n\nPrefab: " + prefabPath, "Tamam");
    }
}
