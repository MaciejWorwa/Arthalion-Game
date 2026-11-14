// Arthalion RPG - narzędzia edytora:
//  * automatyczne ustawienia importu grafik (pixel-art: bez wygładzania, bez kompresji, odczytywalne),
//  * menu "Arthalion" (tworzenie sceny startowej, ponowny import grafik, walidacja danych, folder zapisów).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Arthalion.EditorTools
{
    public class ArthalionTextureImporter : AssetPostprocessor
    {
        const string Root = "Assets/Resources/Arthalion/Sprites/";

        public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 32;
            ti.filterMode = p.Contains("/world/") || p.Contains("/ui/menu") ? FilterMode.Bilinear : FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.isReadable = true;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = p.Contains("/world/") || p.Contains("/ui/") ? 8192 : 2048;
            ti.sRGBTexture = true;
        }
    }

    /// <summary>Muzyka strumieniowo (kilkadziesiąt długich utworów nie może siedzieć rozpakowana w pamięci),
    /// tła otoczenia skompresowane w pamięci, krótkie efekty rozpakowane przy wczytaniu.</summary>
    public class ArthalionAudioImporter : AssetPostprocessor
    {
        const string Root = "Assets/Resources/Arthalion/Audio/";

        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(Root)) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            if (p.Contains("/music/")) { s.loadType = AudioClipLoadType.Streaming; s.quality = 0.6f; }
            else if (p.Contains("/ambient/")) { s.loadType = AudioClipLoadType.CompressedInMemory; s.quality = 0.5f; }
            else { s.loadType = AudioClipLoadType.DecompressOnLoad; s.quality = 0.7f; }
            ai.defaultSampleSettings = s;
            ai.loadInBackground = p.Contains("/music/") || p.Contains("/ambient/");
        }
    }

    public static class ArthalionMenu
    {
        const string ScenePath = "Assets/Arthalion/Arthalion.unity";

        [MenuItem("Arthalion/Utwórz scenę gry i dodaj do buildu", false, 1)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            var c = cam.AddComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = 7;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.04f, 0.035f, 0.03f);
            cam.transform.position = new Vector3(0, 0, -10);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            PlayerSettings.productName = "Arthalion";
            PlayerSettings.companyName = "Arthalion";
            PlayerSettings.runInBackground = true;
            Debug.Log("Arthalion: utworzono scenę " + ScenePath + " i dodano ją do listy scen buildu. Naciśnij Play.");
        }

        [MenuItem("Arthalion/Zaimportuj ponownie grafiki", false, 20)]
        public static void ReimportSprites()
        {
            AssetDatabase.ImportAsset("Assets/Resources/Arthalion/Sprites", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("Arthalion: grafiki zaimportowane ponownie.");
        }

        [MenuItem("Arthalion/Sprawdź dane gry (JSON)", false, 21)]
        public static void ValidateData()
        {
            var assets = Resources.LoadAll<TextAsset>("Arthalion/Data");
            var files = new List<KeyValuePair<string, string>>();
            foreach (var a in assets) files.Add(new KeyValuePair<string, string>(a.name, a.text));
            try
            {
                files.Sort((x, y) => string.CompareOrdinal(x.Key, y.Key));
                var db = new GameDB();
                db.Load(files);
                var warnings = db.Validate();
                if (warnings.Count == 0) Debug.Log("Arthalion: dane poprawne (" + assets.Length + " plików).");
                else foreach (var w in warnings) Debug.LogWarning("Arthalion: " + w);
            }
            catch (System.Exception e) { Debug.LogError("Arthalion: błąd danych – " + e.Message); }
        }

        [MenuItem("Arthalion/Otwórz folder zapisów", false, 40)]
        public static void OpenSaves()
        {
            string dir = Path.Combine(Application.persistentDataPath, "saves");
            Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(dir);
        }
    }
}
#endif
