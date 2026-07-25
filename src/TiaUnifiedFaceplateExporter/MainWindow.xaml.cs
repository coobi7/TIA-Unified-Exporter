using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using TiaUnifiedFaceplateExporter.Export;
using TiaUnifiedFaceplateExporter.Import;
using TiaUnifiedFaceplateExporter.Tia;

namespace TiaUnifiedFaceplateExporter
{
    public partial class MainWindow : Window
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public MainWindow()
        {
            InitializeComponent();
            
            // 如果你不想在软件左下角显示作者信息，请在下面这一行代码最前面加上 // 把它变成注释，然后重新生成(Build)项目即可。
            //dotnet build src/TiaUnifiedFaceplateExporter/TiaUnifiedFaceplateExporter.csproj -c Release
            txtAuthorInfo.Text = "作者：谢金元  |  微信：coobi7  |  交流沟通，反馈建议";

            Loaded += (s, e) => 
            {
                ApplyModernTitleBar();
                BtnRefreshProjects_Click(this, new RoutedEventArgs());
            };
        }

        private void ApplyModernTitleBar()
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                
                // 38 = DWMWA_SYSTEMBACKDROP_TYPE
                // 2 = DWMSBT_MAINWINDOW (Mica)
                int DWMWA_SYSTEMBACKDROP_TYPE = 38;
                int mica = 2; 
                DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref mica, 4);

                // 35 = DWMWA_CAPTION_COLOR
                // -2 = 0xFFFFFFFE (DWMWA_COLOR_NONE) -> Makes the title bar transparent so Mica shows through
                int DWMWA_CAPTION_COLOR = 35;
                int colorNone = -2;
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref colorNone, 4);
            }
            catch { }
        }

        private void Log(string message)
        {
            Dispatcher.Invoke(() =>
            {
                txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
                txtLog.ScrollToEnd();
            });
        }

        private CliOptions GetOptionsFromUI()
        {
            var options = new CliOptions();
            
            if (cmbProjects.SelectedItem is System.Windows.Controls.ComboBoxItem item && item.Tag is int pid)
            {
                options.ProcessId = pid;
            }
            
            return options;
        }

        private void BtnHelp_Click(object sender, RoutedEventArgs e)
        {
            string helpText = @"使用流程与注意事项：

1. 【连接博途】
    - 在第一个下拉框中选择当前已经打开的博途项目。如果没看到，请点击“刷新列表”。
    - 本工具不再支持冷启动，必须先在博途里把项目打开。

2. 【导出与修改】
    - 点击“导出至 Excel”即可生成表格。生成的文件名会自动包含项目名称和HMI名称。
    - 重点提醒：请务必在 Excel 中编辑名为“InterfaceAttributes”的工作表！该工作表是官方设计的规范导入格式。

3. 【导入博途】
    - 修改好表格保存后，在“批量导入”里选择该 Excel，点击“执行导入”即可写入。
    - 导入时会自动比对博途项目名称和表格里的项目名称，如果不一致会弹出警告。

【常见问题 - 授权弹窗】
如果你点击执行时，博途依然总是弹窗询问权限（即使你点了“是，全选”）：
这是因为当前 Windows 用户没有被加入到西门子的白名单组中。
解决办法：右键“此电脑” -> “管理” -> “本地用户和组” -> “组” -> 找到“Siemens TIA Openness”，把你的 Windows 账号加进去，重启电脑即可一劳永逸！";
            
            MessageBox.Show(helpText, "使用帮助", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnRefreshProjects_Click(object sender, RoutedEventArgs e)
        {
            cmbProjects.Items.Clear();
            try
            {
                var processes = Siemens.Engineering.TiaPortal.GetProcesses()
                    .Where(p => p.ProjectPath != null)
                    .OrderBy(p => p.Id)
                    .ToList();
                
                foreach (var process in processes)
                {
                    cmbProjects.Items.Add(new System.Windows.Controls.ComboBoxItem 
                    { 
                        Content = $"{process.ProjectPath.Name} (PID: {process.Id})", 
                        Tag = process.Id 
                    });
                }

                if (cmbProjects.Items.Count > 0)
                {
                    cmbProjects.SelectedIndex = 0;
                    Log($"Found {cmbProjects.Items.Count} open TIA Portal project(s).");
                }
                else
                {
                    Log("No open TIA Portal projects found.");
                }
            }
            catch (Exception ex)
            {
                Log($"Failed to refresh projects: {ex.Message}");
            }
        }

        private void BtnBrowseImport_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx|All files (*.*)|*.*",
                Title = "Select Excel File to Import"
            };

            if (dialog.ShowDialog() == true)
            {
                txtImportFile.Text = dialog.FileName;
            }
        }

        private async void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            var options = GetOptionsFromUI();
            
            // Set output path (can be current directory with timestamp)
            options.OutputPath = Path.Combine(Environment.CurrentDirectory, $"FaceplateExport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

            Log("Starting export process...");
            
            try
            {
                // Disable UI during work
                IsEnabled = false;
                btnExport.Content = "导出中...";
                
                await Task.Run(() =>
                {
                    using (var connection = TiaPortalConnection.Connect(options))
                    {
                        Log($"Connected to project: {connection.Project.Name}");
                        
                        var scanner = new UnifiedProjectScanner();
                        Log("Scanning project for faceplates (this may take a while)...");
                        var export = scanner.Scan(connection.Project, options.HmiDeviceName);

                        var firstHmi = export.Instances.FirstOrDefault()?.HmiDeviceName ?? "HMI";
                        string newFileName = $"{export.ProjectName}_{firstHmi}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                        
                        string projectDir = connection.Project.Path.DirectoryName;
                        string userFilesDir = Path.Combine(projectDir, "UserFiles");
                        if (!Directory.Exists(userFilesDir))
                        {
                            Directory.CreateDirectory(userFilesDir);
                        }
                        
                        options.OutputPath = Path.Combine(userFilesDir, newFileName);

                        var excelExporter = new ExcelExporter();
                        excelExporter.Export(options.OutputPath, export);

                        Log($"HMI devices: {export.HmiDeviceCount}");
                        Log($"Screens scanned: {export.ScreenCount}");
                        Log($"Faceplate instances: {export.Instances.Count}");
                        Log($"Interface entries: {export.Instances.Sum(instance => instance.InterfaceAttributes.Count)}");
                        Log($"Export successfully written to:\n{options.OutputPath}");

                        if (export.Instances.Count == 0)
                        {
                            Log("Warning: no faceplate containers were found in the selected HMI device(s).");
                        }
                        
                        // Open the UserFiles folder
                        System.Diagnostics.Process.Start("explorer.exe", userFilesDir);
                    }
                });
            }
            catch (Exception ex)
            {
                Log($"[ERROR] Export failed: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Log($"[ERROR DETAIL] {ex.InnerException.Message}");
                }
            }
            finally
            {
                btnExport.Content = "导出至 Excel";
                IsEnabled = true;
            }
        }

        private async void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtImportFile.Text))
            {
                MessageBox.Show("Please select an Excel file to import first.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var options = GetOptionsFromUI();
            options.ImportPath = txtImportFile.Text;
            options.Apply = true;
            options.LogPath = Path.Combine(Environment.CurrentDirectory, $"FaceplateImport_{DateTime.Now:yyyyMMdd_HHmmss}.log");

            Log($"Starting import process from: {options.ImportPath}");

            try
            {
                IsEnabled = false;
                btnImport.Content = "导入中...";

                await Task.Run(() =>
                {
                    Log("Reading Excel file...");
                    var importer = new ExcelImporter();
                    var changes = importer.Import(options.ImportPath).ToList();
                    Log($"Found {changes.Count} change requests in the file.");

                    using (var connection = TiaPortalConnection.Connect(options))
                    {
                        Log($"Connected to project: {connection.Project.Name}");
                        
                        var connectedProjectName = connection.Project.Name;
                        var excelProjectName = changes.FirstOrDefault()?.ProjectName;

                        if (!string.IsNullOrWhiteSpace(excelProjectName) && !string.Equals(connectedProjectName, excelProjectName, StringComparison.OrdinalIgnoreCase))
                        {
                            bool confirm = false;
                            Dispatcher.Invoke(() =>
                            {
                                var result = MessageBox.Show(
                                    $"警告：你当前连接的博途项目是【{connectedProjectName}】，\n但 Excel 表格中记录的项目是【{excelProjectName}】。\n\n项目名称不一致，强制导入可能会导致错误！\n\n你确定要继续导入吗？", 
                                    "项目名称不一致", 
                                    MessageBoxButton.YesNo, 
                                    MessageBoxImage.Warning);
                                confirm = result == MessageBoxResult.Yes;
                            });

                            if (!confirm)
                            {
                                Log("Import cancelled by user due to project name mismatch.");
                                return;
                            }
                        }

                        using (var logger = new AuditLogger(options.LogPath))
                        {
                            var updater = new UnifiedProjectUpdater(connection.Project, logger, options.HmiDeviceName);
                            
                            Log("Analyzing differences...");
                            var preview = updater.Preview(changes);

                            Log($"Validation Errors: {preview.ValidationErrors.Count}");
                            foreach (var error in preview.ValidationErrors)
                            {
                                Log($"  [ERROR] {error}");
                            }

                            Log($"Valid changes to apply: {preview.Changes.Count}");
                            
                            if (preview.Changes.Any())
                            {
                                Log("Applying changes to TIA Portal...");
                                updater.Apply(preview);
                                Log($"Apply complete. Audit log written to:\n{options.LogPath}");
                            }
                            else
                            {
                                Log("No changes to apply.");
                            }
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Log($"[ERROR] Import failed: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Log($"[ERROR DETAIL] {ex.InnerException.Message}");
                }
            }
            finally
            {
                btnImport.Content = "执行导入";
                IsEnabled = true;
            }
        }
    }
}
