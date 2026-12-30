using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Dual Orb Patcher")]
[assembly: AssemblyVersion("1.0.0.0")]

class Rec { public int Off; public byte[] Data; }

class Patch
{
    public string File, Name, Desc = "", Group = "", Error;
    public bool Recommended;
    public CheckBox Box;
    public List<Rec> Recs = new List<Rec>();
    public int Truncate = -1;
    public bool On;
    public Label Warn;
}

static class Core
{
    // Every patch was checked against these ROMs
    public static string KnownRom(byte[] b)
    {
        if (b.Length != 0x180000 && b.Length != 0x200000) return null;
        switch (Crc(b))
        {
            case 0x9D7BD920: return "original Japanese version";
            case 0xA1B429E9: return "English translation by minhnhattonthat, v1.5";
            case 0x9EA0B01A: return "English translation by gametranslate.us, v1.0.2";
            case 0xBB01A078: return "English translation by gametranslate.us, v1.0.3";
        }
        return null;
    }
    const int SumPos = 0x7FDC; // checksum bytes, always rebuilt after patching

    public static void ReadIps(byte[] b, Patch p)
    {
        if (b.Length < 8 || Encoding.ASCII.GetString(b, 0, 5) != "PATCH") throw new Exception("This is not an IPS patch.");
        int i = 5;
        while (true)
        {
            if (i + 3 > b.Length) throw new Exception("The patch file is damaged (it ends too soon).");
            int off = b[i] << 16 | b[i + 1] << 8 | b[i + 2];
            // "EOF" is also a valid offset, so only treat it as the end where the file really ends
            if (off == 0x454F46 && (b.Length - i == 3 || b.Length - i == 6))
            {
                if (b.Length - i == 6) p.Truncate = b[i + 3] << 16 | b[i + 4] << 8 | b[i + 5];
                return;
            }
            if (i + 5 > b.Length) throw new Exception("The patch file is damaged (it ends too soon).");
            int n = b[i + 3] << 8 | b[i + 4];
            i += 5;
            byte[] d;
            if (n > 0)
            {
                if (i + n > b.Length) throw new Exception("The patch file is damaged (it ends too soon).");
                d = new byte[n];
                Array.Copy(b, i, d, 0, n);
                i += n;
            }
            else
            {
                if (i + 3 > b.Length) throw new Exception("The patch file is damaged (it ends too soon).");
                d = new byte[b[i] << 8 | b[i + 1]];
                for (int k = 0; k < d.Length; k++) d[k] = b[i + 2];
                i += 3;
            }
            p.Recs.Add(new Rec { Off = off, Data = d });
        }
    }

    static Dictionary<int, byte> Map(Patch p)
    {
        var m = new Dictionary<int, byte>();
        foreach (var r in p.Recs)
            for (int k = 0; k < r.Data.Length; k++)
                if (r.Off + k < SumPos || r.Off + k > SumPos + 3) m[r.Off + k] = r.Data[k];
        return m;
    }

    public static bool Clash(Patch a, Patch b)
    {
        var ma = Map(a);
        foreach (var kv in Map(b))
        {
            byte v;
            if (ma.TryGetValue(kv.Key, out v) && v != kv.Value) return true;
        }
        return false;
    }

    public static byte[] Apply(byte[] rom, IEnumerable<Patch> patches)
    {
        byte[] o = (byte[])rom.Clone();
        foreach (var p in patches)
        {
            foreach (var r in p.Recs)
            {
                if (r.Off + r.Data.Length > o.Length) Array.Resize(ref o, r.Off + r.Data.Length);
                Array.Copy(r.Data, 0, o, r.Off, r.Data.Length);
            }
            if (p.Truncate >= 0 && p.Truncate < o.Length) Array.Resize(ref o, p.Truncate);
        }
        FixChecksum(o);
        return o;
    }

