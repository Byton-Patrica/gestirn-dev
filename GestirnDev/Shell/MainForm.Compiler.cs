using System.Linq;
using System.Threading.Tasks;

namespace GestirnDev
{
// Keeps the built-in compiler working: checks it at start and offers to put it back when it is not.
internal sealed partial class MainForm
{
    private bool repairing;

    // Called once the window is up. The check runs in the background: it looks at every file of the toolchain.
    private async void CheckBundledCompiler()
    {
        int missing = await Task.Run(() => CompilerBundle.Missing().Count);
        if (IsDisposed || closing) return;
        if (missing > 0 || Toolchain.FindCompiler(settings.CompilerPath) == null) RepairCompiler(missing);
    }

    private void CheckCompiler()
    {
        if (Toolchain.FindCompiler(settings.CompilerPath) == null) RepairCompiler();
    }

    private void RepairCompiler(int missing = -1)
    {
        if (repairing) return;
        repairing = true;
        try
        {
            if (missing < 0) missing = CompilerBundle.Missing().Count;
            using (var dialog = new RepairDialog(missing)) dialog.ShowDialog(this);
        }
        finally { repairing = false; }
        UpdateChrome();
    }
}
}
