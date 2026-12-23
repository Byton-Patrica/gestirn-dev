using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GestirnDev
{
// "The built-in compiler is missing or damaged": one click downloads this version's package and puts the
// compiler back. A package already on disk can be used instead (for computers without internet).
internal sealed class RepairDialog : DarkDialog
{
    private readonly Label status;
    private readonly Panel track = new Panel(), fill = new Panel();
    private readonly PixelButton online, local, close;
    private CancellationTokenSource cancel;
    public bool Repaired { get; private set; }

    public RepairDialog(int missingCount)
    {
        Text = L.T("Built-in compiler", "内置编译器");
        ClientSize = Ui.D(560, 270);
        int pad = Ui.D(26), width = ClientSize.Width - pad * 2;
        string title = CompilerBundle.Expected ? L.T("The built-in compiler is damaged", "内置编译器缺失或损坏") : L.T("No compiler in this package", "当前版本没有附带编译器");
        AddLabel(title, pad, Ui.D(20), width, Theme.UiTitle, Theme.Text).Height = Ui.D(30);
        var body = new Label
        {
            Bounds = new Rectangle(pad, Ui.D(60), width, Ui.D(60)), ForeColor = Theme.TextDim, BackColor = BackColor, Font = Theme.Ui10,
            Text = (CompilerBundle.Expected && missingCount > 0
                        ? string.Format(L.T("{0} file(s) of the compiler are missing or changed. ", "编译器有 {0} 个文件缺失或被改动。"), missingCount)
                        : "")
                   + L.T("Gestirn dev can put its own compiler back; nothing else needs to be installed.", "Gestirn dev 可以自己把编译器装回来，不需要安装任何别的软件。"),
        };
        Controls.Add(body);
        track.SetBounds(pad, Ui.D(132), width, Ui.D(8));
        track.BackColor = Theme.Raised;
        fill.SetBounds(0, 0, 0, Ui.D(8));
        fill.BackColor = Theme.Orange;
        track.Controls.Add(fill);
        track.Visible = false;
        Controls.Add(track);
        status = AddLabel(L.T("Downloads about 170 MB from the project's GitHub releases.", "将从项目的 GitHub 发布页下载约 170 MB。"), pad, Ui.D(150), width, Theme.UiSmall, Theme.Muted);
        status.Height = Ui.D(40);
        status.AutoEllipsis = true;

        online = AddButton(L.T("Download & repair", "下载并修复"), ButtonKind.Primary, pad, Ui.D(206), Ui.D(170));
        local = AddButton(L.T("From a package file...", "用本地安装包..."), ButtonKind.Secondary, pad + Ui.D(180), Ui.D(206), Ui.D(190));
        close = AddButton(L.T("Later", "稍后"), ButtonKind.Ghost, ClientSize.Width - pad - Ui.D(110), Ui.D(206), Ui.D(110));
        online.Click += async (_, _) => await Run(null);
        local.Click += async (_, _) =>
        {
            using (var pick = new OpenFileDialog { Filter = L.T("Gestirn dev package", "Gestirn dev 安装包") + " (*.zip)|*.zip" })
                if (pick.ShowDialog(this) == DialogResult.OK) await Run(pick.FileName);
        };
        if (CompilerBundle.FolderTooDeep)
        {
            // repairing cannot help here, moving the program can
            body.Text = L.T("The program sits in a folder whose path is too long, so Windows cannot reach some compiler files. Move the whole Gestirn dev folder somewhere shorter, such as D:\\Gestirn dev.",
                            "程序所在文件夹的路径太长，Windows 访问不到部分编译器文件。请把整个 Gestirn dev 文件夹移到更短的位置（例如 D:\\Gestirn dev）再打开。");
            status.Text = Toolchain.AppDir;
            online.Enabled = local.Enabled = false;
        }
        close.Click += (_, _) => { if (cancel != null) cancel.Cancel(); else DialogResult = Repaired ? DialogResult.OK : DialogResult.Cancel; };
        FormClosing += (_, _) => { if (cancel != null) cancel.Cancel(); };
    }

    private void Progress(double value, string text)
    {
        if (IsDisposed) return;
        track.Visible = true;
        fill.Width = (int)(track.Width * Math.Max(0, Math.Min(1, value)));
        status.Text = text;
        status.ForeColor = Theme.TextDim;
    }

    private async Task Run(string package)
    {
        if (cancel != null) return;
        var source = cancel = new CancellationTokenSource();
        online.Enabled = local.Enabled = false;
        close.Text = L.T("Cancel", "取消");
        string downloaded = null;
        try
        {
            if (package == null)
            {
                Progress(0, L.T("Downloading…", "正在下载…"));
                var down = new Progress<double>(f => Progress(f * 0.7, string.Format(L.T("Downloading… {0:0}%", "正在下载… {0:0}%"), f * 100)));
                package = downloaded = await Updater.Download(CompilerBundle.PackageUrl, down, source.Token);
            }
            double start = downloaded != null ? 0.7 : 0;
            var copy = new Progress<double>(f => Progress(start + f * (1 - start), string.Format(L.T("Restoring the compiler… {0:0}%", "正在还原编译器… {0:0}%"), f * 100)));
            string zip = package;
            await Task.Run(() => CompilerBundle.RestoreFrom(zip, copy, source.Token));
            var still = await Task.Run(() => CompilerBundle.Missing(5));
            if (IsDisposed) return;
            Repaired = still.Count == 0;
            fill.Width = Repaired ? track.Width : fill.Width;
            status.Text = Repaired ? L.T("Done. The compiler is back and checked.", "修复完成，编译器已装回并检查通过。")
                                   : L.T("Some files are still missing: ", "仍有文件缺失：") + string.Join(", ", still);
            status.ForeColor = Repaired ? Theme.Lime : Theme.Red;
        }
        catch (Exception ex) when (ex is WebException || ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException || ex is OperationCanceledException)
        {
            if (IsDisposed) return;
            status.Text = source.IsCancellationRequested ? L.T("Cancelled.", "已取消。") : L.T("Repair failed: ", "修复失败：") + ex.Message;
            status.ForeColor = Theme.Red;
        }
        finally
        {
            if (downloaded != null) { try { File.Delete(downloaded); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            cancel = null;
            if (!IsDisposed)
            {
                online.Enabled = local.Enabled = !Repaired;
                close.Text = Repaired ? L.T("Close", "完成") : L.T("Later", "稍后");
            }
        }
    }
}
}
