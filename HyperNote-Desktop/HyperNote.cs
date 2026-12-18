using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("HyperNote")]
[assembly: AssemblyProduct("HyperNote")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

static class Program {
    [DllImport("shell32.dll", CharSet=CharSet.Unicode)]
    static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    public static byte[] Resource(string name) {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var reader = new BinaryReader(stream))
            return reader.ReadBytes((int)stream.Length);
    }

    [STAThread]
    static void Main() {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) => {
            string name = new AssemblyName(e.Name).Name;
            if (name != "Microsoft.Web.WebView2.Core" && name != "Microsoft.Web.WebView2.WinForms") return null;
            return Assembly.Load(Resource(name + ".dll"));
        };
        try {
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            Marshal.ThrowExceptionForHR(SetCurrentProcessExplicitAppUserModelID("HyperNote.Desktop"));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#if TEST
            string root = Path.Combine(Application.StartupPath, "TestProfile");
#else
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HyperNote");
#endif
            string bin = Path.Combine(root, "1.0.3537.50");
            Directory.CreateDirectory(bin);
            string loader = Path.Combine(bin, "WebView2Loader.dll");
            byte[] bytes = Resource("loader");
            if (!File.Exists(loader) || !File.ReadAllBytes(loader).SequenceEqual(bytes))
                File.WriteAllBytes(loader, bytes);
            Application.Run(new NoteWindow(root, bin));
        } catch (Exception ex) { Error(ex); }
    }

    public static void Error(Exception ex) {
#if TEST
        File.WriteAllText(Path.Combine(Application.StartupPath, "result.txt"), ex.ToString());
        Environment.ExitCode = 1;
#else
        MessageBox.Show("无法启动 HyperNote，请检查 WebView2 运行时和本地目录权限。\n" + ex.Message,
            "HyperNote", MessageBoxButtons.OK, MessageBoxIcon.Error);
#endif
    }
}

sealed class NoteWindow : Form {
    const string Home = "https://hypernote.invalid/index.html";
    readonly WebView2 view = new WebView2();
    bool closing;

    public NoteWindow(string root, string bin) {
        Text = "HyperNote · 我的笔记";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        Size screen = Screen.PrimaryScreen.WorkingArea.Size;
        float scale;
        using (var g = CreateGraphics()) scale = g.DpiX / 96;
        Size = new Size(Math.Min((int)(1180*scale), screen.Width), Math.Min((int)(820*scale), screen.Height));
        MinimumSize = new Size(420, 420);
        CoreWebView2Environment.SetLoaderDllFolderPath(bin);
        view.CreationProperties = new CoreWebView2CreationProperties {
            UserDataFolder = Path.Combine(root, "Profile")
        };
        view.Dock = DockStyle.Fill;
        Controls.Add(view);
        Shown += Start;
    }

    async void Start(object sender, EventArgs args) {
        try {
            await view.EnsureCoreWebView2Async(null);
            var core = view.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.NavigationStarting += (s,e) => e.Cancel = e.Uri != Home;
            core.NewWindowRequested += (s,e) => e.Handled = true;
            // A fixed local origin preserves IndexedDB and directory permissions across upgrades.
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (s,e) => {
                bool home = e.Request.Uri == Home;
                e.Response = core.Environment.CreateWebResourceResponse(
                    home ? new MemoryStream(Program.Resource("page")) : null,
                    home ? 200 : 404, home ? "OK" : "Not Found",
                    "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
            };
#if TEST
            core.NavigationCompleted += async (s,e) => {
                try {
                    if (!e.IsSuccess) throw new Exception(e.WebErrorStatus.ToString());
                    await System.Threading.Tasks.Task.Delay(600);
                    string result = await core.ExecuteScriptAsync(@"(()=>{
                        const existing = items.some(i=>i.content==='desktop-test');
                        if (!existing) { $('note').value='desktop-test'; $('save').click(); }
                        return [existing,items.length,typeof showDirectoryPicker,document.querySelector('footer').textContent,$('fileState').textContent];
                    })()");
                    File.WriteAllText(Path.Combine(Application.StartupPath,"result.txt"), result);
                } catch(Exception ex) { Program.Error(ex); }
                Close();
            };
#endif
            core.Navigate(Home);
        } catch (Exception ex) {
            if (!IsDisposed) { Program.Error(ex); closing = true; Close(); }
        }
    }

    protected override async void OnFormClosing(FormClosingEventArgs e) {
        base.OnFormClosing(e);
        if (closing || e.Cancel || view.CoreWebView2 == null) return;
        e.Cancel = true;
        string state;
        try {
            state = await view.CoreWebView2.ExecuteScriptAsync(
                "writing || busy ? 1 : ((storageBlocked || backupFailed) && !primary && (items.length || projects.length) ? 2 : 0)");
        } catch { state = "null"; }
        if (IsDisposed || closing) return;
        if (state != "0" && MessageBox.Show(this, "笔记可能尚未保存，仍要退出吗？", "HyperNote",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        closing = true;
        Close();
    }
}

