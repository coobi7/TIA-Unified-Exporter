using System;
using System.IO;

namespace TiaUnifiedFaceplateExporter.Import
{
    internal sealed class AuditLogger : IDisposable
    {
        private readonly StreamWriter _writer;

        internal AuditLogger(string logPath)
        {
            var directory = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }
            _writer = new StreamWriter(logPath, append: false);
            _writer.WriteLine($"Timestamp\tInstanceKey\tInterfaceName\tAction\tExistingValue\tRequestedValue\tMessage");
        }

        internal void Log(string instanceKey, string interfaceName, string action, string existingValue, string requestedValue, string message)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            _writer.WriteLine($"{timestamp}\t{instanceKey}\t{interfaceName}\t{action}\t{existingValue}\t{requestedValue}\t{message}");
        }

        public void Dispose()
        {
            _writer?.Dispose();
        }
    }
}
