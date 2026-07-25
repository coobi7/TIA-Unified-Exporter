using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Siemens.Engineering;
using Siemens.Engineering.HmiUnified;
using Siemens.Engineering.HmiUnified.UI.Base;
using Siemens.Engineering.HmiUnified.UI.Controls;
using Siemens.Engineering.HW;
using Siemens.Engineering.HW.Features;
using TiaUnifiedFaceplateExporter.Models;

namespace TiaUnifiedFaceplateExporter.Tia
{
    internal sealed class UnifiedProjectScanner
    {
        internal ScanResult Scan(Project project, string hmiDeviceName)
        {
            var contexts = FindUnifiedHmiSoftware(project)
                .Where(context => string.IsNullOrWhiteSpace(hmiDeviceName) || string.Equals(context.DeviceName, hmiDeviceName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (!string.IsNullOrWhiteSpace(hmiDeviceName) && contexts.Count == 0)
            {
                throw new InvalidOperationException("No WinCC Unified HMI device named '" + hmiDeviceName + "' was found.");
            }

            var records = new List<FaceplateInstanceRecord>();
            var screenCount = 0;

            foreach (var context in contexts)
            {
                TraverseScreensAndFolders(context.Software, records, project.Name, context.DeviceName, ref screenCount);
            }

            return new ScanResult(project.Name, records, contexts.Count, screenCount);
        }

        private void TraverseScreensAndFolders(dynamic parent, List<FaceplateInstanceRecord> records, string projectName, string deviceName, ref int screenCount)
        {
            try
            {
                if (parent.Screens != null)
                {
                    foreach (HmiScreenBase screenBase in parent.Screens)
                    {
                        screenCount++;
                        TraverseScreenItems(((dynamic)screenBase).ScreenItems, records, projectName, deviceName, screenBase.Name);
                    }
                }
            }
            catch { }

            try
            {
                if (parent.Folders != null)
                {
                    foreach (var folder in parent.Folders)
                    {
                        TraverseScreensAndFolders(folder, records, projectName, deviceName, ref screenCount);
                    }
                }
            }
            catch { }

            try
            {
                if (parent.ScreenFolders != null)
                {
                    foreach (var folder in parent.ScreenFolders)
                    {
                        TraverseScreensAndFolders(folder, records, projectName, deviceName, ref screenCount);
                    }
                }
            }
            catch { }

            try
            {
                if (parent.ScreenGroups != null)
                {
                    foreach (var group in parent.ScreenGroups)
                    {
                        TraverseScreensAndFolders(group, records, projectName, deviceName, ref screenCount);
                    }
                }
            }
            catch { }

            try
            {
                if (parent.Groups != null)
                {
                    foreach (var group in parent.Groups)
                    {
                        TraverseScreensAndFolders(group, records, projectName, deviceName, ref screenCount);
                    }
                }
            }
            catch { }
        }

        private void TraverseScreenItems(dynamic screenItems, List<FaceplateInstanceRecord> records, string projectName, string deviceName, string screenName)
        {
            if (screenItems == null) return;

            foreach (var screenItem in screenItems)
            {
                if (screenItem is HmiFaceplateContainer faceplate)
                {
                    records.Add(ReadFaceplate(projectName, deviceName, screenName, faceplate));
                }
                else
                {
                    try
                    {
                        var children = ((dynamic)screenItem).ScreenItems;
                        if (children != null)
                        {
                            TraverseScreenItems(children, records, projectName, deviceName, screenName);
                        }
                    }
                    catch
                    {
                        // 忽略不支持 ScreenItems 的元素
                    }
                }
            }
        }

        private static FaceplateInstanceRecord ReadFaceplate(string projectName, string hmiDeviceName, string screenName, HmiFaceplateContainer faceplate)
        {
            var record = new FaceplateInstanceRecord(
                projectName,
                hmiDeviceName,
                screenName,
                faceplate.ContainedType ?? string.Empty,
                faceplate.Name,
                faceplate.Left,
                faceplate.Top,
                faceplate.Width,
                faceplate.Height);

            foreach (var interfaceEntry in faceplate.Interface)
            {
                var value = interfaceEntry.Value;
                var rawValue = value == null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
                var displayValue = SiemensXmlTextHelper.ExtractPlainText(rawValue);
                var valueType = value == null ? string.Empty : value.GetType().FullName ?? value.GetType().Name;
                record.InterfaceAttributes[interfaceEntry.PropertyName] = new InterfaceAttributeValue(displayValue, valueType);
            }

            return record;
        }

        private static IEnumerable<UnifiedHmiContext> FindUnifiedHmiSoftware(Project project)
        {
            foreach (Device device in project.Devices)
            {
                foreach (var deviceItem in Flatten(device.DeviceItems))
                {
                    var container = deviceItem.GetService<SoftwareContainer>();
                    var hmiSoftware = container == null ? null : container.Software as HmiSoftware;
                    if (hmiSoftware != null)
                    {
                        yield return new UnifiedHmiContext(device.Name, hmiSoftware);
                    }
                }
            }
        }

        private static IEnumerable<DeviceItem> Flatten(DeviceItemComposition deviceItems)
        {
            foreach (DeviceItem deviceItem in deviceItems)
            {
                yield return deviceItem;

                foreach (var child in Flatten(deviceItem.DeviceItems))
                {
                    yield return child;
                }
            }
        }

        private sealed class UnifiedHmiContext
        {
            internal UnifiedHmiContext(string deviceName, HmiSoftware software)
            {
                DeviceName = deviceName;
                Software = software;
            }

            internal string DeviceName { get; }

            internal HmiSoftware Software { get; }
        }
    }
}
