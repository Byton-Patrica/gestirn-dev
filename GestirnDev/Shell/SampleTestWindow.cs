using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GestirnDev
{
// Sample testing window: paste input and expected output, run, see which line differs.
internal sealed class SampleTestWindow : DarkDialog
{
    // Plain-text editor box: scroll bars appear only when needed, and pasting never brings formatting along.
    private sealed class PlainBox : RichTextBox
    {
        public PlainBox()
        {
            DetectUrls = false;
            var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), Font = Theme.Ui9, BackColor = Theme.PanelHi, ShowImageMargin = false };
            menu.Items.Add(L.T("Cut", "剪切"), null, (_, _) => Cut());
            menu.Items.Add(L.T("Copy", "复制"), null, (_, _) => Copy());
            menu.Items.Add(L.T("Paste", "粘贴"), null, (_, _) => PastePlain());
            menu.Items.Add(L.T("Select All", "全选"), null, (_, _) => SelectAll());
            foreach (ToolStripItem item in menu.Items) item.ForeColor = Theme.Text;
            ContextMenuStrip = menu;
        }

        private void PastePlain()
        {
            try
            {
                if (Clipboard.ContainsText())
                    SelectedText = Clipboard.GetText().Replace("\r\n", "\n").Replace('\r', '\n').Replace('\u00a0', ' ');
            }
            catch (System.Runtime.InteropServices.ExternalException) { }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.V) || keyData == (Keys.Shift | Keys.Insert)) { PastePlain(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    public string Key { get; private set; }
    public Func<Task<string>> Build;          // compiles the program; null result = it failed
    public string Arguments = "", WorkingDirectory;
    public Encoding InputEncoding = Toolchain.ConsoleEncoding;

    private readonly SampleTest.Set set;
    private readonly List<SampleTest.Result> results = new List<SampleTest.Result>();
    private readonly ListBox list = new ListBox();
    private readonly PlainBox input = new PlainBox(), expected = new PlainBox();
    private readonly RichTextBox actual = new RichTextBox();
    private readonly Label message = new Label();
    private readonly RoundInput limit = new RoundInput("3");
    private readonly PixelButton runAll, runOne, add, remove;
    private CancellationTokenSource running;
    private bool loading;

    public SampleTestWindow(string key, string name)
    {
        Key = key;
        set = SampleTest.Load(key);
        results.AddRange(set.Cases.Select(c => (SampleTest.Result)null));

        Text = L.T("Sample testing", "样例测试") + "  ·  " + name;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        ClientSize = Ui.D(940, 640);
        MinimumSize = Ui.D(720, 520);

        var root = Grid(2, 2);
        root.Padding = Ui.Pad(14, 12, 14, 10);
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.D(196)));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.D(48)));
        Controls.Add(root);

        // ---- the cases
        var left = Grid(1, 2);
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.D(40)));
        list.BorderStyle = BorderStyle.None;
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = Ui.D(34);
        list.IntegralHeight = false;
        list.BackColor = Theme.Raised;
        list.ForeColor = Theme.Text;
        list.DrawItem += DrawCase;
        if (!Theme.IsLight) Native.DarkScrollbars(list);
        left.Controls.Add(Frame(list, Theme.Raised), 0, 0);
        var listButtons = Flow(FlowDirection.LeftToRight);
        add = Button("plus", L.T("Add", "添加"), ButtonKind.Secondary);
        remove = Button("minus", L.T("Delete", "删除"), ButtonKind.Ghost);
        listButtons.Controls.AddRange(new Control[] { add, remove });
        left.Controls.Add(listButtons, 0, 1);
        root.Controls.Add(left, 0, 0);

        // ---- one case
        var right = Grid(2, 5);
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.D(24)));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 46));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.D(56)));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.D(24)));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
        right.Controls.Add(Caption(L.T("Input", "输入")), 0, 0);
        right.Controls.Add(Caption(L.T("Expected output", "期望输出")), 1, 0);
        right.Controls.Add(Frame(Editor(input), Theme.EditorBg), 0, 1);
        right.Controls.Add(Frame(Editor(expected), Theme.EditorBg), 1, 1);
        message.Dock = DockStyle.Fill;
        message.TextAlign = ContentAlignment.MiddleLeft;
        message.Font = Theme.Ui10;
        message.ForeColor = Theme.TextDim;
        message.AutoEllipsis = true;
        message.UseMnemonic = false;
        right.Controls.Add(message, 0, 2);
        right.SetColumnSpan(message, 2);
        var actualCaption = Caption(L.T("What your program printed", "程序实际输出"));
        right.Controls.Add(actualCaption, 0, 3);
        right.SetColumnSpan(actualCaption, 2);
        actual.ReadOnly = true;
        actual.BorderStyle = BorderStyle.None;
        actual.WordWrap = false;
        actual.DetectUrls = false;
        actual.BackColor = Theme.EditorBg;
        actual.ForeColor = Theme.SynPlain;
        actual.Font = Theme.CodeSmall;
        if (!Theme.IsLight) Native.DarkScrollbars(actual);
        var actualFrame = Frame(actual, Theme.EditorBg);
        right.Controls.Add(actualFrame, 0, 4);
        right.SetColumnSpan(actualFrame, 2);
        root.Controls.Add(right, 1, 0);

        // ---- bottom bar
        var timing = Flow(FlowDirection.LeftToRight);
        timing.Controls.Add(Caption(L.T("Time limit (s)", "时间限制（秒）"), true));
        limit.Width = Ui.D(56);
        limit.Box.Text = set.Seconds.ToString(CultureInfo.InvariantCulture);
        timing.Controls.Add(limit);
        root.Controls.Add(timing, 0, 1);
        root.SetColumnSpan(timing, 1);
        var actions = Flow(FlowDirection.RightToLeft);
        var close = Button(null, L.T("Close", "关闭"), ButtonKind.Ghost);
        runAll = Button("run", L.T("Run all", "运行全部"), ButtonKind.Primary);
        runOne = Button(null, L.T("Run this one", "只运行这个"), ButtonKind.Secondary);
        actions.Controls.AddRange(new Control[] { close, runAll, runOne });
        root.Controls.Add(actions, 1, 1);

        add.Click += (_, _) => AddCase();
        remove.Click += (_, _) => RemoveCase();
        close.Click += (_, _) => Close();
        runAll.Click += (_, _) => Start(true);
        runOne.Click += (_, _) => Start(false);
        list.SelectedIndexChanged += (_, _) => ShowCase();
        input.TextChanged += (_, _) => Edited(c => c.Input = input.Text);
        expected.TextChanged += (_, _) => Edited(c => c.Expected = expected.Text);
        FormClosing += (_, _) => { if (running != null) running.Cancel(); Store(); };

        foreach (var c in set.Cases) list.Items.Add(c);
        list.SelectedIndex = 0;
        Shown += (_, _) => input.Focus();
    }

    // ------------------------------------------------------------------ layout helpers

    private static TableLayoutPanel Grid(int columns, int rows)
    {
        return new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, RowCount = rows, BackColor = Theme.Panel, Margin = Padding.Empty };
    }

    private static FlowLayoutPanel Flow(FlowDirection direction)
    {
        return new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = direction, WrapContents = false, BackColor = Theme.Panel, Margin = Padding.Empty, Padding = Ui.Pad(0, 6, 0, 0) };
    }

    private static Card Frame(Control content, Color fill)
    {
        var card = new Card { Dock = DockStyle.Fill, Fill = fill, Radius = 8, Padding = Ui.Pad(8, 8, 6, 6), Margin = Ui.Pad(4, 2, 4, 2) };
        content.Dock = DockStyle.Fill;
        card.Controls.Add(content);
        return card;
    }

    private static RichTextBox Editor(RichTextBox box)
    {
        box.AcceptsTab = true;
        box.WordWrap = false;
        box.ScrollBars = RichTextBoxScrollBars.Both;
        box.BorderStyle = BorderStyle.None;
        box.BackColor = Theme.EditorBg;
        box.ForeColor = Theme.SynPlain;
        box.Font = Theme.CodeSmall;
        if (!Theme.IsLight) Native.DarkScrollbars(box);
        return box;
    }

    private static Label Caption(string text, bool inline = false)
    {
        var l = new Label { Text = text, ForeColor = Theme.TextDim, BackColor = Theme.Panel, Font = Theme.UiSemi, Margin = Ui.Pad(4, 0, 4, 0) };
        if (inline) { l.AutoSize = true; l.Margin = Ui.Pad(4, 7, 6, 0); }
        else { l.Dock = DockStyle.Fill; l.TextAlign = ContentAlignment.MiddleLeft; }
        return l;
    }

    private static PixelButton Button(string glyph, string text, ButtonKind kind)
    {
        var b = new PixelButton { Glyph = glyph, Text = text, Kind = kind, Radius = 8, Height = Ui.D(32), Margin = Ui.Pad(3, 0, 3, 0) };
        b.Width = Math.Max(b.PreferredWidth(), Ui.D(78));
        return b;
    }

    // ------------------------------------------------------------------ cases

    private int Index { get { return Math.Max(0, list.SelectedIndex); } }

    private void Store()
    {
        double s;
        if (double.TryParse(limit.Box.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out s)) set.Seconds = Math.Max(0.1, Math.Min(60, s));
        SampleTest.Save(Key, set);
    }

    private void Edited(Action<SampleTest.Case> change)
    {
        if (loading) return;
        change(set.Cases[Index]);
        if (results[Index] != null) { results[Index] = null; list.Invalidate(); ShowResult(); }
    }

    private void AddCase()
    {
        if (running != null) return;
        var c = new SampleTest.Case();
        set.Cases.Add(c);
        results.Add(null);
        list.Items.Add(c);
        list.SelectedIndex = list.Items.Count - 1;
        input.Focus();
    }

    private void RemoveCase()
    {
        if (running != null) return;
        int i = Index;
        set.Cases.RemoveAt(i);
        results.RemoveAt(i);
        loading = true;
        list.Items.RemoveAt(i);
        loading = false;
        if (set.Cases.Count == 0) { AddCase(); return; }
        list.SelectedIndex = Math.Min(i, list.Items.Count - 1);
        list.Invalidate();
        Store();
    }

    private void ShowCase()
    {
        if (loading || list.SelectedIndex < 0) return;
        loading = true;
        input.Text = set.Cases[Index].Input;
        expected.Text = set.Cases[Index].Expected;
        loading = false;
        ShowResult();
    }

    private static string Short(SampleTest.Result r)
    {
        if (r == null) return "";
        switch (r.Verdict)
        {
            case SampleTest.Verdict.Passed: return L.T("passed", "通过");
            case SampleTest.Verdict.Ran: return L.T("ran", "已运行");
            case SampleTest.Verdict.WrongAnswer: return L.T("differs", "不一致");
            case SampleTest.Verdict.TimeLimit: return L.T("timeout", "超时");
            case SampleTest.Verdict.OutputLimit: return L.T("too much", "输出过多");
            default: return L.T("crashed", "崩溃");
        }
    }

    private static Color ColorOf(SampleTest.Result r)
    {
        if (r == null) return Theme.Muted;
        if (r.Verdict == SampleTest.Verdict.Passed) return Theme.Lime;
        return r.Verdict == SampleTest.Verdict.Ran ? Theme.TextDim : Theme.Red;
    }

    private void DrawCase(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= results.Count) return;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using (var back = new SolidBrush(selected ? Theme.PanelHi : list.BackColor)) e.Graphics.FillRectangle(back, e.Bounds);
        if (selected) using (var bar = new SolidBrush(Theme.Orange)) e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + Ui.D(8), Ui.D(3), e.Bounds.Height - Ui.D(16));
        var box = new Rectangle(e.Bounds.X + Ui.D(10), e.Bounds.Y, e.Bounds.Width - Ui.D(18), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, L.T("Case ", "样例 ") + (e.Index + 1), Theme.Ui10, box, Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        TextRenderer.DrawText(e.Graphics, Short(results[e.Index]), Theme.UiSmall, box, ColorOf(results[e.Index]), TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
    }

    // ------------------------------------------------------------------ results

    private static string Quote(string line)
    {
        if (line == null) return L.T("(no such line)", "（没有这一行）");
        if (line.Length > 60) line = line.Substring(0, 60) + "…";
        return "“" + line.Replace("\t", "→") + "”";
    }

    private static string Describe(SampleTest.Result r)
    {
        string time = "  (" + r.Seconds.ToString("0.00") + "s)";
        switch (r.Verdict)
        {
            case SampleTest.Verdict.Passed:
                return L.T("Passed: the output matches.", "通过：输出和期望一致。") + time;
            case SampleTest.Verdict.Ran:
                return L.T("Finished. No expected output, so nothing was compared.", "运行完成。没有填期望输出，所以不做比对。") + time;
            case SampleTest.Verdict.WrongAnswer:
                string extra = "";
                if (r.ActualLine != null && r.ExpectedLine != null)
                {
                    if (string.Concat(r.ActualLine.Split(' ', '\t')) == string.Concat(r.ExpectedLine.Split(' ', '\t'))) extra = L.T("  Only the spaces differ.", "  只差在空格上。");
                    else if (string.Equals(r.ActualLine, r.ExpectedLine, StringComparison.OrdinalIgnoreCase)) extra = L.T("  Only upper/lower case differs.", "  只差在大小写上。");
                }
                return string.Format(L.T("Line {0} differs.{3}\nexpected {1}, got {2}", "第 {0} 行不一样。{3}\n应该是 {1}，实际是 {2}"), r.Line, Quote(r.ExpectedLine), Quote(r.ActualLine), extra);
            case SampleTest.Verdict.TimeLimit:
                return L.T("Time limit exceeded: it was still running, so it was stopped. Look for a loop that never ends, or a read that waits for more input.",
                           "超时：到时间还没结束，已强制停止。检查有没有死循环，或者程序还在等更多输入。");
            case SampleTest.Verdict.OutputLimit:
                return L.T("Too much output (over 1 MB): stopped. Usually a loop that never ends.", "输出太多（超过 1 MB），已停止。多半是死循环在不停打印。");
            default:
                string why = SampleTest.Explain(r.ExitCode);
                return L.T("The program crashed: ", "程序崩溃了：") + (why ?? L.T("it ended abnormally", "异常结束")) + "  (0x" + r.ExitCode.ToString("X8") + ")";
        }
    }

    private void ShowResult()
    {
        var r = results[Index];
        actual.Clear();
        if (r == null)
        {
            message.ForeColor = Theme.Muted;
            message.Text = L.T("Press \"Run all\" (Ctrl+Enter) to compile and test.", "按“运行全部”（Ctrl+Enter）编译并测试。");
            return;
        }
        message.ForeColor = r.Verdict == SampleTest.Verdict.Passed ? Theme.Lime : r.Verdict == SampleTest.Verdict.Ran ? Theme.TextDim : Theme.Red;
        message.Text = Describe(r);
        var want = SampleTest.Lines(set.Cases[Index].Expected);
        var lines = r.Output.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        int shown = Math.Min(lines.Length, 2000);
        var wrong = Theme.IsLight ? Color.FromArgb(255, 214, 206) : Color.FromArgb(94, 36, 30);
        for (int i = 0; i < shown; i++)
        {
            bool differs = want.Count > 0 && (i < want.Count ? lines[i].TrimEnd(' ', '\t') != want[i] : lines[i].Trim().Length > 0);
            actual.SelectionStart = actual.TextLength;
            actual.SelectionBackColor = differs ? wrong : actual.BackColor;
            actual.SelectionColor = actual.ForeColor;
            actual.AppendText(lines[i] + (i + 1 < shown ? "\n" : ""));
        }
        if (r.Error.Length > 0)
        {
            actual.SelectionStart = actual.TextLength;
            actual.SelectionBackColor = actual.BackColor;
            actual.SelectionColor = Theme.Red;
            actual.AppendText("\n--- stderr ---\n" + (r.Error.Length > 4000 ? r.Error.Substring(0, 4000) : r.Error));
        }
        actual.SelectionStart = 0;
        actual.ScrollToCaret();
    }

    // ------------------------------------------------------------------ running

    private async void Start(bool all)
    {
        if (running != null || Build == null) return;
        Store();
        var source = running = new CancellationTokenSource();
        runAll.Busy = all;
        runOne.Busy = !all;
        add.Enabled = remove.Enabled = false;
        try
        {
            int selected = Index;
            var which = all ? Enumerable.Range(0, set.Cases.Count).ToList() : new List<int> { selected };
            foreach (int i in which) results[i] = null;
            list.Invalidate();
            ShowResult();
            message.ForeColor = Theme.TextDim;
            message.Text = L.T("Compiling…", "正在编译…");
            string exe = await Build();
            if (source.IsCancellationRequested || IsDisposed) return;
            if (exe == null || !File.Exists(exe))
            {
                message.ForeColor = Theme.Red;
                message.Text = L.T("It did not compile. The errors are in the Problems panel of the main window.", "编译没有通过，错误在主窗口的“问题”面板里。");
                return;
            }
            foreach (int i in which)
            {
                message.ForeColor = Theme.TextDim;
                message.Text = string.Format(L.T("Running case {0}…", "正在运行样例 {0}…"), i + 1);
                var c = set.Cases[i];
                var result = await SampleTest.Run(exe, Arguments, WorkingDirectory, c.Input, c.Expected, set.Seconds, InputEncoding, source.Token);
                if (source.IsCancellationRequested || IsDisposed) return;
                results[i] = result;
                list.Invalidate();
            }
            // jump to the first case that failed
            int bad = which.Where(i => results[i].Verdict != SampleTest.Verdict.Passed && results[i].Verdict != SampleTest.Verdict.Ran).DefaultIfEmpty(-1).First();
            list.SelectedIndex = bad >= 0 ? bad : selected;
            ShowResult();
            int passed = which.Count(i => results[i].Verdict == SampleTest.Verdict.Passed);
            int compared = which.Count(i => results[i].Verdict != SampleTest.Verdict.Ran);
            if (all && compared > 1)
                message.Text = string.Format(L.T("{0} of {1} passed.  ", "通过 {0} / {1}。  "), passed, compared) + message.Text;
        }
        catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception || ex is UnauthorizedAccessException)
        {
            if (!IsDisposed) { message.ForeColor = Theme.Red; message.Text = ex.Message; }
        }
        finally
        {
            running = null;
            source.Dispose();
            if (!IsDisposed)
            {
                runAll.Busy = runOne.Busy = false;
                add.Enabled = remove.Enabled = true;
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { e.Handled = e.SuppressKeyPress = true; Close(); return; }
        if (e.Control && e.KeyCode == Keys.Enter || e.KeyCode == Keys.F11) { e.Handled = e.SuppressKeyPress = true; Start(true); return; }
        if (e.Control && e.KeyCode == Keys.A)
        {
            var box = ActiveControl as TextBoxBase;
            if (box != null) { box.SelectAll(); e.Handled = e.SuppressKeyPress = true; return; }
        }
        base.OnKeyDown(e);
    }
}
}
