namespace Unity.Robotics.UrdfImporter
{
    /// <summary>Stable, read-only naming and type metadata. JointName is the API lookup key.</summary>
    public readonly struct UrdfJointInfo
    {
        public string JointName { get; }
        public string OriginalJointName { get; }
        public UrdfJoint.JointTypes JointType { get; }
        public bool IsControllable { get; }

        public UrdfJointInfo(UrdfJointBinding binding)
        {
            JointName = binding != null ? binding.JointName : string.Empty;
            OriginalJointName = binding != null ? binding.OriginalJointName : string.Empty;
            JointType = binding != null ? binding.JointType : UrdfJoint.JointTypes.Fixed;
            IsControllable = binding != null && binding.IsControllable;
        }
    }
}
