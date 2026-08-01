using MaterialSkin;
using MaterialSkin.Controls;
using System.Diagnostics;

namespace AutoVODMaker2
{
    public partial class Main : MaterialForm
    {
        public List<Control> controlsVideoQuality { get; set; } = [];
        public List<(string resolution, int framerate, int bitrate)> bitrateCorrespondances { get; set; } = [];

        public Main()
        {
            InitializeComponent();
            var materialSkinManager = MaterialSkinManager.Instance;
            materialSkinManager.AddFormToManage(this);
            materialSkinManager.Theme = MaterialSkinManager.Themes.DARK;
            materialSkinManager.ColorScheme = new ColorScheme(Primary.Teal800, Primary.Teal900, Primary.Teal500, Accent.LightBlue200, TextShade.WHITE);

            controlsVideoQuality = new List<Control>
            {
                bitrateAutoSwitch,
                framerateQualitySelector,
                resolutionQualitySelector,
                renderingQualityInfoButton,
                applyQualityButton,
                exportClipsFileInsteadOfOneVideo
            };

            bitrateCorrespondances = [
                ("480p", 30, 3),
                ("480p", 60, 4),
                ("720p", 30, 5),
                ("720p", 60, 6),
                ("1080p", 30, 8),
                ("1080p", 60, 9),
                ("1440p (2K)", 30, 22),
                ("1440p (2K)", 60, 25),
                ("2160p (4K)", 30, 56),
                ("2160p (4K)", 60, 85),
                ("4320p (8K)", 30, 200),
                ("4320p (8K)", 60, 300),
            ];
            fileToEditLister.MultiSelect = true;
            exportVideoEditorProjectFileSwitch.Checked = true;
        }

        /// <summary>
        /// Chargement de l'item
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Main_Load(object sender, EventArgs e)
        {
        }

        private void ApplyRenderingQualityPreset(object sender, EventArgs e)
        {
            int? bitrate =
                bitrateCorrespondances.Where(w =>
                    w.framerate == int.Parse(framerateQualitySelector.Text) &&
                    w.resolution == resolutionQualitySelector.Text
                        ).First().bitrate;
            if (bitrate is not null)
            {
                qualitySlider.Value = bitrate.Value;
            }
        }

        private void SwitchExportMode(object sender, EventArgs e)
        {
            bool check = ((MaterialSwitch)sender).Checked;
            controlsVideoQuality.ForEach(control =>
                {
                    control.Enabled = !check;
                });

            videoEditingSoftwareSelector.Enabled = check;

            bitrateAutoSwitch_CheckedChanged(sender, e);
        }

        /// <summary>
        /// Permet d'aller chercher des fichiers, de type mp4, mov, mkv, avi, 3gp, webm,
        /// pour les ajouter à
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AddVideoFiles(object sender, EventArgs e)
        {
            // Open a file dialog to let the user pick one or more video files.
            using (var ofd = new OpenFileDialog())
            {
                ofd.Multiselect = true;
                ofd.Filter = "Video files|*.mp4;*.mov;*.mkv;*.avi;*.3gp;*.webm|All files|*.*";
                ofd.Title = "Select video files";

                if (ofd.ShowDialog(this) != DialogResult.OK)
                    return;

                var items = new List<MaterialListBoxItem>();

                foreach (var fullPath in ofd.FileNames)
                {
                    // Create a MaterialListBoxItem for each selected file.
                    var item = new MaterialListBoxItem
                    {
                        Text = Path.GetFileNameWithoutExtension(fullPath) + "_vod",
                        SecondaryText = fullPath,
                        Tag = AutoVodMakerVideoType.FILE
                    };

                    items.Add(item);
                }

                if (items.Count > 0)
                {
                    // Add all items to the list control.
                    fileToEditLister.AddItems(items.ToArray());
                }
            }
        }

        /// <summary>
        /// Supprime des elements de fileToEditLister.
        /// Si des elements sont selectionnés, on les supprime
        /// Sinon on affiche une popup de confirmation, pour tout supprimer
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void DelVideoFiles(object sender, EventArgs e)
        {
            // If there are selected items, remove only those.
            if (fileToEditLister.SelectedIndex > 0)
            {
                // Copy selected items to avoid modifying the collection while iterating.
                var toRemove = fileToEditLister.SelectedItems.Cast<MaterialListBoxItem>().ToList();
                fileToEditLister.Items.RemoveAt(fileToEditLister.SelectedIndex);
            }
            else
            {
                // No selection: ask for confirmation to remove all items.
                var result = MessageBox.Show(
                    this,
                    "No items are selected. Do you want to remove all video files from the list?",
                    "Confirm remove all",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)
                {
                    fileToEditLister.Items.Clear();
                }
            }
            fileToEditLister.SelectedIndex = -1;
        }

