using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace TiaUnifiedFaceplateExporter
{
    internal sealed class CliOptions
    {
        internal const string HelpText = @"TIA Unified Faceplate Exporter

Usage:
  TiaUnifiedFaceplateExporter.exe [options]

Options:
  --project <path>       Start TIA Portal and open an .ap21 project.
  --process-id <pid>     Attach to a specific running TIA Portal process.
  --hmi <device-name>    Export only one HMI device by its TIA device name.
  --output <path>        Destination .xlsx path for export.
  --import <path>        Source .xlsx path for import.
  --apply                Actually apply the imported changes to the TIA Portal project.
  --log <path>           Destination path for the import audit log (optional).
  --help, -h             Show this help text.

Without --project, the tool attaches to a running TIA Portal instance with an open project.
If several eligible instances are running, specify --process-id.
";

        public CliOptions()
        {
        }

        private CliOptions(string projectPath, int? processId, string hmiDeviceName, string outputPath, string importPath, bool apply, string logPath)
        {
            ProjectPath = projectPath;
            ProcessId = processId;
            HmiDeviceName = hmiDeviceName;
            OutputPath = outputPath;
            ImportPath = importPath;
            Apply = apply;
            LogPath = logPath;
        }

        internal string ProjectPath { get; set; }

        internal int? ProcessId { get; set; }

        internal string HmiDeviceName { get; set; }

        internal string OutputPath { get; set; }

        internal string ImportPath { get; set; }

        internal bool Apply { get; set; }

        internal string LogPath { get; set; }

        internal static CliOptions Parse(string[] args)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < args.Length; index++)
            {
                var argument = args[index];
                if (!argument.StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException("Unexpected argument: " + argument);
                }

                if (string.Equals(argument, "--apply", StringComparison.OrdinalIgnoreCase))
                {
                    values[argument] = string.Empty;
                    continue;
                }

                if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException("Missing value for " + argument + ".");
                }

                values[argument] = args[++index];
            }

            values.TryGetValue("--project", out var projectPath);
            values.TryGetValue("--hmi", out var hmiDeviceName);
            values.TryGetValue("--output", out var outputPath);
            values.TryGetValue("--import", out var importPath);
            values.TryGetValue("--log", out var logPath);
            var apply = values.ContainsKey("--apply") || args.Any(a => string.Equals(a, "--apply", StringComparison.OrdinalIgnoreCase));

            int? processId = null;
            if (values.TryGetValue("--process-id", out var processIdText))
            {
                if (!int.TryParse(processIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedProcessId) || parsedProcessId <= 0)
                {
                    throw new ArgumentException("--process-id must be a positive integer.");
                }

                processId = parsedProcessId;
            }

            if (!string.IsNullOrWhiteSpace(projectPath) && processId.HasValue)
            {
                throw new ArgumentException("Use either --project or --process-id, not both.");
            }

            if (!string.IsNullOrWhiteSpace(projectPath))
            {
                projectPath = Path.GetFullPath(projectPath);
                if (!File.Exists(projectPath))
                {
                    throw new FileNotFoundException("TIA project file was not found.", projectPath);
                }
            }

            if (string.IsNullOrWhiteSpace(importPath))
            {
                if (string.IsNullOrWhiteSpace(outputPath))
                {
                    outputPath = Path.Combine(
                        Environment.CurrentDirectory,
                        "FaceplateExport_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".xlsx");
                }
                else
                {
                    outputPath = Path.GetFullPath(outputPath);
                }

                if (!string.Equals(Path.GetExtension(outputPath), ".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("--output must use the .xlsx extension.");
                }
            }
            else
            {
                importPath = Path.GetFullPath(importPath);
                if (!File.Exists(importPath))
                {
                    throw new FileNotFoundException("Import file was not found.", importPath);
                }

                if (string.IsNullOrWhiteSpace(logPath))
                {
                    logPath = Path.Combine(
                        Path.GetDirectoryName(importPath) ?? Environment.CurrentDirectory,
                        "ImportAuditLog_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".txt");
                }
                else
                {
                    logPath = Path.GetFullPath(logPath);
                }
            }

            return new CliOptions(projectPath, processId, hmiDeviceName, outputPath, importPath, apply, logPath);
        }
    }
}
