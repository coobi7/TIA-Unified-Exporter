using System;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace TiaUnifiedFaceplateExporter.Infrastructure
{
    internal static class SiemensAssemblyResolver
    {
        private const string RegistryPath = @"SOFTWARE\Siemens\Automation\Openness\21.0\PublicAPI\21.0.0.0\net48";
        private static bool isRegistered;

        internal static void Register()
        {
            if (isRegistered)
            {
                return;
            }

            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            isRegistered = true;
        }

        private static Assembly? Resolve(object sender, ResolveEventArgs args)
        {
            var requestedName = new AssemblyName(args.Name).Name;
            if (string.IsNullOrWhiteSpace(requestedName) || !requestedName.StartsWith("Siemens.Engineering", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var directory = FindV21AssemblyDirectory();
            if (directory == null)
            {
                return null;
            }

            var candidate = Path.Combine(directory, requestedName + ".dll");
            return File.Exists(candidate) ? Assembly.LoadFrom(candidate) : null;
        }

        private static string? FindV21AssemblyDirectory()
        {
            var configuredDirectory = Environment.GetEnvironmentVariable("TIA_PORTAL_V21_PUBLIC_API");
            if (!string.IsNullOrWhiteSpace(configuredDirectory) && Directory.Exists(configuredDirectory))
            {
                return configuredDirectory;
            }

            using (var key = Registry.LocalMachine.OpenSubKey(RegistryPath, false))
            {
                var baseAssemblyPath = key == null ? null : key.GetValue("Siemens.Engineering.Base") as string;
                if (!string.IsNullOrWhiteSpace(baseAssemblyPath) && File.Exists(baseAssemblyPath))
                {
                    return Path.GetDirectoryName(baseAssemblyPath);
                }
            }

            var defaultDirectory = @"C:\Program Files\Siemens\Automation\Portal V21\PublicAPI\V21\net48";
            return Directory.Exists(defaultDirectory) ? defaultDirectory : null;
        }
    }
}
