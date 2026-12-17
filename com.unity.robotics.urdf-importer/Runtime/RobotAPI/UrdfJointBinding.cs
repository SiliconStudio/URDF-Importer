using System;
using UnityEngine;

namespace Unity.Robotics.UrdfImporter
{
    /// <summary>Serialized connection between a URDF joint name and its Unity components.</summary>
    [Serializable]
    public class UrdfJointBinding
    {
        [SerializeField] private string jointName;
        [SerializeField] private string originalJointName;
        [SerializeField] private UrdfJoint.JointTypes jointType;
        [SerializeField] private UrdfJoint urdfJoint;
        [SerializeField] private ArticulationBody articulationBody;

        public string JointName => jointName;
        public string OriginalJointName => string.IsNullOrEmpty(originalJointName) ? jointName : originalJointName;
        public UrdfJoint.JointTypes JointType => jointType;
        public UrdfJoint UrdfJoint => urdfJoint;
        public ArticulationBody ArticulationBody => articulationBody;
        public bool IsValid => urdfJoint != null && articulationBody != null &&
                               !string.IsNullOrWhiteSpace(jointName) && urdfJoint.jointName == jointName;
        public bool IsControllable => IsValid &&
            (jointType == UrdfJoint.JointTypes.Revolute ||
             jointType == UrdfJoint.JointTypes.Continuous ||
             jointType == UrdfJoint.JointTypes.Prismatic);

        public UrdfJointBinding(UrdfJoint source) : this(source, source != null ? source.jointName : string.Empty) { }

        public UrdfJointBinding(UrdfJoint source, string originalName)
        {
            urdfJoint = source;
            jointName = source != null ? source.jointName : string.Empty;
            originalJointName = string.IsNullOrEmpty(originalName) ? jointName : originalName;
            jointType = source != null ? source.JointType : UrdfJoint.JointTypes.Fixed;
            articulationBody = source != null ? source.GetComponent<ArticulationBody>() : null;
        }
    }
}
