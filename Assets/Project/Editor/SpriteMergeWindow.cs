using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Project.Editor
{
    public class SpriteMergeWindow : EditorWindow
    {
        enum LayoutDirection
        {
            Horizontal,
            Vertical,
        }

        LayoutDirection layoutDirection = LayoutDirection.Horizontal;
        string outputFileName = "";
        readonly List<Texture2D> selectedTextures = new();

        [MenuItem("Tools/Sprite Merge")]
        static void Open()
        {
            GetWindow<SpriteMergeWindow>("Sprite Merge");
        }

        void OnEnable()
        {
            SyncSelectedTextures();
        }

        void OnGUI()
        {
            var textures = selectedTextures;

            EditorGUILayout.LabelField("選択中のTexture（クリックした順）", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
            {
                foreach (var texture in textures)
                {
                    EditorGUILayout.ObjectField(texture, typeof(Texture2D), false);
                }
            }

            EditorGUILayout.Space();
            layoutDirection = (LayoutDirection)EditorGUILayout.EnumPopup("並び方向", layoutDirection);
            outputFileName = EditorGUILayout.TextField("出力ファイル名", outputFileName);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(textures.Count < 2))
            {
                if (GUILayout.Button("Merge"))
                {
                    Merge(textures);
                }
            }
        }

        void OnSelectionChange()
        {
            SyncSelectedTextures();
            Repaint();
        }

        // 名前順ではなく選択した順を保つため、Selection の変化をここで差分反映する。
        // 選択解除されたものは取り除き、新規に選択されたものだけを末尾に追加する
        void SyncSelectedTextures()
        {
            var currentSelection = Selection.GetFiltered<Texture2D>(SelectionMode.Assets);

            selectedTextures.RemoveAll(texture => !currentSelection.Contains(texture));

            foreach (var texture in currentSelection)
            {
                if (!selectedTextures.Contains(texture)) selectedTextures.Add(texture);
            }
        }

        void Merge(List<Texture2D> textures)
        {
            var width = textures[0].width;
            var height = textures[0].height;
            if (textures.Any(texture => texture.width != width || texture.height != height))
            {
                EditorUtility.DisplayDialog("Sprite Merge", "選択したTextureのサイズが一致していません", "OK");
                return;
            }

            var fileName = string.IsNullOrEmpty(outputFileName) ? $"{textures[0].name}_Merged" : outputFileName;
            var sourceDirectory = Path.GetDirectoryName(AssetDatabase.GetAssetPath(textures[0]));
            var outputPath = $"{sourceDirectory}/{fileName}.png".Replace("\\", "/");

            if (File.Exists(outputPath))
            {
                var overwrite = EditorUtility.DisplayDialog(
                    "Sprite Merge",
                    $"{fileName}.png は既に存在します。上書きしますか？",
                    "上書き",
                    "キャンセル"
                );
                if (!overwrite)
                {
                    return;
                }
            }

            var mergedWidth = layoutDirection == LayoutDirection.Horizontal ? width * textures.Count : width;
            var mergedHeight = layoutDirection == LayoutDirection.Horizontal ? height : height * textures.Count;

            var mergedTexture = new Texture2D(mergedWidth, mergedHeight, TextureFormat.RGBA32, false);
            mergedTexture.SetPixels32(new Color32[mergedWidth * mergedHeight]);

            for (var index = 0; index < textures.Count; index++)
            {
                var readableTexture = LoadReadableTexture(textures[index]);
                var x = layoutDirection == LayoutDirection.Horizontal ? index * width : 0;
                var y = layoutDirection == LayoutDirection.Horizontal ? 0 : mergedHeight - (index + 1) * height;
                mergedTexture.SetPixels32(x, y, width, height, readableTexture.GetPixels32());
                DestroyImmediate(readableTexture);
            }

            File.WriteAllBytes(outputPath, mergedTexture.EncodeToPNG());
            DestroyImmediate(mergedTexture);

            AssetDatabase.ImportAsset(outputPath);
            ApplySpriteSheetSettings(outputPath, width, height, textures.Count);
            AssetDatabase.Refresh();

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Texture2D>(outputPath);
        }

        static Texture2D LoadReadableTexture(Texture2D source)
        {
            var bytes = File.ReadAllBytes(AssetDatabase.GetAssetPath(source));
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(bytes);
            return texture;
        }

        void ApplySpriteSheetSettings(string assetPath, int cellWidth, int cellHeight, int frameCount)
        {
            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            textureImporter.textureType = TextureImporterType.Sprite;
            textureImporter.spriteImportMode = SpriteImportMode.Multiple;

            var spriteDataProviderFactories = new SpriteDataProviderFactories();
            spriteDataProviderFactories.Init();
            var spriteEditorDataProvider = spriteDataProviderFactories.GetSpriteEditorDataProviderFromObject(textureImporter);
            spriteEditorDataProvider.InitSpriteEditorDataProvider();

            var baseName = Path.GetFileNameWithoutExtension(assetPath);
            var spriteRectList = new List<SpriteRect>();
            for (var index = 0; index < frameCount; index++)
            {
                var x = layoutDirection == LayoutDirection.Horizontal ? index * cellWidth : 0;
                var y = layoutDirection == LayoutDirection.Horizontal ? 0 : (frameCount - 1 - index) * cellHeight;
                spriteRectList.Add(new SpriteRect
                {
                    name = $"{baseName}_{index}",
                    rect = new Rect(x, y, cellWidth, cellHeight),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate(),
                });
            }

            spriteEditorDataProvider.SetSpriteRects(spriteRectList.ToArray());

            var spriteNameFileIdDataProvider = spriteEditorDataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            var spriteNameFileIdPairList = spriteRectList
                .Select(spriteRect => new SpriteNameFileIdPair(spriteRect.name, spriteRect.spriteID))
                .ToList();
            spriteNameFileIdDataProvider.SetNameFileIdPairs(spriteNameFileIdPairList);

            spriteEditorDataProvider.Apply();
            textureImporter.SaveAndReimport();
        }
    }
}
