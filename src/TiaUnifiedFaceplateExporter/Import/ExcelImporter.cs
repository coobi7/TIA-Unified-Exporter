using System;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;

namespace TiaUnifiedFaceplateExporter.Import
{
    internal sealed class ExcelImporter
    {
        internal IEnumerable<InterfaceAttributeChange> Import(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("Import file not found.", filePath);
            }

            var changes = new List<InterfaceAttributeChange>();

            using (var workbook = new XLWorkbook(filePath))
            {
                if (!workbook.Worksheets.TryGetWorksheet("InterfaceAttributes", out var worksheet))
                {
                    throw new InvalidOperationException("The worksheet 'InterfaceAttributes' was not found in the provided Excel file.");
                }

                var rowNumber = 2; // Assuming row 1 is header
                while (!worksheet.Row(rowNumber).IsEmpty())
                {
                    var instanceKey = worksheet.Cell(rowNumber, 1).GetString();
                    var projectName = worksheet.Cell(rowNumber, 2).GetString();
                    var interfaceName = worksheet.Cell(rowNumber, 7).GetString();
                    // Requested value is from column 8 (Value)
                    var requestedValue = worksheet.Cell(rowNumber, 8).GetString();

                    if (!string.IsNullOrWhiteSpace(instanceKey) && !string.IsNullOrWhiteSpace(interfaceName))
                    {
                        changes.Add(new InterfaceAttributeChange
                        {
                            InstanceKey = instanceKey.Trim(),
                            ProjectName = projectName?.Trim() ?? string.Empty,
                            InterfaceName = interfaceName.Trim(),
                            RequestedValue = requestedValue ?? string.Empty
                        });
                    }

                    rowNumber++;
                }
            }

            return changes;
        }
    }
}
