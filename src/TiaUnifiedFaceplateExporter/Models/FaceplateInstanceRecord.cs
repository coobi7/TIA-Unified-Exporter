using System;
using System.Collections.Generic;

namespace TiaUnifiedFaceplateExporter.Models
{
    internal sealed class FaceplateInstanceRecord
    {
        internal FaceplateInstanceRecord(
            string projectName,
            string hmiDeviceName,
            string screenName,
            string faceplateType,
            string instanceName,
            int left,
            int top,
            uint width,
            uint height)
        {
            ProjectName = projectName;
            HmiDeviceName = hmiDeviceName;
            ScreenName = screenName;
            FaceplateType = faceplateType;
            InstanceName = instanceName;
            Left = left;
            Top = top;
            Width = width;
            Height = height;
            InstanceKey = string.Join("/", hmiDeviceName, screenName, instanceName);
            InterfaceAttributes = new SortedDictionary<string, InterfaceAttributeValue>(StringComparer.OrdinalIgnoreCase);
        }

        internal string InstanceKey { get; }

        internal string ProjectName { get; }

        internal string HmiDeviceName { get; }

        internal string ScreenName { get; }

        internal string FaceplateType { get; }

        internal string InstanceName { get; }

        internal int Left { get; }

        internal int Top { get; }

        internal uint Width { get; }

        internal uint Height { get; }

        internal SortedDictionary<string, InterfaceAttributeValue> InterfaceAttributes { get; }
    }

    internal sealed class InterfaceAttributeValue
    {
        internal InterfaceAttributeValue(string value, string valueType)
        {
            Value = value;
            ValueType = valueType;
        }

        internal string Value { get; }

        internal string ValueType { get; }
    }
}
