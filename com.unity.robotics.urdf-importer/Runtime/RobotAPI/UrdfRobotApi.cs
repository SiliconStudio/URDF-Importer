using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Robotics.UrdfImporter
{
    /// <summary>
    /// Machine-independent API for imported URDF robots.
    /// World-space pose uses Unity coordinates. Rotational joints use radians; prismatic joints use meters.
    /// This component does not read input or change joints on its own.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UrdfRobot))]
    public class UrdfRobotApi : MonoBehaviour
    {
        [SerializeField] private List<UrdfJointBinding> jointBindings = new List<UrdfJointBinding>();
        [SerializeField] private ImportSettings.JointNameRule importedJointNameRule = ImportSettings.JointNameRule.Urdf;
        [SerializeField] private bool hasImportedJointNameRule;
        private readonly Dictionary<string, UrdfJointBinding> jointMap = new Dictionary<string, UrdfJointBinding>(StringComparer.Ordinal);
        private ArticulationBody rootBody;

        public int JointCount => jointBindings.Count;
        public bool HasImportedJointNameRule => hasImportedJointNameRule;
        public ImportSettings.JointNameRule ImportedJointNameRule => importedJointNameRule;

        private void Awake()
        {
            if (jointBindings == null || jointBindings.Count == 0 || !BuildLookup()) RebuildJointRegistry();
        }

        /// <summary>Called during import after the chosen joint names have been applied.</summary>
        public bool InitializeFromImport(ImportSettings.JointNameRule rule, IDictionary<UrdfJoint, string> originalNames)
        {
            importedJointNameRule = rule;
            hasImportedJointNameRule = true;
            return RebuildJointRegistry(originalNames);
        }

        /// <summary>Scans the hierarchy and preserves any already-recorded URDF original names.</summary>
        public bool RebuildJointRegistry() => RebuildJointRegistry(null);

        private bool RebuildJointRegistry(IDictionary<UrdfJoint, string> importedOriginals)
        {
            var previous = new Dictionary<UrdfJoint, string>();
            if (jointBindings != null)
            {
                foreach (UrdfJointBinding binding in jointBindings)
                    if (binding != null && binding.UrdfJoint != null && !previous.ContainsKey(binding.UrdfJoint))
                        previous.Add(binding.UrdfJoint, binding.OriginalJointName);
            }

            if (jointBindings == null) jointBindings = new List<UrdfJointBinding>();
            jointBindings.Clear();
            foreach (UrdfJoint joint in GetComponentsInChildren<UrdfJoint>(true))
            {
                string originalName;
                if (importedOriginals != null && importedOriginals.TryGetValue(joint, out originalName)) { }
                else if (previous.TryGetValue(joint, out originalName)) { }
                else originalName = joint.jointName; // Existing legacy model: original name may be unrecoverable.
                jointBindings.Add(new UrdfJointBinding(joint, originalName));
            }
            return BuildLookup();
        }

        // Rare manual maintenance; not a button in the compact Inspector.
        [ContextMenu("Rebuild Joint Registry")]
        private void RebuildJointRegistryFromContextMenu()
        {
            bool valid = RebuildJointRegistry();
            Debug.Log($"[URDF][RobotApi] Rebuild Robot={name}, Valid={valid}, Count={JointCount}", this);
        }

        /// <summary>Validates the serialized registry and refreshes its runtime lookup.</summary>
        public bool ValidateJointRegistry() => BuildLookup();

        private bool BuildLookup()
        {
            jointMap.Clear();
            HashSet<string> duplicateNames = new HashSet<string>(StringComparer.Ordinal);
            bool valid = true;
            foreach (UrdfJointBinding binding in jointBindings)
            {
                if (binding == null || !binding.IsValid)
                {
                    Debug.LogWarning("[URDF][RobotApi] Invalid joint binding on " + name, this);
                    valid = false;
                    continue;
                }
                if (binding.UrdfJoint.JointType != binding.JointType ||
                    !IsBodyTypeCompatible(binding))
                {
                    Debug.LogWarning("[URDF][RobotApi] Joint type mismatch: " + binding.JointName, this);
                    valid = false;
                    continue;
                }
                if (jointMap.ContainsKey(binding.JointName) || duplicateNames.Contains(binding.JointName))
                {
                    if (duplicateNames.Add(binding.JointName))
                        Debug.LogError("[URDF][RobotApi] Duplicate joint name: " + binding.JointName, this);
                    jointMap.Remove(binding.JointName); // Never resolve a duplicate to an arbitrary joint.
                    valid = false;
                    continue;
                }
                jointMap.Add(binding.JointName, binding);
            }
            // Only a true articulation root can receive TeleportRoot().
            rootBody = null;
            foreach (ArticulationBody body in GetComponentsInChildren<ArticulationBody>(true))
            {
                if (body.isRoot) { rootBody = body; break; }
            }
            return valid && jointBindings.Count > 0;
        }

        private static bool IsBodyTypeCompatible(UrdfJointBinding binding)
        {
            ArticulationJointType bodyType = binding.ArticulationBody.jointType;
            switch (binding.JointType)
            {
                case UrdfJoint.JointTypes.Revolute:
                case UrdfJoint.JointTypes.Continuous:
                    return bodyType == ArticulationJointType.RevoluteJoint;
                case UrdfJoint.JointTypes.Prismatic:
                    return bodyType == ArticulationJointType.PrismaticJoint;
                case UrdfJoint.JointTypes.Fixed:
                    return bodyType == ArticulationJointType.FixedJoint;
                default:
                    return true; // Multi-DOF types are discoverable but not controllable by this API.
            }
        }

        private bool TryFindJoint(string jointName, out UrdfJointBinding binding)
        {
            binding = null;
            if (jointMap.Count == 0 && jointBindings.Count > 0) BuildLookup();
            return !string.IsNullOrEmpty(jointName) && jointMap.TryGetValue(jointName, out binding);
        }

        public IReadOnlyList<string> GetJointNames(bool controllableOnly = false)
        {
            if (jointMap.Count == 0 && jointBindings.Count > 0) BuildLookup();
            List<string> names = new List<string>();
            foreach (UrdfJointBinding binding in jointBindings)
            {
                if (binding != null && jointMap.ContainsKey(binding.JointName) &&
                    (!controllableOnly || binding.IsControllable))
                    names.Add(binding.JointName);
            }
            return names;
        }

        public IReadOnlyList<UrdfJointInfo> GetJoints()
        {
            List<UrdfJointInfo> infos = new List<UrdfJointInfo>();
            foreach (UrdfJointBinding binding in jointBindings)
                if (binding != null) infos.Add(new UrdfJointInfo(binding));
            return infos;
        }

        public bool TryGetJointInfo(string jointName, out UrdfJointInfo info)
        {
            info = default;
            if (!TryFindJoint(jointName, out UrdfJointBinding binding)) return false;
            info = new UrdfJointInfo(binding);
            return true;
        }

        public void SetModelPosition(Vector3 position) => SetModelPose(position, transform.rotation);
        public void SetModelRotation(Quaternion rotation) => SetModelPose(transform.position, rotation);

        /// <summary>
        /// Sets the robot object's Unity world pose. When playing, teleports its articulation root too.
        /// This is a pose update, not a simulated tracked-vehicle drive command.
        /// </summary>
        public void SetModelPose(Vector3 position, Quaternion rotation)
        {
            // Preserve the root articulation body's offset from the robot GameObject.
            if (rootBody == null) FindRootBody();
            if (Application.isPlaying && rootBody != null)
            {
                Quaternion inverse = Quaternion.Inverse(transform.rotation);
                Vector3 bodyOffset = inverse * (rootBody.transform.position - transform.position);
                Quaternion bodyRotationOffset = inverse * rootBody.transform.rotation;
                transform.SetPositionAndRotation(position, rotation);
                rootBody.TeleportRoot(position + rotation * bodyOffset, rotation * bodyRotationOffset);
            }
            else transform.SetPositionAndRotation(position, rotation);
        }

        private void FindRootBody()
        {
            foreach (ArticulationBody body in GetComponentsInChildren<ArticulationBody>(true))
            {
                if (body.isRoot) { rootBody = body; return; }
            }
        }

        /// <summary>Sets an absolute drive target: radians for rotation, meters for prismatic joints.</summary>
        public bool TrySetJointPosition(string jointName, float position)
        {
            if (!TryFindJoint(jointName, out UrdfJointBinding binding) || !binding.IsControllable ||
                float.IsNaN(position) || float.IsInfinity(position)) return false;

            ArticulationBody body = binding.ArticulationBody;
            ArticulationDrive drive = body.xDrive;
            bool rotating = binding.JointType != UrdfJoint.JointTypes.Prismatic;
            float target = rotating ? position * Mathf.Rad2Deg : position;

            if (binding.JointType == UrdfJoint.JointTypes.Revolute &&
                body.twistLock == ArticulationDofLock.LimitedMotion && drive.lowerLimit < drive.upperLimit)
                target = Mathf.Clamp(target, drive.lowerLimit, drive.upperLimit);
            else if (binding.JointType == UrdfJoint.JointTypes.Prismatic &&
                     body.linearLockX == ArticulationDofLock.LimitedMotion && drive.lowerLimit < drive.upperLimit)
                target = Mathf.Clamp(target, drive.lowerLimit, drive.upperLimit);

            drive.target = target;
            body.xDrive = drive;
            return true;
        }

        /// <summary>Convenience API specifically for revolute and continuous joints.</summary>
        public bool TrySetJointRotation(string jointName, float angleRadians)
        {
            if (!TryFindJoint(jointName, out UrdfJointBinding binding) ||
                (binding.JointType != UrdfJoint.JointTypes.Revolute &&
                 binding.JointType != UrdfJoint.JointTypes.Continuous)) return false;
            return TrySetJointPosition(jointName, angleRadians);
        }

        /// <summary>Reads the current physical joint position, not the drive target. Play Mode only.</summary>
        public bool TryGetJointPosition(string jointName, out float position)
        {
            position = 0f;
            if (!Application.isPlaying || !TryFindJoint(jointName, out UrdfJointBinding binding) ||
                !binding.IsControllable) return false;

            ArticulationBody body = binding.ArticulationBody;
            int axis = binding.UrdfJoint.xAxis;
            if (axis < 0 || axis >= body.dofCount) return false;
            position = body.jointPosition[axis]; // Unity reduced coordinates: radians or meters.
            return true;
        }

        /// <summary>Reads the drive target using the same external units as TrySetJointPosition.</summary>
        public bool TryGetJointTarget(string jointName, out float target)
        {
            target = 0f;
            if (!TryFindJoint(jointName, out UrdfJointBinding binding) || !binding.IsControllable) return false;
            float value = binding.ArticulationBody.xDrive.target;
            target = binding.JointType == UrdfJoint.JointTypes.Prismatic ? value : value * Mathf.Deg2Rad;
            return true;
        }
    }
}
