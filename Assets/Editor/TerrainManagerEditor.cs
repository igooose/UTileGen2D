using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TerrainManager))]
public class TerrainManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        GUILayout.Space(10);

        TerrainManager manager = (TerrainManager)target;

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Generate"))
        {
            manager.GenerateEntireMap();
        }

        if (GUILayout.Button("Clear"))
        {
            manager.Clear();
        }

        EditorGUILayout.EndHorizontal();
    }
}
