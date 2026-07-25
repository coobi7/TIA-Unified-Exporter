using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Siemens.Engineering;

namespace TiaUnifiedFaceplateExporter.Tia
{
    internal sealed class TiaPortalConnection : IDisposable
    {
        private readonly TiaPortal tiaPortal;

        private TiaPortalConnection(TiaPortal tiaPortal, Project project)
        {
            this.tiaPortal = tiaPortal;
            Project = project;
        }

        internal Project Project { get; }

        internal static TiaPortalConnection Connect(CliOptions options)
        {
            if (!string.IsNullOrWhiteSpace(options.ProjectPath))
            {
                var newPortal = new TiaPortal(TiaPortalMode.WithUserInterface);
                try
                {
                    var project = newPortal.Projects.Open(new FileInfo(options.ProjectPath));
                    return new TiaPortalConnection(newPortal, project);
                }
                catch
                {
                    newPortal.Dispose();
                    throw;
                }
            }

            var selectedProcess = SelectRunningProcess(options.ProcessId);
            var attachedPortal = selectedProcess.Attach();
            if (attachedPortal.Projects.Count == 0)
            {
                attachedPortal.Dispose();
                throw new InvalidOperationException("The selected TIA Portal process has no open project.");
            }

            return new TiaPortalConnection(attachedPortal, attachedPortal.Projects[0]);
        }

        public void Dispose()
        {
            tiaPortal.Dispose();
        }

        private static TiaPortalProcess SelectRunningProcess(int? requestedProcessId)
        {
            List<TiaPortalProcess> candidates = TiaPortal.GetProcesses()
                .Where(process => process.ProjectPath != null)
                .OrderBy(process => process.Id)
                .ToList();

            if (requestedProcessId.HasValue)
            {
                TiaPortalProcess? selected = candidates.SingleOrDefault(process => process.Id == requestedProcessId.Value);
                if (selected == null)
                {
                    throw new InvalidOperationException("No running TIA Portal process with an open project matches --process-id " + requestedProcessId.Value + ".");
                }

                return selected;
            }

            if (candidates.Count == 0)
            {
                throw new InvalidOperationException("No running TIA Portal instance with an open project was found. Use --project to open an .ap21 project.");
            }

            if (candidates.Count > 1)
            {
                var processes = string.Join(", ", candidates.Select(process => process.Id + " (" + process.ProjectPath.FullName + ")"));
                throw new InvalidOperationException("Several TIA Portal projects are open. Re-run with --process-id. Candidates: " + processes);
            }

            return candidates[0];
        }
    }
}
