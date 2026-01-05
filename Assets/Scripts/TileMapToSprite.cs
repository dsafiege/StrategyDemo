using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;
using System.IO;

public class TilemapToTexture : EditorWindow
{
    Tilemap tilemap;
    string savePath = "Assets/TilemapSprite.png";

    [MenuItem("Tools/Tilemap To Texture")]
    public static void ShowWindow()
    {
        GetWindow<TilemapToTexture>("Tilemap To Texture");
    }

    void OnGUI()
    {
        tilemap = (Tilemap)EditorGUILayout.ObjectField("Tilemap", tilemap, typeof(Tilemap), true);
        savePath = EditorGUILayout.TextField("Save Path", savePath);

        if (GUILayout.Button("Bake Tilemap"))
        {
            if (tilemap != null)
                BakeTilemap();
            else
                Debug.LogError("Assign a Tilemap first!");
        }
    }

    void BakeTilemap()
    {
        BoundsInt bounds = tilemap.cellBounds;
        int width = bounds.size.x;
        int height = bounds.size.y;

        Texture2D tex = new Texture2D(width * 64, height * 64, TextureFormat.ARGB32, false); // 64 = tile size in pixels
        Color clearColor = new Color(0, 0, 0, 0);
        Color[] fill = new Color[tex.width * tex.height];
        for (int i = 0; i < fill.Length; i++) fill[i] = clearColor;
        tex.SetPixels(fill);

        foreach (Vector3Int pos in bounds.allPositionsWithin)
        {
            TileBase tile = tilemap.GetTile(pos);
            if (tile != null)
            {
                Sprite sprite = (tile as Tile).sprite;
                if (sprite != null)
                {
                    Texture2D tileTex = sprite.texture;
                    Rect rect = sprite.textureRect;

                    Color[] colors = tileTex.GetPixels(
                        (int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);

                    int x = (pos.x - bounds.xMin) * (int)rect.width;
                    int y = (pos.y - bounds.yMin) * (int)rect.height;

                    tex.SetPixels(x, y, (int)rect.width, (int)rect.height, colors);
                }
            }
        }

        tex.Apply();

        // Save PNG
        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes(savePath, bytes);
        AssetDatabase.Refresh();
        Debug.Log("Tilemap baked to PNG: " + savePath);

        // Set as Sprite
        TextureImporter importer = AssetImporter.GetAtPath(savePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
    }
}


