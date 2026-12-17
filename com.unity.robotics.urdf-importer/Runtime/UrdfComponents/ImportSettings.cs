using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Robotics.UrdfImporter
{
    public class ImportSettings
    {
        public enum axisType
        {
            yAxis,
            zAxis,
        }

        public enum convexDecomposer
        {
            unity,
            vHACD,
        }

        // The API key is decided once, during import (not when entering Play Mode).
        public enum JointNameRule { Urdf, ImporterGenerated }

        public axisType chosenAxis = axisType.yAxis;
        public convexDecomposer convexMethod = convexDecomposer.vHACD;
        public JointNameRule jointNameRule = JointNameRule.Urdf;

        public bool OverwriteExistingPrefabs { get; set; } = false;

        public int linksLoaded = 0;
        public int totalLinks = 0;

        static public ImportSettings DefaultSettings()
        {
            return new ImportSettings();
        }
    }
}
