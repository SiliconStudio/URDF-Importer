using System.Collections;
using System.Collections.Generic;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;

namespace Unity.Robotics.UrdfImporter.Editor
{
    public class FileImportMenu : EditorWindow
    {
        public string urdfFile;
        public ImportSettings settings = new ImportSettings();
        private bool showLoadBar;
        private static readonly string[] JointRuleLabels =
        {
            "URDF File",
            "Unique"
        };

        private void Awake() => titleContent = new GUIContent("URDF Import Settings");

        private void OnGUI()
        {
            // Keep the URDF Importer's original section-heading style for every section.
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 13
            };

            if (minSize.y < 280f) minSize = new Vector2(Mathf.Max(500f, minSize.x), 280f);
            GUILayout.Space(10);
            GUILayout.Label("Select Axis Type", titleStyle);
            GUILayout.Space(5);
            settings.chosenAxis = (ImportSettings.axisType)EditorGUILayout.EnumPopup("Axis Type", settings.chosenAxis);

            GUILayout.Space(10);
            GUILayout.Label("Select Convex Decomposer", titleStyle);
            GUILayout.Space(5);
            settings.convexMethod = (ImportSettings.convexDecomposer)EditorGUILayout.EnumPopup("Mesh Decomposer", settings.convexMethod);
            settings.OverwriteExistingPrefabs = EditorGUILayout.Toggle("Overwrite Existing Prefabs", settings.OverwriteExistingPrefabs);

            GUILayout.Space(10);
            GUILayout.Label("Select Joint Name Format", titleStyle);
            GUILayout.Space(5);
            int choice = (int)settings.jointNameRule;
            choice = EditorGUILayout.Popup("Format", choice, JointRuleLabels);
            settings.jointNameRule = (ImportSettings.JointNameRule)choice;

            GUILayout.Space(10);
            using (new EditorGUI.DisabledScope(showLoadBar))
            {
                if (GUILayout.Button("Import URDF"))
                {
                    if (string.IsNullOrEmpty(urdfFile))
                        EditorUtility.DisplayDialog("URDF Import", "No URDF file selected.", "OK");
                    else
                    {
                        settings.linksLoaded = 0;
                        settings.totalLinks = 0;
                        showLoadBar = true;
                        EditorCoroutineUtility.StartCoroutine(ImportAndClose(), this);
                    }
                }
            }

            if (showLoadBar)
            {
                float progress = settings.totalLinks <= 0 ? 0f : Mathf.Clamp01((float)settings.linksLoaded / settings.totalLinks);
                Rect rect = GUILayoutUtility.GetRect(10, 20, GUILayout.ExpandWidth(true));
                EditorGUI.ProgressBar(rect, progress, $"{settings.linksLoaded}/{settings.totalLinks} Links Loaded");
                // Do not close at 100%: PostCreate() runs after the final link yield.
            }
        }

        private IEnumerator ImportAndClose()
        {
            // Keep this EditorWindow alive until ImportPipelinePostCreate has completed.
            IEnumerator<GameObject> operation = UrdfRobotExtensions.Create(urdfFile, settings, true);
            while (operation.MoveNext()) yield return null;
            showLoadBar = false;
            Close();
        }

        private void OnInspectorUpdate() => Repaint();
    }
}
