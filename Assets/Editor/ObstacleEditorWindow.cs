using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

/// Custom Unity Editor window for placing obstacles on the grid
public class ObstacleEditorWindow : EditorWindow
{
    private ObstacleData obstacleData;
    private Vector2 scrollPosition;
    private const float BUTTON_SIZE = 25f;
    private const float BUTTON_SPACING = 5f;

    /// Creates menu item to open the Obstacle Editor window
    [MenuItem("Tools/Crimson Tactics/Obstacle Editor")]
    public static void ShowWindow()
    {
        ObstacleEditorWindow window = GetWindow<ObstacleEditorWindow>("Obstacle Editor");
        window.minSize = new Vector2(400, 500);
        window.Show();
    }

    void OnGUI()
    {
        DrawHeader();
        DrawObstacleDataField();

        if (obstacleData == null)
        {
            DrawNoDataMessage();
            return;
        }

        DrawGridEditor();
        DrawControlButtons();
    }


    void DrawHeader()
    {
        EditorGUILayout.Space();
        GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel);
        headerStyle.fontSize = 16;
        headerStyle.alignment = TextAnchor.MiddleCenter;

        EditorGUILayout.LabelField("Obstacle Editor", headerStyle);
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Use this tool to place obstacles on your grid. Toggle buttons to add/remove obstacles.\n" +
            "Red buttons = Obstacles, Gray buttons = Empty tiles",
            MessageType.Info
        );

        EditorGUILayout.Space();
    }

    /// Draws the ObstacleData assignment field
    void DrawObstacleDataField()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Obstacle Data:", GUILayout.Width(100));

        ObstacleData newObstacleData = (ObstacleData)EditorGUILayout.ObjectField(
            obstacleData,
            typeof(ObstacleData),
            false
        );

        // If obstacle data changed, update it
        if (newObstacleData != obstacleData)
        {
            obstacleData = newObstacleData;
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();
    }

    /// Shows message when no ObstacleData is assigned
    void DrawNoDataMessage()
    {
        EditorGUILayout.HelpBox(
            "Please assign an Obstacle Data ScriptableObject above, or create a new one.",
            MessageType.Warning
        );

        EditorGUILayout.Space();

        if (GUILayout.Button("Create New Obstacle Data", GUILayout.Height(30)))
        {
            CreateNewObstacleData();
        }
    }

    /// Draws the 10x10 grid of toggle buttons
    void DrawGridEditor()
    {
        EditorGUILayout.LabelField("Grid Layout (Top view):", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        // Calculate the total width needed for the grid
        float totalWidth = (BUTTON_SIZE + BUTTON_SPACING) * obstacleData.gridWidth;

        EditorGUILayout.BeginVertical(GUILayout.Width(totalWidth));

        // Draw grid from top to bottom 
        for (int z = obstacleData.gridHeight - 1; z >= 0; z--)
        {
            EditorGUILayout.BeginHorizontal();


            EditorGUILayout.LabelField($"Row {z}:", GUILayout.Width(50));

            // Draw buttons for this row
            for (int x = 0; x < obstacleData.gridWidth; x++)
            {
                bool isObstacle = obstacleData.IsObstacle(x, z);

                // Set button color based on obstacle state
                Color originalColor = GUI.backgroundColor;
                GUI.backgroundColor = isObstacle ? Color.red : Color.gray;

                // Create toggle button
                bool newValue = GUILayout.Toggle(
                    isObstacle,
                    "", 
                    "Button", 
                    GUILayout.Width(BUTTON_SIZE),
                    GUILayout.Height(BUTTON_SIZE)
                );

                // Restore original color
                GUI.backgroundColor = originalColor;

                // If value changed, update the obstacle data
                if (newValue != isObstacle)
                {
                    // Record undo operation for editor
                    Undo.RecordObject(obstacleData, "Toggle Obstacle");

                    // Update the data
                    obstacleData.SetObstacle(x, z, newValue);

                    // Mark as dirty so Unity knows to save changes
                    EditorUtility.SetDirty(obstacleData);
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(2);
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.EndScrollView();
    }

    /// Draws control buttons for the editor
    void DrawControlButtons()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Controls:", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();

        // Clear all obstacles button
        if (GUILayout.Button("Clear All Obstacles", GUILayout.Height(25)))
        {
            if (EditorUtility.DisplayDialog(
                "Clear All Obstacles",
                "Are you sure you want to clear all obstacles?",
                "Yes",
                "Cancel"))
            {
                ClearAllObstacles();
            }
        }

        // Apply to scene button
        if (GUILayout.Button("Apply to Scene", GUILayout.Height(25)))
        {
            ApplyToScene();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        // Info about controls
        EditorGUILayout.HelpBox(
            "• Click buttons to toggle obstacles on/off\n" +
            "• Red = Obstacle, Gray = Empty\n" +
            "• 'Apply to Scene' updates obstacles in the running scene\n" +
            "• Changes are saved automatically",
            MessageType.Info
        );
    }


    /// Creates a new ObstacleData asset

    private void CreateNewObstacleData()
    {
        ObstacleData newData = CreateInstance<ObstacleData>();
        newData.InitializeGrid();

        string path = EditorUtility.SaveFilePanelInProject(
            "Save Obstacle Data",
            "ObstacleData",
            "asset",
            "Please enter a filename for the obstacle data",
            "Assets/ScriptableObjects"
        );

        if (!string.IsNullOrEmpty(path))
        {
            AssetDatabase.CreateAsset(newData, path);
            AssetDatabase.SaveAssets();
            obstacleData = newData;

            Debug.Log($"Created new Obstacle Data at: {path}");
        }
    }


    /// Clears all obstacles from the current obstacle data
    private void ClearAllObstacles()
    {
        if (obstacleData != null)
        {
            Undo.RecordObject(obstacleData, "Clear All Obstacles");
            obstacleData.ClearAllObstacles();
            EditorUtility.SetDirty(obstacleData);

            Debug.Log("Cleared all obstacles");
        }
    }


    /// Applies current obstacle configuration to the scene
    private void ApplyToScene()
    {
        ObstacleManager manager = FindObjectOfType<ObstacleManager>();
        if (manager != null)
        {
            manager.GenerateObstacles();
            Debug.Log("Applied obstacles to scene");
        }
        else
        {
            EditorUtility.DisplayDialog(
                "No Obstacle Manager",
                "No Obstacle Manager found in the scene!\n\nPlease add an ObstacleManager component to a GameObject in your scene.",
                "OK"
            );
        }
    }
}
