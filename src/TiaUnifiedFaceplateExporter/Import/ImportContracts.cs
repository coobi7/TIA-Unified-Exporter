using System;
using System.Collections.Generic;

namespace TiaUnifiedFaceplateExporter.Import
{
    internal sealed class InterfaceAttributeChange
    {
        internal string InstanceKey { get; set; } = string.Empty;

        internal string ProjectName { get; set; } = string.Empty;

        internal string InterfaceName { get; set; } = string.Empty;

        internal string ExistingValue { get; set; } = string.Empty;

        internal string RequestedValue { get; set; } = string.Empty;
    }

    internal sealed class ImportPreview
    {
        internal IList<InterfaceAttributeChange> Changes { get; } = new List<InterfaceAttributeChange>();

        internal IList<string> ValidationErrors { get; } = new List<string>();
    }

    internal interface IFaceplateConfigurationWriter
    {
        ImportPreview Preview(IEnumerable<InterfaceAttributeChange> changes);

        void Apply(ImportPreview preview);
    }
}