    static void FixChecksum(byte[] o)
    {
        if (o.Length != 0x180000 && o.Length != 0x200000 && o.Length != 0x400000) return;
        o[SumPos] = 0xFF; o[SumPos + 1] = 0xFF; o[SumPos + 2] = 0; o[SumPos + 3] = 0;
        uint s = 0;
        for (int i = 0; i < o.Length; i++) s += o[i];
        // a 1.5 MB game counts its last 512 KB twice
        if (o.Length == 0x180000) for (int i = 0x100000; i < o.Length; i++) s += o[i];
        s &= 0xFFFF;
        uint c = s ^ 0xFFFF;
        o[SumPos] = (byte)c; o[SumPos + 1] = (byte)(c >> 8);
        o[SumPos + 2] = (byte)s; o[SumPos + 3] = (byte)(s >> 8);
    }

    public static byte[] LoadRom(string path)
    {
        byte[] b = File.ReadAllBytes(path);
        if (b.Length % 1024 == 512) // old copier header
        {
            byte[] c = new byte[b.Length - 512];
            Array.Copy(b, 512, c, 0, c.Length);
            return c;
        }
        return b;
    }

    public static uint Crc(byte[] b)
    {
        uint c = 0xFFFFFFFF;
        foreach (byte x in b)
        {
            c ^= x;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1;
        }
        return ~c;
    }

    // A .txt holds the description, plus two optional lines:
    // "Group: name" (only one patch of a group can be ticked) and "Recommended"
    static void ReadText(string[] lines, Patch p)
    {
        var d = new List<string>();
        foreach (string l in lines)
        {
            string x = l.Trim();
            if (x.StartsWith("Group:")) p.Group = x.Substring(6).Trim();
            else if (x == "Recommended") p.Recommended = true;
            else d.Add(x);
        }
        p.Desc = string.Join("\n", d.ToArray()).Trim();
    }

    public static List<Patch> LoadFolder(string dir)
    {
        var l = new List<Patch>();
        if (!Directory.Exists(dir)) return l;
        string[] files = Directory.GetFiles(dir, "*.ips");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        foreach (string f in files)
        {
            var p = new Patch { File = f, Name = Path.GetFileNameWithoutExtension(f) };
            try
            {
                string t = Path.ChangeExtension(f, ".txt");
                if (File.Exists(t)) ReadText(File.ReadAllLines(t), p);
                ReadIps(File.ReadAllBytes(f), p);
            }
            catch (Exception e) { p.Error = e.Message; }
            l.Add(p);
        }
        return l;
    }
}

static class Ui
{
    // Sizes in the code are for a 100% screen. This enlarges the window and everything in it to the real screen scale.
    public static void Fit(Form f)
    {
        float k;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f;
        if (k == 1f) return;
        var all = new List<Control>();
        foreach (Control c in f.Controls) all.Add(c);
        var anchors = new List<AnchorStyles>();
        var bounds = new List<Rectangle>();
        foreach (var c in all)
        {
            anchors.Add(c.Anchor);
            bounds.Add(c.Bounds);
            c.Anchor = AnchorStyles.Top | AnchorStyles.Left; // so resizing the window doesn't move it
        }
        Size client = f.ClientSize, min = f.MinimumSize;
        f.MinimumSize = Size.Empty;
        f.ClientSize = new Size((int)(client.Width * k), (int)(client.Height * k));
        f.MinimumSize = new Size((int)(min.Width * k), (int)(min.Height * k));
        for (int i = 0; i < all.Count; i++)
        {
            Rectangle r = bounds[i];
            all[i].SetBounds((int)(r.X * k), (int)(r.Y * k), (int)(r.Width * k), (int)(r.Height * k));
            all[i].Anchor = anchors[i];
        }
    }
}

