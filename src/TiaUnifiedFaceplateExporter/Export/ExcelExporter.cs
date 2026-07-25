using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using TiaUnifiedFaceplateExporter.Models;

namespace TiaUnifiedFaceplateExporter.Export
{
    internal sealed class ExcelExporter
    {
        internal void Export(string outputPath, ScanResult result)
        {
            using (var workbook = new XLWorkbook())
            {
                WriteReadmeSheet(workbook, result);
                WriteInstancesSheet(workbook, result);
                WriteInterfaceSheet(workbook, result);
                workbook.SaveAs(outputPath);
            }
        }

        private static void WriteReadmeSheet(XLWorkbook workbook, ScanResult result)
        {
            var worksheet = workbook.Worksheets.Add("ExportInfo");
            var rows = new[]
            {
                new[] { "SchemaVersion", "1.0" },
                new[] { "Exporter", "TIA Unified Exporter" },
                new[] { "Project", result.ProjectName },
                new[] { "ExportedAtLocal", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) },
                new[] { "HmiDeviceCount", result.HmiDeviceCount.ToString(CultureInfo.InvariantCulture) },
                new[] { "ScreenCount", result.ScreenCount.ToString(CultureInfo.InvariantCulture) },
                new[] { "FaceplateInstanceCount", result.Instances.Count.ToString(CultureInfo.InvariantCulture) },
                new[] { "使用说明 (HowToUse)", "请在 [InterfaceAttributes] 工作表中修改 Value 列的值，其余工作表仅供查看预览。" },
                new[] { "注意事项 (Caution)", "请勿修改 InstanceKey、Project、HmiDevice 等系统关联列，否则可能导致导入失败或数据错乱。" }
            };

            for (var row = 0; row < rows.Length; row++)
            {
                worksheet.Cell(row + 1, 1).Value = rows[row][0];
                worksheet.Cell(row + 1, 2).Value = rows[row][1];
            }

            worksheet.Column(1).Style.Font.Bold = true;
            worksheet.Column(1).Width = 28;
            worksheet.Column(2).Width = 100;
            worksheet.SheetView.FreezeRows(1);
        }

        private static void WriteInstancesSheet(XLWorkbook workbook, ScanResult result)
        {
            var worksheet = workbook.Worksheets.Add("Instances");
            var interfaceNames = result.Instances
                .SelectMany(instance => instance.InterfaceAttributes.Keys)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var fixedHeaders = new[]
            {
                "InstanceKey",
                "Project",
                "HmiDevice",
                "Screen",
                "FaceplateType",
                "InstanceName",
                "Left",
                "Top",
                "Width",
                "Height"
            };

            for (var column = 0; column < fixedHeaders.Length; column++)
            {
                worksheet.Cell(1, column + 1).Value = fixedHeaders[column];
            }

            for (var column = 0; column < interfaceNames.Count; column++)
            {
                worksheet.Cell(1, fixedHeaders.Length + column + 1).Value = "Interface::" + interfaceNames[column];
            }

            var rowNumber = 2;
            foreach (var instance in result.Instances.OrderBy(instance => instance.HmiDeviceName).ThenBy(instance => instance.ScreenName).ThenBy(instance => instance.InstanceName))
            {
                var row = new object[]
                {
                    instance.InstanceKey,
                    instance.ProjectName,
                    instance.HmiDeviceName,
                    instance.ScreenName,
                    instance.FaceplateType,
                    instance.InstanceName,
                    instance.Left,
                    instance.Top,
                    instance.Width,
                    instance.Height
                };

                for (var column = 0; column < row.Length; column++)
                {
                    worksheet.Cell(rowNumber, column + 1).Value = row[column].ToString();
                }

                for (var column = 0; column < interfaceNames.Count; column++)
                {
                    InterfaceAttributeValue value;
                    if (instance.InterfaceAttributes.TryGetValue(interfaceNames[column], out value))
                    {
                        worksheet.Cell(rowNumber, fixedHeaders.Length + column + 1).Value = value.Value;
                    }
                }

                rowNumber++;
            }

            ApplyTableStyle(worksheet, rowNumber - 1, fixedHeaders.Length + interfaceNames.Count, "FaceplateInstances");
        }

        private static void WriteInterfaceSheet(XLWorkbook workbook, ScanResult result)
        {
            var worksheet = workbook.Worksheets.Add("InterfaceAttributes");
            var headers = new[]
            {
                "InstanceKey",
                "Project",
                "HmiDevice",
                "Screen",
                "FaceplateType",
                "InstanceName",
                "InterfaceName",
                "Value",
                "ValueType"
            };

            for (var column = 0; column < headers.Length; column++)
            {
                worksheet.Cell(1, column + 1).Value = headers[column];
            }

            var rowNumber = 2;
            foreach (var instance in result.Instances.OrderBy(instance => instance.HmiDeviceName).ThenBy(instance => instance.ScreenName).ThenBy(instance => instance.InstanceName))
            {
                foreach (var attribute in instance.InterfaceAttributes)
                {
                    worksheet.Cell(rowNumber, 1).Value = instance.InstanceKey;
                    worksheet.Cell(rowNumber, 2).Value = instance.ProjectName;
                    worksheet.Cell(rowNumber, 3).Value = instance.HmiDeviceName;
                    worksheet.Cell(rowNumber, 4).Value = instance.ScreenName;
                    worksheet.Cell(rowNumber, 5).Value = instance.FaceplateType;
                    worksheet.Cell(rowNumber, 6).Value = instance.InstanceName;
                    worksheet.Cell(rowNumber, 7).Value = attribute.Key;
                    worksheet.Cell(rowNumber, 8).Value = attribute.Value.Value;
                    worksheet.Cell(rowNumber, 9).Value = attribute.Value.ValueType;
                    rowNumber++;
                }
            }

            ApplyTableStyle(worksheet, rowNumber - 1, headers.Length, "FaceplateInterfaceAttributes");
        }

        private static void ApplyTableStyle(IXLWorksheet worksheet, int lastRow, int lastColumn, string tableName)
        {
            var range = worksheet.Range(1, 1, Math.Max(1, lastRow), lastColumn);
            range.CreateTable(tableName);
            worksheet.SheetView.FreezeRows(1);
            worksheet.SheetView.FreezeColumns(1);

            foreach (var column in worksheet.ColumnsUsed())
            {
                column.AdjustToContents();
                if (column.Width > 50)
                {
                    column.Width = 50;
                }
            }
        }
    }
}
