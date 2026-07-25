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
using TiaUnifiedFaceplateExporter.Import;

namespace TiaUnifiedFaceplateExporter.Tia
{
    internal sealed class UnifiedProjectUpdater : IFaceplateConfigurationWriter
    {
        private readonly Project _project;
        private readonly AuditLogger _logger;
        private readonly string _hmiDeviceName;

        internal UnifiedProjectUpdater(Project project, AuditLogger logger, string hmiDeviceName = "")
        {
            _project = project;
            _logger = logger;
            _hmiDeviceName = hmiDeviceName;
        }

        public ImportPreview Preview(IEnumerable<InterfaceAttributeChange> changes)
        {
            var preview = new ImportPreview();
            var changesList = changes.ToList();
            if (!changesList.Any())
            {
                return preview;
            }

            var faceplates = BuildFaceplateLookup();

            foreach (var change in changesList)
            {
                if (!faceplates.TryGetValue(change.InstanceKey, out var faceplate))
                {
                    preview.ValidationErrors.Add($"[{change.InstanceKey}] Faceplate instance not found.");
                    continue;
                }

                var interfaceEntry = faceplate.Interface.FirstOrDefault(i => string.Equals(i.PropertyName, change.InterfaceName, StringComparison.OrdinalIgnoreCase));
                if (interfaceEntry == null)
                {
                    preview.ValidationErrors.Add($"[{change.InstanceKey}] Interface '{change.InterfaceName}' not found.");
                    continue;
                }

                var value = interfaceEntry.Value;
                var rawExistingValue = value == null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
                var displayValue = SiemensXmlTextHelper.ExtractPlainText(rawExistingValue);
                
                change.ExistingValue = displayValue;

                if (!string.Equals(change.ExistingValue, change.RequestedValue, StringComparison.OrdinalIgnoreCase))
                {
                    preview.Changes.Add(change);
                }
            }

            return preview;
        }

        public void Apply(ImportPreview preview)
        {
            if (!preview.Changes.Any())
            {
                return;
            }

            var faceplates = BuildFaceplateLookup();

            foreach (var change in preview.Changes)
            {
                if (!faceplates.TryGetValue(change.InstanceKey, out var faceplate))
                {
                    _logger?.Log(change.InstanceKey, change.InterfaceName, "Failed", change.ExistingValue, change.RequestedValue, "Faceplate instance not found during apply.");
                    continue;
                }

                var interfaceEntry = faceplate.Interface.FirstOrDefault(i => string.Equals(i.PropertyName, change.InterfaceName, StringComparison.OrdinalIgnoreCase));
                if (interfaceEntry == null)
                {
                    _logger?.Log(change.InstanceKey, change.InterfaceName, "Failed", change.ExistingValue, change.RequestedValue, "Interface not found during apply.");
                    continue;
                }

                try
                {
                    var originalValue = interfaceEntry.Value == null ? string.Empty : Convert.ToString(interfaceEntry.Value, CultureInfo.InvariantCulture) ?? string.Empty;
                    var wrappedValue = SiemensXmlTextHelper.WrapOrUpdatePlainText(originalValue, change.RequestedValue);

                    var targetType = interfaceEntry.Value?.GetType() ?? typeof(string);
                    object convertedValue = Convert.ChangeType(wrappedValue, targetType, CultureInfo.InvariantCulture);
                    
                    interfaceEntry.Value = convertedValue;
                    
                    _logger?.Log(change.InstanceKey, change.InterfaceName, "Success", change.ExistingValue, change.RequestedValue, "Value updated.");
                }
                catch (Exception ex)
                {
                    _logger?.Log(change.InstanceKey, change.InterfaceName, "Failed", change.ExistingValue, change.RequestedValue, $"Error writing value: {ex.Message}");
                }
            }
        }

        private Dictionary<string, HmiFaceplateContainer> BuildFaceplateLookup()
        {
            var lookup = new Dictionary<string, HmiFaceplateContainer>(StringComparer.OrdinalIgnoreCase);

            var contexts = FindUnifiedHmiSoftware(_project)
                .Where(context => string.IsNullOrWhiteSpace(_hmiDeviceName) || string.Equals(context.DeviceName, _hmiDeviceName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var context in contexts)
            {
                TraverseScreensAndFoldersForLookup(context.Software, lookup, context.DeviceName);
            }

            return lookup;
        }

        private void TraverseScreensAndFoldersForLookup(dynamic parent, Dictionary<string, HmiFaceplateContainer> lookup, string deviceName)
        {
            try
            {
                if (parent.Screens != null)
                {
                    foreach (HmiScreenBase screenBase in parent.Screens)
                    {
                        TraverseScreenItemsForLookup(((dynamic)screenBase).ScreenItems, lookup, deviceName, screenBase.Name);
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
                        TraverseScreensAndFoldersForLookup(folder, lookup, deviceName);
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
                        TraverseScreensAndFoldersForLookup(folder, lookup, deviceName);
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
                        TraverseScreensAndFoldersForLookup(group, lookup, deviceName);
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
                        TraverseScreensAndFoldersForLookup(group, lookup, deviceName);
                    }
                }
            }
            catch { }
        }

        private void TraverseScreenItemsForLookup(dynamic screenItems, Dictionary<string, HmiFaceplateContainer> lookup, string deviceName, string screenName)
        {
            if (screenItems == null) return;

            foreach (var screenItem in screenItems)
            {
                if (screenItem is HmiFaceplateContainer faceplate)
                {
                    var instanceKey = string.Join("/", deviceName, screenName, faceplate.Name);
                    lookup[instanceKey] = faceplate;
                }
                else
                {
                    try
                    {
                        var children = ((dynamic)screenItem).ScreenItems;
                        if (children != null)
                        {
                            TraverseScreenItemsForLookup(children, lookup, deviceName, screenName);
                        }
                    }
                    catch
                    {
                        // 忽略不支持 ScreenItems 的元素
                    }
                }
            }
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
