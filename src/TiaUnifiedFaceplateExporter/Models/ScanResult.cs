using System.Collections.Generic;

namespace TiaUnifiedFaceplateExporter.Models
{
    internal sealed class ScanResult
    {
        internal ScanResult(string projectName, IReadOnlyList<FaceplateInstanceRecord> instances, int hmiDeviceCount, int screenCount)
        {
            ProjectName = projectName;
            Instances = instances;
            HmiDeviceCount = hmiDeviceCount;
            ScreenCount = screenCount;
        }

        internal string ProjectName { get; }

        internal IReadOnlyList<FaceplateInstanceRecord> Instances { get; }

        internal int HmiDeviceCount { get; }

        internal int ScreenCount { get; }
    }
}
