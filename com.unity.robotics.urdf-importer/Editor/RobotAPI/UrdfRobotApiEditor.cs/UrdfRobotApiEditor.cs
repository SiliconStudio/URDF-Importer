using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.Robotics.UrdfImporter.Editor
{
    /// <summary>Small read-only joint name browser. Does not change physics, joints, or the Registry.</summary>
    [CustomEditor(typeof(UrdfRobotApi))]
    public class UrdfRobotApiEditor : UnityEditor.Editor
    {
        private sealed class JointRow
        {
            public string Name;
            public UrdfJoint.JointTypes Type;
            public bool Valid;
            public bool Controllable;
            public GameObject JointObject;
        }

        private readonly List<JointRow> rows = new List<JointRow>();
        private SerializedProperty bindings;
        private string search = string.Empty;
        private bool showFixed;

        private void OnEnable() => bindings = serializedObject.FindProperty("jointBindings");

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (bindings == null)
            {
                EditorGUILayout.HelpBox("jointBindings not found. Check the Runtime UrdfRobotApi version.", MessageType.Error);
                return;
            }

            LoadRows();
            UrdfRobotApi robot = (UrdfRobotApi)target;
            int count = 0;
            foreach (JointRow row in rows) if (row.Controllable) count++;

            EditorGUILayout.LabelField("Joint Names", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Import Rule", robot.HasImportedJointNameRule
                ? (robot.ImportedJointNameRule == ImportSettings.JointNameRule.Urdf ? "URDF" : "URDF Importer (Generated)")
                : "Legacy / Unspecified");
            EditorGUILayout.LabelField("Controllable / Total", $"{count} / {rows.Count}");
            search = EditorGUILayout.TextField("Search", search);
            showFixed = EditorGUILayout.ToggleLeft("Show fixed / unsupported joints", showFixed);

            int errors = 0;
            foreach (JointRow row in rows) if (!row.Valid) errors++;
            if (errors > 0)
                EditorGUILayout.HelpBox($"{errors} invalid/stale binding(s). Use the component context menu > Rebuild Joint Registry.", MessageType.Warning);
            if (rows.Count == 0)
                EditorGUILayout.HelpBox("No joints found in the Registry.", MessageType.Info);

            int visible = 0;
            foreach (JointRow row in rows)
            {
                if (!showFixed && !row.Controllable) continue;
                if (!string.IsNullOrEmpty(search) && (row.Name == null ||
                    row.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                visible++;

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.SelectableLabel(row.Name ?? "", EditorStyles.textField,
                        GUILayout.Height(EditorGUIUtility.singleLineHeight), GUILayout.ExpandHeight(false));
                    GUILayout.Label(row.Type.ToString(), EditorStyles.miniLabel, GUILayout.Width(78));
                    using (new EditorGUI.DisabledScope(!row.Valid))
                    {
                        if (GUILayout.Button(new GUIContent("Copy", "Copy the exact name accepted by UrdfRobotApi"),
                            EditorStyles.miniButton, GUILayout.Width(45)))
                            EditorGUIUtility.systemCopyBuffer = row.Name;
                    }
                    using (new EditorGUI.DisabledScope(row.JointObject == null))
                    {
                        if (GUILayout.Button(new GUIContent("Locate", "Select and highlight the joint GameObject in Hierarchy"),
                            EditorStyles.miniButton, GUILayout.Width(54)))
                        {
                            Selection.activeGameObject = row.JointObject;
                            EditorGUIUtility.PingObject(row.JointObject);
                        }
                    }
                }
            }

            if (visible == 0 && rows.Count > 0)
                EditorGUILayout.LabelField("No matching joints.", EditorStyles.miniLabel);

        }

        private void LoadRows()
        {
            rows.Clear();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < bindings.arraySize; i++)
            {
                SerializedProperty element = bindings.GetArrayElementAtIndex(i);
                SerializedProperty name = element.FindPropertyRelative("jointName");
                SerializedProperty type = element.FindPropertyRelative("jointType");
                SerializedProperty joint = element.FindPropertyRelative("urdfJoint");
                SerializedProperty body = element.FindPropertyRelative("articulationBody");
                if (name == null || type == null || joint == null || body == null) continue;

                var item = new JointRow
                {
                    Name = name.stringValue,
                    Type = (UrdfJoint.JointTypes)type.enumValueIndex
                };
                UrdfJoint jointComponent = joint.objectReferenceValue as UrdfJoint;
                ArticulationBody articulation = body.objectReferenceValue as ArticulationBody;
                item.JointObject = articulation != null ? articulation.gameObject :
                                   jointComponent != null ? jointComponent.gameObject : null;
                item.Valid = !string.IsNullOrWhiteSpace(item.Name) && jointComponent != null &&
                             articulation != null && jointComponent.jointName == item.Name &&
                             jointComponent.JointType == item.Type;
                rows.Add(item);
                if (!string.IsNullOrEmpty(item.Name))
                    counts[item.Name] = counts.TryGetValue(item.Name, out int count) ? count + 1 : 1;
            }
            foreach (JointRow row in rows)
            {
                if (counts.TryGetValue(row.Name ?? "", out int count) && count > 1) row.Valid = false;
                row.Controllable = row.Valid && (row.Type == UrdfJoint.JointTypes.Revolute ||
                    row.Type == UrdfJoint.JointTypes.Continuous || row.Type == UrdfJoint.JointTypes.Prismatic);
            }
        }
    }
}
