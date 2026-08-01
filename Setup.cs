using MaterialSkin;
using MaterialSkin.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoVODMaker2
{
    public partial class Setup : MaterialForm
    {
        public Setup()
        {
            InitializeComponent();
            var materialSkinManager = MaterialSkinManager.Instance;
            materialSkinManager.AddFormToManage(this);
            materialSkinManager.Theme = MaterialSkinManager.Themes.DARK;
            materialSkinManager.ColorScheme = new ColorScheme(Primary.Teal800, Primary.Teal900, Primary.Teal500, Accent.LightBlue200, TextShade.WHITE);
        }

        private void autoInstallButton_Click(object sender, EventArgs e)
        {

        }

        // Entry point called by the button click
        private async void btnFullStartInstall_Click(object sender, EventArgs e)
        {
            await FullStartInstallAsync();
        }

        // Main method
        private async Task FullStartInstallAsync()
        {
            // Read checkbox states
            bool doPython = installPython.Checked;
            bool doAutoEditor = installAutoEditor.Checked;
            bool doFFmpeg = installFFMPEGCheckbox.Checked;
            bool doYtDlp = installYTDLP.Checked;

            // If nothing selected, update label and return
            if (!doPython && !doAutoEditor && !doFFmpeg && !doYtDlp)
            {
                SetProgress("Nothing selected to install.");
                return;
            }

            // If not elevated, relaunch self with elevation and an install flag
            if (!IsProcessElevated())
            {
                SetProgress("Requesting administrator privileges...");
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = Application.ExecutablePath,
                        Arguments = BuildInstallArgs(doPython, doAutoEditor, doFFmpeg, doYtDlp),
                        UseShellExecute = true,
                        Verb = "runas" // triggers UAC
                    };
                    Process.Start(psi);
                    SetProgress("UAC prompt shown. If you accepted, installation will continue in elevated instance.");
                }
                catch (Exception ex)
                {
                    SetProgress("Elevation canceled or failed: " + ex.Message);
                }
                return;
            }

            // Elevated: perform installs sequentially
            try
            {
                SetProgress("Running installations as administrator...");

                // Create a temp working folder for downloads
                string tempDir = Path.Combine(Path.GetTempPath(), "FullStartInstall_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);

                // 1) Install FFmpeg (download zip, extract to C:\ffmpeg\bin and add to PATH)
                if (doFFmpeg)
                {
                    SetProgress("Installing FFmpeg...");
                    string ps = $@"
$ErrorActionPreference = 'Stop'
$zipUrl = 'https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip'
$outZip = '{Path.Combine(tempDir, "ffmpeg.zip").Replace("'", "''")}'
Invoke-WebRequest -Uri $zipUrl -OutFile $outZip
$dest = 'C:\ffmpeg'
if (Test-Path $dest) {{ Remove-Item -Recurse -Force $dest }}
Expand-Archive -Path $outZip -DestinationPath $tempDir\ffmpeg_extracted
# find bin folder inside extracted
$bin = Get-ChildItem -Path $tempDir\ffmpeg_extracted -Directory | Select-Object -First 1
$srcBin = Join-Path $bin.FullName 'bin'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Copy-Item -Path (Join-Path $srcBin '*') -Destination $dest -Recurse -Force
# Add to machine PATH
$machinePath = [Environment]::GetEnvironmentVariable('Path',[System.EnvironmentVariableTarget]::Machine)
if ($machinePath -notlike '*C:\ffmpeg*') {{
    [Environment]::SetEnvironmentVariable('Path', $machinePath + ';C:\ffmpeg', [System.EnvironmentVariableTarget]::Machine)
}}
Write-Output 'FFmpeg installed to C:\ffmpeg'
";
                    await RunPowerShellScriptAsync(ps, "FFmpeg installation");
                    SetProgress("FFmpeg installed.");
                }

                // 2) Install Python (silent install, add to PATH)
                if (doPython)
                {
                    SetProgress("Installing Python (silent)...");
                    // Use latest stable URL placeholder; user can change to desired version
                    string pythonExePath = Path.Combine(tempDir, "python_installer.exe");
                    string pythonUrl = "https://www.python.org/ftp/python/3.12.2/python-3.12.2-amd64.exe";
                    string ps = $@"
$ErrorActionPreference = 'Stop'
$pythonUrl = '{pythonUrl}'
$out = '{pythonExePath.Replace("'", "''")}'
Invoke-WebRequest -Uri $pythonUrl -OutFile $out
# Silent install for all users and prepend to PATH
Start-Process -FilePath $out -ArgumentList '/quiet','InstallAllUsers=1','PrependPath=1' -Wait -NoNewWindow
Write-Output 'Python installer finished'
";
                    await RunPowerShellScriptAsync(ps, "Python installation");
                    SetProgress("Python installed.");
                }

                // 3) Install pip packages (auto-editor, yt-dlp) as requested
                if (doAutoEditor || doYtDlp)
                {
                    SetProgress("Installing pip packages...");
                    // Try multiple ways to call pip: python -m pip, py -3 -m pip, pip
                    StringBuilder packages = new StringBuilder();
                    if (doAutoEditor) packages.Append(" auto-editor");
                    if (doYtDlp) packages.Append(" yt-dlp");

                    string ps = $@"
$ErrorActionPreference = 'Stop'
$pkgs = '{packages.ToString().Trim()}'
function RunPip($cmd) {{
    Write-Output ""Trying: $cmd""
    $p = Start-Process -FilePath $cmd -ArgumentList '-m','pip','install',$pkgs -NoNewWindow -Wait -PassThru -ErrorAction Stop
    if ($p.ExitCode -ne 0) {{ throw 'pip install failed with exit code ' + $p.ExitCode }}
}}
# Try python -m pip
try {{
    RunPip('python')
}} catch {{
    try {{
        RunPip('py -3')
    }} catch {{
        # last resort: try pip directly
        Write-Output 'Trying pip directly'
        $p = Start-Process -FilePath 'pip' -ArgumentList 'install',$pkgs -NoNewWindow -Wait -PassThru -ErrorAction Stop
        if ($p.ExitCode -ne 0) {{ throw 'pip install failed with exit code ' + $p.ExitCode }}
    }}
}}
Write-Output 'Pip packages installed: ' + $pkgs
";
                    await RunPowerShellScriptAsync(ps, "Pip packages installation");
                    SetProgress("Pip packages installed.");
                }

                SetProgress("All requested steps completed successfully.");
            }
            catch (Exception ex)
            {
                SetProgress("Installation aborted: " + ex.Message);
            }
        }

        // Build argument string to pass to elevated instance
        private string BuildInstallArgs(bool python, bool autoEditor, bool ffmpeg, bool ytdlp)
        {
            // Example: --install --py --auto --ffmpeg --ytdlp
            var args = new StringBuilder("--install");
            if (python) args.Append(" --py");
            if (autoEditor) args.Append(" --auto");
            if (ffmpeg) args.Append(" --ffmpeg");
            if (ytdlp) args.Append(" --ytdlp");
            return args.ToString();
        }

        // Detect if current process is elevated
        private bool IsProcessElevated()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        // Helper to set progress label text on UI thread
        private void SetProgress(string text)
        {
            if (progressLabel.InvokeRequired)
            {
                progressLabel.Invoke(new Action(() => progressLabel.Text = text));
            }
            else
            {
                progressLabel.Text = text;
            }
        }

        // Run a PowerShell script content and throw on non-zero exit
        private Task RunPowerShellScriptAsync(string scriptContent, string stepName)
        {
            return Task.Run(() =>
            {
                // Write script to temp file
                string tempScript = Path.Combine(Path.GetTempPath(), "install_step_" + Guid.NewGuid().ToString("N") + ".ps1");
                File.WriteAllText(tempScript, scriptContent, Encoding.UTF8);

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{tempScript}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var proc = new Process { StartInfo = psi })
                {
                    proc.OutputDataReceived += (s, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            SetProgress(stepName + ": " + e.Data);
                        }
                    };
                    proc.ErrorDataReceived += (s, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            SetProgress(stepName + " ERROR: " + e.Data);
                        }
                    };

                    proc.Start();
                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();
                    proc.WaitForExit();

                    // Clean up script file
                    try { File.Delete(tempScript); } catch { }

                    if (proc.ExitCode != 0)
                    {
                        throw new Exception($"{stepName} failed with exit code {proc.ExitCode}");
                    }
                }
            });
        }

    }
}