class AddForm : Form
{
    public TextBox NameBox = new TextBox(), DescBox = new TextBox();
    public AddForm(string name)
    {
        Text = "Add a patch";
        Font = SystemFonts.MessageBoxFont;
        AutoScaleMode = AutoScaleMode.None; // Ui.Fit does it
        ClientSize = new Size(460, 220);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(new Label { Text = "Name shown in the list:", Location = new Point(12, 12), AutoSize = true });
        NameBox.SetBounds(12, 34, 436, 24); NameBox.Text = name;
        Controls.Add(NameBox);
        Controls.Add(new Label { Text = "What does it do? (one or two short lines)", Location = new Point(12, 70), AutoSize = true });
        DescBox.Multiline = true; DescBox.SetBounds(12, 92, 436, 76);
        Controls.Add(DescBox);
        var ok = new Button { Text = "Add", DialogResult = DialogResult.OK };
        ok.SetBounds(262, 180, 90, 28);
        var no = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        no.SetBounds(358, 180, 90, 28);
        Controls.Add(ok); Controls.Add(no);
        AcceptButton = ok; CancelButton = no;
        Ui.Fit(this);
    }
}

class MainForm : Form
{
    readonly string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "patches");
    readonly string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DualOrbPatcher.txt");
    readonly TextBox romBox = new TextBox();
    readonly Label romInfo = new Label(), count = new Label();
    readonly Panel list = new Panel();
    readonly Button go = new Button();
    List<Patch> patches = new List<Patch>();
    byte[] rom;
    bool clean;

    Button Btn(string text, int x, int y, int w, AnchorStyles a, EventHandler h)
    {
        var b = new Button { Text = text, Anchor = a };
        b.SetBounds(x, y, w, 28);
        b.Click += h;
        Controls.Add(b);
        return b;
    }

    public MainForm()
    {
        Text = "Dual Orb Patcher";
        Font = SystemFonts.MessageBoxFont;
        AutoScaleMode = AutoScaleMode.None; // Ui.Fit does it
        ClientSize = new Size(640, 620);
        MinimumSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        const AnchorStyles TL = AnchorStyles.Top | AnchorStyles.Left, TR = AnchorStyles.Top | AnchorStyles.Right,
            BL = AnchorStyles.Bottom | AnchorStyles.Left, BR = AnchorStyles.Bottom | AnchorStyles.Right;

        Controls.Add(new Label { Text = "1. Choose your Dual Orb ROM (Japanese or already translated to English)", Location = new Point(12, 12), AutoSize = true });
        romBox.ReadOnly = true;
        romBox.SetBounds(12, 36, 510, 24);
        romBox.Anchor = TL | AnchorStyles.Right;
        Controls.Add(romBox);
        Btn("Browse...", 532, 33, 96, TR, delegate { BrowseRom(); });
        romInfo.SetBounds(12, 64, 616, 20);
        romInfo.Anchor = TL | AnchorStyles.Right;
        Controls.Add(romInfo);

        Controls.Add(new Label { Text = "2. Tick the patches you want (one option of each kind)", Location = new Point(12, 96), AutoSize = true });
        Btn("Recommended", 436, 90, 114, TR, delegate { Tick(true); });
        Btn("None", 558, 90, 70, TR, delegate { Tick(false); });

        list.SetBounds(12, 124, 616, 400);
        list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        list.AutoScroll = true;
        list.BorderStyle = BorderStyle.FixedSingle;
        list.BackColor = Color.White;
        list.ForeColor = Color.Black;
        Controls.Add(list);

        Btn("Add a patch...", 12, 532, 120, BL, delegate { AddPatch(null); });
        Btn("Open patches folder", 140, 532, 180, BL, delegate {
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
        });
        Btn("Refresh", 328, 532, 80, BL, delegate { Reload(); });

        count.SetBounds(12, 582, 400, 20);
        count.Anchor = BL;
        Controls.Add(count);
        go.Text = "3. Create patched ROM";
        go.SetBounds(438, 572, 190, 36);
        go.Anchor = BR;
        go.Click += delegate { Create(); };
        Controls.Add(go);

        DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (s, e) => {
            foreach (string f in (string[])e.Data.GetData(DataFormats.FileDrop))
                if (f.EndsWith(".ips", StringComparison.OrdinalIgnoreCase)) AddPatch(f); else SetRom(f);
        };

        Ui.Fit(this);
        string[] saved = new string[0];
        try { if (File.Exists(cfg)) saved = File.ReadAllLines(cfg); } catch { }
        patches = Core.LoadFolder(dir);
        for (int i = 1; i < saved.Length; i++)
            foreach (var p in patches) if (p.Name == saved[i] && p.Error == null) p.On = true;
        Rebuild();
        if (saved.Length > 0 && File.Exists(saved[0])) SetRom(saved[0]);
        else ShowRom("No ROM chosen yet.", SystemColors.ControlText);
        FormClosing += delegate {
            var l = new List<string> { romBox.Text };
            foreach (var p in patches) if (p.On) l.Add(p.Name);
            try { File.WriteAllLines(cfg, l.ToArray()); } catch { }
        };
    }

    void ShowRom(string t, Color c) { romInfo.Text = t; romInfo.ForeColor = c; UpdateState(); }

    void BrowseRom()
    {
        using (var d = new OpenFileDialog { Filter = "SNES ROM (*.sfc;*.smc)|*.sfc;*.smc|All files|*.*", Title = "Choose your Dual Orb ROM" })
            if (d.ShowDialog(this) == DialogResult.OK) SetRom(d.FileName);
    }

    void SetRom(string path)
    {
        rom = null; clean = false; romBox.Text = "";
        try
        {
            if (new FileInfo(path).Length > 0x900000) throw new Exception("this file is too big to be the game.");
            byte[] b = Core.LoadRom(path);
            if (b.Length < 0x180000) throw new Exception("this file is not Dual Orb.");
            rom = b;
            romBox.Text = path;
            string known = Core.KnownRom(b);
            clean = known != null;
            if (clean) ShowRom("ROM is correct: " + known + ".", Color.Green);
            else ShowRom("Warning: this is not one of the ROMs that work. The patched game may fail.", Color.Firebrick);
        }
        catch (Exception e) { ShowRom("Can't use that file: " + e.Message, Color.Firebrick); }
    }

    void Reload()
    {
        var on = new List<string>();
        foreach (var p in patches) if (p.On) on.Add(p.Name);
        patches = Core.LoadFolder(dir);
        foreach (var p in patches) p.On = p.Error == null && on.Contains(p.Name);
        Rebuild();
    }

    void Rebuild()
    {
        list.SuspendLayout();
        list.AutoScrollPosition = Point.Empty;
        var old = new List<Control>();
        foreach (Control c in list.Controls) old.Add(c);
        list.Controls.Clear();
        foreach (var c in old) c.Dispose();
        Font bold = new Font(Font, FontStyle.Bold);
        // measured from the real font so nothing is cut at any screen scale
        int line = Font.Height, pad = line / 2, x = pad, y = pad;
        int width = list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - pad * 2;
        foreach (var it in patches)
        {
            Patch p = it;
            var cb = new CheckBox { Text = p.Name.Replace("&", "&&"), Font = bold, Checked = p.On, Enabled = p.Error == null, AutoSize = true, Location = new Point(x, y) };
            p.Box = cb;
            cb.CheckedChanged += delegate {
                p.On = cb.Checked;
                if (p.On && p.Group != "")
                    foreach (var o in patches) if (o != p && o.On && o.Group == p.Group) o.Box.Checked = false;
                UpdateState();
            };
            list.Controls.Add(cb);
            y += line + 6;
            string text = p.Error != null ? "Can't be used: " + p.Error : p.Desc;
            if (text != "")
            {
                int w = width - line * 2;
                var d = new Label { Text = text, UseMnemonic = false, Location = new Point(x + line + 4, y), ForeColor = p.Error != null ? Color.Firebrick : Color.FromArgb(80, 80, 80) };
                d.Size = new Size(w, TextRenderer.MeasureText(text, Font, new Size(w, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 2);
                if (p.Error == null) d.Click += delegate { cb.Checked = !cb.Checked; };
                list.Controls.Add(d);
                y += d.Height;
            }
            p.Warn = new Label { UseMnemonic = false, ForeColor = Color.Firebrick, AutoSize = false, Visible = false };
            p.Warn.SetBounds(x + line + 4, y, width - line * 2, line + 2);
            list.Controls.Add(p.Warn);
            y += line * 3 / 2;
        }
        if (patches.Count == 0)
            list.Controls.Add(new Label { Text = "No patches found. Use \"Add a patch...\" or put .ips files in the patches folder.", AutoSize = true, Location = new Point(x, y) });
        list.ResumeLayout();
        UpdateState();
    }

    void Tick(bool on)
    {
        foreach (var p in patches) p.On = on && p.Recommended && p.Error == null;
        Rebuild();
    }

    List<Patch> Chosen() { return patches.FindAll(p => p.On); }

    // Marks ticked patches that write different bytes to the same place
    List<string> Clashes()
    {
        var res = new List<string>();
        var on = Chosen();
        foreach (var p in patches) if (p.Warn != null) p.Warn.Visible = false;
        for (int a = 0; a < on.Count; a++)
            for (int b = a + 1; b < on.Count; b++)
                if (Core.Clash(on[a], on[b]))
                {
                    res.Add(on[a].Name + "  +  " + on[b].Name);
                    on[a].Warn.Text = "Conflicts with: " + on[b].Name; on[a].Warn.Visible = true;
                    on[b].Warn.Text = "Conflicts with: " + on[a].Name; on[b].Warn.Visible = true;
                }
        return res;
    }

    void UpdateState()
    {
        int n = Chosen().Count, c = Clashes().Count;
        count.Text = n + " of " + patches.Count + " patches ticked" + (c > 0 ? " - some conflict, see the red lines" : "");
        count.ForeColor = c > 0 ? Color.Firebrick : SystemColors.ControlText;
        go.Enabled = rom != null && n > 0;
    }

    static string Clean(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, ' ');
        return s.Trim().TrimEnd('.');
    }

    void AddPatch(string src)
    {
        if (src == null)
            using (var d = new OpenFileDialog { Filter = "IPS patch (*.ips)|*.ips", Title = "Choose the patch to add" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                src = d.FileName;
            }
        try
        {
            var t = new Patch();
            Core.ReadIps(File.ReadAllBytes(src), t);
            using (var f = new AddForm(Path.GetFileNameWithoutExtension(src)))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                string name = Clean(f.NameBox.Text);
                if (name == "") throw new Exception("The patch needs a name.");
                Directory.CreateDirectory(dir);
                string dst = Path.Combine(dir, name + ".ips");
                if (File.Exists(dst) && MessageBox.Show(this, "\"" + name + "\" is already in the list. Replace it?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                if (Path.GetFullPath(src).ToLowerInvariant() != Path.GetFullPath(dst).ToLowerInvariant()) File.Copy(src, dst, true);
                File.WriteAllText(Path.ChangeExtension(dst, ".txt"), f.DescBox.Text.Trim());
            }
            Reload();
        }
        catch (Exception e) { MessageBox.Show(this, "The patch was not added.\n\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    void Create()
    {
        var clash = Clashes();
        if (clash.Count > 0 && MessageBox.Show(this, "These patches change the same part of the game, so the game will probably break:\n\n" + string.Join("\n", clash.ToArray()) + "\n\nIt is better to untick one of them. Create the ROM anyway?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        if (!clean && MessageBox.Show(this, "This is not one of the ROMs that work, so the patched game may not work.\n\nCreate it anyway?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        using (var d = new SaveFileDialog { Filter = "SNES ROM (*.sfc)|*.sfc", Title = "Save the patched ROM", InitialDirectory = Path.GetDirectoryName(romBox.Text), FileName = Path.GetFileNameWithoutExtension(romBox.Text) + " (patched).sfc" })
        {
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                if (Path.GetFullPath(d.FileName).ToLowerInvariant() == Path.GetFullPath(romBox.Text).ToLowerInvariant())
                    throw new Exception("Choose another file name, so your original ROM stays untouched.");
                var on = Chosen();
                File.WriteAllBytes(d.FileName, Core.Apply(rom, on));
                var names = new List<string>();
                foreach (var p in on) names.Add("- " + p.Name);
                MessageBox.Show(this, "Done! Your patched game is:\n" + d.FileName + "\n\nPatches in it:\n" + string.Join("\n", names.ToArray()), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception e) { MessageBox.Show(this, "The ROM was not created.\n\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
