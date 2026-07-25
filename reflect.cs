using System;
using System.Linq;
using System.Reflection;

class Program {
    static void Main() {
        var asm = Assembly.LoadFrom(@"C:\Program Files\Siemens\Automation\Portal V21\PublicAPI\V21\net48\Siemens.Engineering.dll");
        foreach(var t in asm.GetExportedTypes()) {
            if (t.Name.Contains("Screen")) {
                Console.WriteLine(t.FullName);
            }
        }
    }
}