        /// <summary>
        /// Select all items
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void SelectAllVideoFiles(object sender, EventArgs e)
        {
            // Clear any existing selection then select every item in the list.
            fileToEditLister.SelectedItems.Clear();

            foreach (var obj in fileToEditLister.Items)
            {
                if (obj is MaterialListBoxItem item)
                {
                    fileToEditLister.SelectedItems.Add(item);
                }
            }
        }

        /// <summary>
        /// Deselect all elements
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void DeselectAllVideoFiles(object sender, EventArgs e)
        {
            fileToEditLister.SelectedItems.Clear();
        }

        private void OpenInfoPopup(object sender, EventArgs e)
        {
            List<(string code, decimal value)> infos = new List<(string code, decimal value)>
            {
                ("[MARGIN]", numMargin.Value),
                ("[VOL]", numVolume.Value),
                ("[CLIP]", numClipSize.Value),
                ("[PARALLEL]", numParallelRenders.Value),
                ("[BITRATE_CALCULATION]", (qualitySlider.Value * 60)/1000),
            };
            string tag = ((Control)sender).Tag.ToString();
            Info popupInfo = new Info(tag = tag, infos);
            popupInfo.ShowDialog();
        }

        private void labelRequireYTDLP_Click(object sender, EventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://github.com/yt-dlp/yt-dlp",
                UseShellExecute = true
            });
        }

        private void settupingButton_Click(object sender, EventArgs e)
        {
            new Setup().ShowDialog();
        }

        public async Task RunCommandsInParallelAsync(
    IEnumerable<string> commands,
    int maxParallel)
        {
            var semaphore = new SemaphoreSlim(maxParallel);

            var tasks = commands.Select(async cmd =>
            {
                await semaphore.WaitAsync();
                try
                {
                    await RunCmdAsync(cmd);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
        }

        public Task RunCmdAsync(string command)
        {
            return Task.Run(() =>
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/C " + command,
                    UseShellExecute = true,          // obligatoire pour afficher la fenêtre
                    CreateNoWindow = false,
                    WindowStyle = ProcessWindowStyle.Normal
                });
            });
        }

        private async void Execute(object sender, EventArgs e)
        {
            string[] cmds = BuildCommands();
            //await RunCommandsInParallelAsync(cmds, 1);
        }

        private string[] BuildCommands()
        {
            string[] resultat = [];

            foreach (MaterialListBoxItem item in fileToEditLister.Items)
            {
                string cmd = "auto-editor ";

                // lien ou url de fichier
                cmd += $"\"{item.SecondaryText}\" ";

                // seuil audio / audio treshold
                cmd += $"--edit audio:threshold={numVolume.Value}% ";

                // marge / margin

                // 0.5 seconds of padding on both sides
                // auto-editor video.mp4 --margin 0.5sec

                // 0.3s before, 1.5s after
                // auto-editor video.mp4 --margin 0.3sec,1.5sec

                cmd += $"--margin {numMargin.Value}sec";
                if (bothInAndOutMarginSwitch.Checked && numMargin.Value != numMarginOut.Value)
                {
                    cmd += $",{numMarginOut.Value}sec";
                }

                cmd += " ";

                // export selon les logiciel de montage
                if (exportVideoEditorProjectFileSwitch.Checked)
                {
                    // Adobe Premiere Pro
                    // Davinci Resolve
                    // Final Cut Pro
                    // Shotcut
                    // Sony Vegas Pro (use premiere format)
                    // Kdenlive
                    string editorcode = "";
                    switch (videoEditingSoftwareSelector.Text)
                    {
                        case "Adobe Premiere Pro":
                        case "Sony Vegas Pro":
                            editorcode = "premiere";
                            break;

                        case "Davinci Resolve":
                            editorcode = "resolve";
                            break;

                        case "Final Cut Pro":
                            editorcode = "final-cut-pro";
                            break;

                        case "Shotcut":
                            editorcode = "shotcut";
                            break;

                        case "Kdenlive":
                            editorcode = "kdenlive";
                            break;
                    }

                    cmd += $"--export {editorcode} ";
                }

                // export direct, sous ffmpeg
                else
                {
                    string bitrate = "";
                    if (bitrateAutoSwitch.Checked)
                    {
                        bitrate = "auto";
                    }
                    else
                    {
                        bitrate = $"{qualitySlider.Value}M";
                    }
                    cmd += $"-b:v {bitrate} ";

                    cmd += $"-o {item.Text}{Path.GetExtension(item.SecondaryText)} ";
                }

                resultat = resultat.Append(cmd).ToArray();
            }
            return resultat;
        }

        private void bothInAndOutMarginSwitch_CheckedChanged(object sender, EventArgs e)
        {
            numMarginOut.Enabled = !((MaterialSwitch)sender).Checked;
        }

        private void bitrateAutoSwitch_CheckedChanged(object sender, EventArgs e)
        {
            qualitySlider.Enabled = !bitrateAutoSwitch.Checked && !exportVideoEditorProjectFileSwitch.Checked;
        }
    }

    public static class AutoVodMakerVideoType
    {
        public static string FILE = "File";
        public static string YOUTUBE = "Yt";
    }
}