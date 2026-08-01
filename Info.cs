using MaterialSkin;
using MaterialSkin.Controls;

namespace AutoVODMaker2
{
    public partial class Info : MaterialForm
    {
        private List<string> AutoTags = ["[MARGIN]", "[VOL]", "[CLIP]", "[PARALLEL]", "[BITRATE_CALCULATION]"];

        public Dictionary<string, string> infoTags = new Dictionary<string, string>
        {
            { "margin", "determines the margin between two sounds that can cause a cut.\r\nReducing that value will increase the rythm of every cut but can cause 'too many cuts' feeling\r\n\r\nYou put the value [MARGIN], it means that you'll have\r\na sound that is at least [VOL]% of the sound, then [MARGIN] seconds, a cut, [MARGIN] seconds before your next sound at [VOL]\r\n(change the sound detected by change the Minimal Volume Value to keep)\r\n" },
            { "volume", "determines the sound value from which a sound will be considered 'to keep'.\r\n\r\nYou choosed [VOL], it means that all sounds below [VOL] will be deleted,\r\nexcept if they are less than [MARGIN] seconds before or after a detected sound.\r\n(change that last value by modifying the margin value)\r\n" },
            { "clip", "Determine the minimal size of a clip. You choosed [CLIP]. So it means there will be no segments shorter than [CLIP] seconds" },
            { "parallel", "Determine the number of videos that will render simultaneously. You choosed [PARALLEL], it means [PARALLEL] will be rendered in same time. It's faster, but require more performances." },
            { "bitrate", "Change the quality of rendering.\r\nShould be between 3 (720p30fps) and 300 (8k60fps)\r\nFor 1080p, we recommend to use '8'\r\n\r\nChosed [BITRATE].\r\nWith that quality, 1 minutes of video is [BITRATE_CALCULATION]MB (+ the audio)\r\n" },
        };

        public Info()
        {
            InitializeComponent();
            var materialSkinManager = MaterialSkinManager.Instance;
            materialSkinManager.AddFormToManage(this);
            materialSkinManager.Theme = MaterialSkinManager.Themes.DARK;
            materialSkinManager.ColorScheme = new ColorScheme(Primary.Teal800, Primary.Teal900, Primary.Teal500, Accent.LightBlue200, TextShade.WHITE);
        }

        public Info(string tag, List<(string code, decimal value)> datas)
        {
            InitializeComponent();
            var materialSkinManager = MaterialSkinManager.Instance;
            materialSkinManager.AddFormToManage(this);
            materialSkinManager.Theme = MaterialSkinManager.Themes.DARK;
            materialSkinManager.ColorScheme = new ColorScheme(Primary.Teal800, Primary.Teal900, Primary.Teal500, Accent.LightBlue200, TextShade.WHITE);
            string text = infoTags[tag];
            foreach (var tg in AutoTags)
            {
                text = text
                    .Replace(tg, $"{datas.Where(w => w.code == tg).First().value}");
            }
            textData.Text = text;
        }

        private void okButton_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}