using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ArcRaidersDB
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--notifica")
            {
                Application.EnableVisualStyles();
                Avvisi.MostraDaPianificazione(args[1]);
                return;
            }
            bool nuovo;
            using (var mutex = new Mutex(true, "ArcRaidersDB-unico", out nuovo))
            {
                if (!nuovo) return;
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }

    static class Avvisi
    {
        static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArcRaidersDB");
        static readonly string File_ = Path.Combine(Dir, "avvisi.json");
        const string Cartella = "ArcRaidersDB";
        static readonly JavaScriptSerializer J = new JavaScriptSerializer();

        public static Icon AppIcon()
        {
            try { return new Icon(typeof(Avvisi).Assembly.GetManifestResourceStream("ArcRaidersDB.icon.ico")); } catch { return SystemIcons.Information; }
        }

        static int Schtasks(string argomenti)
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo("schtasks.exe", argomenti) { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
                p.WaitForExit(15000);
                return p.ExitCode;
            }
            catch { return -1; }
        }

        static string Xml(string s) { return System.Security.SecurityElement.Escape(s ?? ""); }

        /// Sostituisce gli avvisi programmati con la lista [{at,title,body}] (at = millisecondi epoch).
        public static void Programma(string json)
        {
            lock (J)
            {
                Directory.CreateDirectory(Dir);
                // elimina quelli vecchi
                try
                {
                    if (File.Exists(File_))
                    {
                        var vecchi = J.Deserialize<Dictionary<string, object>>(File.ReadAllText(File_));
                        if (vecchi != null && vecchi.ContainsKey("ids"))
                            foreach (var id in (System.Collections.ArrayList)vecchi["ids"])
                                Schtasks("/Delete /TN \"" + Cartella + "\\Avviso-" + id + "\" /F");
                    }
                }
                catch { }
                var lista = J.Deserialize<List<Dictionary<string, object>>>(json) ?? new List<Dictionary<string, object>>();
                var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                var adesso = DateTime.UtcNow.AddSeconds(30);
                var voci = new List<Dictionary<string, object>>();
                var ids = new List<string>();
                int n = 0;
                foreach (var o in lista)
                {
                    if (n >= 40) break;
                    long at; try { at = Convert.ToInt64(o["at"]); } catch { continue; }
                    var quando = epoch.AddMilliseconds(at);
                    if (quando <= adesso) continue;
                    string id = (++n).ToString();
                    string title = o.ContainsKey("title") ? Convert.ToString(o["title"]) : "Arc Raiders";
                    string body = o.ContainsKey("body") ? Convert.ToString(o["body"]) : "";
                    voci.Add(new Dictionary<string, object> { { "id", id }, { "title", title }, { "body", body } });
                    ids.Add(id);
                }
                File.WriteAllText(File_, J.Serialize(new Dictionary<string, object> { { "ids", ids }, { "voci", voci } }));
                string exe = Application.ExecutablePath;
                n = 0;
                foreach (var o in lista)
                {
                    if (n >= ids.Count) break;
                    long at; try { at = Convert.ToInt64(o["at"]); } catch { continue; }
                    var quando = epoch.AddMilliseconds(at);
                    if (quando <= adesso) continue;
                    string id = ids[n++];
                    string locale = quando.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:ss");
                    string fine = quando.ToLocalTime().AddMinutes(10).ToString("yyyy-MM-dd'T'HH:mm:ss");
                    string xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
"<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
"<RegistrationInfo><Description>Avviso evento Arc Raiders DB</Description></RegistrationInfo>" +
"<Triggers><TimeTrigger><StartBoundary>" + locale + "</StartBoundary><EndBoundary>" + fine + "</EndBoundary><Enabled>true</Enabled></TimeTrigger></Triggers>" +
"<Principals><Principal id=\"Author\"><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
"<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>" +
"<StartWhenAvailable>false</StartWhenAvailable><RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable><IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>" +
"<AllowStartOnDemand>true</AllowStartOnDemand><Enabled>true</Enabled><Hidden>false</Hidden><RunOnlyIfIdle>false</RunOnlyIfIdle><WakeToRun>false</WakeToRun>" +
"<ExecutionTimeLimit>PT2M</ExecutionTimeLimit><DeleteExpiredTaskAfter>PT1H</DeleteExpiredTaskAfter><Priority>7</Priority></Settings>" +
"<Actions Context=\"Author\"><Exec><Command>" + Xml(exe) + "</Command><Arguments>--notifica " + id + "</Arguments></Exec></Actions></Task>";
                    string tmp = Path.Combine(Path.GetTempPath(), "arc-avviso-" + id + ".xml");
                    File.WriteAllText(tmp, xml, System.Text.Encoding.Unicode);
                    Schtasks("/Create /TN \"" + Cartella + "\\Avviso-" + id + "\" /XML \"" + tmp + "\" /F");
                    try { File.Delete(tmp); } catch { }
                }
            }
        }

        /// Mostra una notifica di Windows (fumetto che diventa notifica su Windows 10/11).
        public static void Mostra(NotifyIcon ni, string title, string body)
        {
            ni.Visible = true;
            ni.ShowBalloonTip(10000, string.IsNullOrEmpty(title) ? "Arc Raiders DB" : title, string.IsNullOrEmpty(body) ? " " : body, ToolTipIcon.None);
        }

        /// Avviato dall'Utilità di pianificazione: mostra l'avviso e chiude.
        public static void MostraDaPianificazione(string id)
        {
            string title = "Arc Raiders DB", body = "";
            try
            {
                var d = J.Deserialize<Dictionary<string, object>>(File.ReadAllText(File_));
                foreach (Dictionary<string, object> v in (System.Collections.ArrayList)d["voci"])
                    if (Convert.ToString(v["id"]) == id) { title = Convert.ToString(v["title"]); body = Convert.ToString(v["body"]); }
            }
            catch { }
            using (var ni = new NotifyIcon { Icon = AppIcon(), Text = "Arc Raiders DB" })
            {
                var ctx = new ApplicationContext();
                ni.BalloonTipClicked += (s, e) => { try { Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true }); } catch { } ctx.ExitThread(); };
                ni.BalloonTipClosed += (s, e) => ctx.ExitThread();
                var t = new System.Windows.Forms.Timer { Interval = 20000 };
                t.Tick += (s, e) => ctx.ExitThread();
                t.Start();
                Mostra(ni, title, body);
                Application.Run(ctx);
                ni.Visible = false;
            }
        }
    }

    public class MainForm : Form
    {
        const int APP_VERSION = 6; // aumentare quando cambia l'app (non i dati)
        const string HOST = "arcraiders.example";
        static readonly string AppDir = AppDomain.CurrentDomain.BaseDirectory;
        static readonly string Bundled = Path.Combine(AppDir, "www");
        static readonly string DataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArcRaidersDB");
        readonly WebView2 web = new WebView2();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        string root;
        bool busy, tastoOk, catturando;
        const string TASTO = "Ctrl+Alt+P";
        NotifyIcon tray;
        CoreWebView2Environment env;
        OverlayForm overlay;
        const string TASTO_MAPPA = "Ctrl+Alt+M";
        bool tastoMappaOk;

        const string BridgeJs = @"(function(){if(!window.chrome||!window.chrome.webview)return;var n=0,p={};
window.chrome.webview.addEventListener('message',function(e){var d=e.data;if(d&&d.__arc&&p[d.id]){p[d.id](d.r);delete p[d.id];}});
function c(m,a){return new Promise(function(res){var id=++n;p[id]=res;window.chrome.webview.postMessage({__arc:1,id:id,m:m,a:a||[]});});}
window.ArcApp={info:function(){return c('info');},update:function(b,f,v){return c('update',[b,f,v]);},apri:function(u){return c('apri',[u]);},httpGet:function(u,h){return c('httpGet',[u,h||'{}']);},scheduleNotifications:function(j){return c('schedule',[typeof j==='string'?j:JSON.stringify(j)]);},notify:function(t,b){return c('notify',[t||'',b||'']);},cattura:function(s){return c('cattura',[s||0]);},suono:function(t){return c('suono',[t||'']);},mappaGioco:function(){return c('mappaGioco');}};})();";

        public MainForm()
        {
            Text = "Arc Raiders DB";
            try { Icon = new Icon(typeof(MainForm).Assembly.GetManifestResourceStream("ArcRaidersDB.icon.ico")); } catch { }
            BackColor = ColorTranslator.FromHtml("#17111c");
            MinimumSize = new Size(380, 500);
            Size = new Size(1400, 900);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            web.Dock = DockStyle.Fill;
            web.DefaultBackgroundColor = BackColor;
            Controls.Add(web);
            Load += async (s, e) => await Avvia();
            FormClosed += (s, e) => { if (tray != null) { tray.Visible = false; tray.Dispose(); } };
        }

        static int ReadVer(string dir)
        {
            try
            {
                var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(dir, "versione.json")));
                return Convert.ToInt32(d["contenuti"]);
            }
            catch { return 0; }
        }

        static string ScegliRoot()
        {
            int bv = ReadVer(Bundled);
            string best = Bundled; int bestV = bv;
            try
            {
                if (Directory.Exists(DataRoot))
                    foreach (var d in Directory.GetDirectories(DataRoot, "contenuti-*"))
                    {
                        int v = ReadVer(d);
                        if (v > bestV && File.Exists(Path.Combine(d, "index.html"))) { best = d; bestV = v; }
                    }
                // pulizia delle versioni vecchie
                if (Directory.Exists(DataRoot))
                    foreach (var d in Directory.GetDirectories(DataRoot, "contenuti-*"))
                        if (!string.Equals(d, best, StringComparison.OrdinalIgnoreCase))
                            try { Directory.Delete(d, true); } catch { }
            }
            catch { }
            return best;
        }

        async Task Avvia()
        {
            try
            {
                Directory.CreateDirectory(DataRoot);
                env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(DataRoot, "WebView2"));
                await web.EnsureCoreWebView2Async(env);
            }
            catch (Exception ex)
            {
                if (MessageBox.Show("Per aprire Arc Raiders DB serve «Microsoft Edge WebView2», un componente gratuito di Windows.\n\nPremi OK per scaricarlo, installalo e poi riapri l'app.\n\n(" + ex.Message + ")",
                    "Arc Raiders DB", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) == DialogResult.OK)
                    Apri("https://go.microsoft.com/fwlink/p/?LinkId=2124703");
                Close();
                return;
            }
            var cw = web.CoreWebView2;
            cw.Settings.AreDevToolsEnabled = false;
            cw.Settings.IsStatusBarEnabled = false;
            cw.Settings.IsWebMessageEnabled = true;
            // svuota la cache HTTP (non i progressi): così dopo un aggiornamento si vedono sempre i file nuovi
            try { await cw.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache); } catch { }
            root = ScegliRoot();
            cw.SetVirtualHostNameToFolderMapping(HOST, root, CoreWebView2HostResourceAccessKind.Allow);
            await cw.AddScriptToExecuteOnDocumentCreatedAsync(BridgeJs);
            cw.WebMessageReceived += OnMessage;
            cw.NewWindowRequested += (s, e) => { e.Handled = true; Apri(e.Uri); };
            cw.NavigationStarting += (s, e) =>
            {
                Uri u;
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out u) && u.Host != HOST && (u.Scheme == "http" || u.Scheme == "https"))
                { e.Cancel = true; Apri(e.Uri); }
            };
            cw.DocumentTitleChanged += (s, e) => { Text = "Arc Raiders DB"; };
            cw.Navigate("https://" + HOST + "/index.html");
        }

        static void Apri(string url)
        {
            if (url == null || !(url.StartsWith("https://") || url.StartsWith("http://"))) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        void Rispondi(object id, object r)
        {
            web.CoreWebView2.PostWebMessageAsJson(json.Serialize(new Dictionary<string, object> { { "__arc", 1 }, { "id", id }, { "r", r } }));
        }

        void Invia(Dictionary<string, object> m)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)(() =>
            {
                try { web.CoreWebView2.ExecuteScriptAsync("window.__arcUpd&&window.__arcUpd(" + json.Serialize(m) + ")"); } catch { }
            }));
        }

        void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            Dictionary<string, object> d;
            try { d = json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson); } catch { return; }
            if (d == null || !d.ContainsKey("m")) return;
            var id = d.ContainsKey("id") ? d["id"] : null;
            var a = d.ContainsKey("a") ? (d["a"] as System.Collections.ArrayList) : null;
            string m = d["m"] as string;
            if (m == "info")
                Rispondi(id, json.Serialize(new Dictionary<string, object> { { "app", APP_VERSION }, { "contenuti", ReadVer(root) }, { "os", "windows" }, { "schermo", 1 }, { "tasto", tastoOk ? TASTO : "" }, { "tastoMappa", tastoMappaOk ? TASTO_MAPPA : "" } }));
            else if (m == "apri" && a != null && a.Count > 0)
            { Apri(a[0] as string); Rispondi(id, null); }
            else if (m == "httpGet" && a != null && a.Count >= 1)
            {
                string u = a[0] as string, h = a.Count > 1 ? a[1] as string : null;
                Task.Run(() =>
                {
                    string r = HttpGet(u, h);
                    BeginInvoke((Action)(() => Rispondi(id, r)));
                });
            }
            else if (m == "schedule" && a != null && a.Count >= 1)
            {
                string j = a[0] as string;
                Task.Run(() => { try { Avvisi.Programma(j); } catch { } });
                Rispondi(id, "ok");
            }
            else if (m == "notify" && a != null && a.Count >= 2)
            {
                if (tray == null) { tray = new NotifyIcon { Icon = Avvisi.AppIcon(), Text = "Arc Raiders DB" }; tray.BalloonTipClicked += (s2, e2) => { if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }; }
                Avvisi.Mostra(tray, a[0] as string, a[1] as string);
                Rispondi(id, "ok");
            }
            else if (m == "cattura")
            {
                int sec = 0; try { sec = a != null && a.Count > 0 ? Convert.ToInt32(a[0]) : 0; } catch { }
                Rispondi(id, null);
                AvviaCattura(Math.Max(0, Math.Min(15, sec)));
            }
            else if (m == "mappaGioco")
            { Rispondi(id, null); MostraNascondiOverlay(); }
            else if (m == "suono")
            { Schermo.Suono(a != null && a.Count > 0 ? a[0] as string : ""); Rispondi(id, null); }
            else if (m == "update" && a != null && a.Count >= 3)
            {
                Rispondi(id, null);
                if (!busy) { busy = true; string b = a[0] as string, f = a[1] as string, v = Convert.ToString(a[2]); Task.Run(() => Aggiorna(b, f, v)); }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            tastoOk = Schermo.RegisterHotKey(Handle, 1, Schermo.MOD_CONTROL | Schermo.MOD_ALT | Schermo.MOD_NOREPEAT, (uint)Keys.P);
            tastoMappaOk = Schermo.RegisterHotKey(Handle, 2, Schermo.MOD_CONTROL | Schermo.MOD_ALT | Schermo.MOD_NOREPEAT, (uint)Keys.M);
            Schermo.RegisterHotKey(Handle, 3, Schermo.MOD_CONTROL | Schermo.MOD_ALT | Schermo.MOD_NOREPEAT, (uint)Keys.N);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            try { Schermo.UnregisterHotKey(Handle, 1); Schermo.UnregisterHotKey(Handle, 2); Schermo.UnregisterHotKey(Handle, 3); } catch { }
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message msg)
        {
            if (msg.Msg == Schermo.WM_HOTKEY && msg.WParam.ToInt32() == 1) { AvviaCattura(0); return; }
            if (msg.Msg == Schermo.WM_HOTKEY && msg.WParam.ToInt32() == 2) { MostraNascondiOverlay(); return; }
            if (msg.Msg == Schermo.WM_HOTKEY && msg.WParam.ToInt32() == 3) { if (overlay != null && overlay.Visible) overlay.CambiaMappa(1); else MostraNascondiOverlay(); return; }
            base.WndProc(ref msg);
        }

        // Finestra «Cosa cercare» sopra il gioco: è una finestra normale di Windows sempre in primo piano.
        // Non entra nel gioco, non legge la sua memoria e non fa foto dello schermo.
        async void MostraNascondiOverlay()
        {
            if (env == null || root == null) return;
            try
            {
                if (overlay == null || overlay.IsDisposed)
                {
                    overlay = new OverlayForm();
                    overlay.MostraNascondi();
                    await overlay.Prepara(env, HOST, root);
                    return;
                }
                overlay.MostraNascondi();
            }
            catch { }
        }

        void AvviaCattura(int sec)
        {
            if (catturando || web.CoreWebView2 == null) return;
            catturando = true;
            IntPtr h = Handle;
            Task.Run(async () =>
            {
                if (sec > 0) await Task.Delay(sec * 1000);
                Schermo.Risultato r = Schermo.Cattura(h);
                string js = json.Serialize(r);
                BeginInvoke((Action)(() =>
                {
                    catturando = false;
                    try { web.CoreWebView2.ExecuteScriptAsync("window.__arcShot?window.__arcShot(" + js + "):0"); } catch { }
                }));
            });
        }

        string HttpGet(string url, string headersJson)
        {
            try
            {
                if (url == null || !url.StartsWith("https://")) throw new Exception("solo https");
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = 20000;
                req.UserAgent = "ArcRaidersDB";
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                if (!string.IsNullOrEmpty(headersJson))
                {
                    var hs = json.Deserialize<Dictionary<string, object>>(headersJson);
                    if (hs != null)
                        foreach (var kv in hs)
                        {
                            string k = kv.Key, v = Convert.ToString(kv.Value);
                            if (k.Equals("Accept", StringComparison.OrdinalIgnoreCase)) req.Accept = v;
                            else if (k.Equals("User-Agent", StringComparison.OrdinalIgnoreCase)) req.UserAgent = v;
                            else if (k.Equals("Content-Type", StringComparison.OrdinalIgnoreCase)) req.ContentType = v;
                            else req.Headers[k] = v;
                        }
                }
                HttpWebResponse resp;
                try { resp = (HttpWebResponse)req.GetResponse(); }
                catch (WebException we) when (we.Response is HttpWebResponse) { resp = (HttpWebResponse)we.Response; }
                using (resp)
                using (var sr = new StreamReader(resp.GetResponseStream(), System.Text.Encoding.UTF8))
                    return json.Serialize(new Dictionary<string, object> { { "status", (int)resp.StatusCode }, { "body", sr.ReadToEnd() } });
            }
            catch (Exception ex)
            {
                return json.Serialize(new Dictionary<string, object> { { "status", 0 }, { "body", "" }, { "error", ex.Message } });
            }
        }

        void Aggiorna(string baseUrl, string filesJson, string ver)
        {
            int n;
            string dest = Path.Combine(DataRoot, "contenuti-" + (int.TryParse(ver, out n) ? n : 0));
            string tmp = dest + "-tmp";
            try
            {
                if (!baseUrl.StartsWith("https://raw.githubusercontent.com/")) throw new Exception("indirizzo non valido");
                if (n <= 0) throw new Exception("versione non valida");
                var files = json.Deserialize<List<string>>(filesJson);
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                using (var wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "ArcRaidersDB";
                    for (int i = 0; i < files.Count; i++)
                    {
                        string f = files[i];
                        if (f.Contains("..") || f.StartsWith("/") || f.Contains("\\") || f.Contains(":")) throw new Exception("file non valido");
                        string url = baseUrl + string.Join("/", f.Split('/').Select(Uri.EscapeDataString)) + "?v=" + n;
                        string outp = Path.Combine(tmp, f.Replace('/', Path.DirectorySeparatorChar));
                        Directory.CreateDirectory(Path.GetDirectoryName(outp));
                        wc.Headers[HttpRequestHeader.UserAgent] = "ArcRaidersDB";
                        wc.DownloadFile(url, outp);
                        Invia(new Dictionary<string, object> { { "stato", "progress" }, { "fatto", i + 1 }, { "totale", files.Count } });
                    }
                }
                File.WriteAllText(Path.Combine(tmp, "versione.json"), "{\"contenuti\":" + n + "}");
                if (!File.Exists(Path.Combine(tmp, "index.html"))) throw new Exception("manca index.html");
                if (Directory.Exists(dest)) Directory.Delete(dest, true);
                Directory.Move(tmp, dest);
                BeginInvoke((Action)(async () =>
                {
                    try { await web.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache); } catch { }
                    root = dest;
                    try { if (overlay != null && !overlay.IsDisposed) overlay.CambiaCartella(HOST, root); } catch { }
                    web.CoreWebView2.ClearVirtualHostNameToFolderMapping(HOST);
                    web.CoreWebView2.SetVirtualHostNameToFolderMapping(HOST, root, CoreWebView2HostResourceAccessKind.Allow);
                    busy = false;
                    Invia(new Dictionary<string, object> { { "stato", "ok" } });
                }));
            }
            catch (Exception ex)
            {
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
                busy = false;
                Invia(new Dictionary<string, object> { { "stato", "errore" }, { "msg", ex.Message } });
            }
        }
    }

    public class OverlayForm : Form
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const uint SWP_NOMOVE = 2, SWP_NOSIZE = 1, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;
        readonly WebView2 web = new WebView2();
        bool sinistra;
        string host;
        static readonly string Pref = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArcRaidersDB", "overlay-lato.txt");

        public OverlayForm()
        {
            Text = "Arc Raiders DB - Cosa cercare";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ColorTranslator.FromHtml("#17111c");
            web.Dock = DockStyle.Fill;
            web.DefaultBackgroundColor = BackColor;
            Controls.Add(web);
            try { sinistra = File.Exists(Pref) && File.ReadAllText(Pref).Trim() == "sinistra"; } catch { }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80 | 0x8; // WS_EX_TOOLWINDOW (non va in Alt+Tab) | WS_EX_TOPMOST
                return cp;
            }
        }

        public async Task Prepara(CoreWebView2Environment env, string h, string root)
        {
            host = h;
            await web.EnsureCoreWebView2Async(env);
            var cw = web.CoreWebView2;
            cw.Settings.AreDevToolsEnabled = false;
            cw.Settings.IsStatusBarEnabled = false;
            cw.Settings.AreDefaultContextMenusEnabled = false;
            cw.Settings.IsZoomControlEnabled = false;
            cw.SetVirtualHostNameToFolderMapping(host, root, CoreWebView2HostResourceAccessKind.Allow);
            cw.NewWindowRequested += (s, e) => { e.Handled = true; };
            cw.NavigationStarting += (s, e) =>
            {
                Uri u;
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out u) && u.Host != host) e.Cancel = true;
            };
            cw.WebMessageReceived += (s, e) =>
            {
                string m = null;
                try { var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(e.WebMessageAsJson); if (d != null && d.ContainsKey("ov")) m = d["ov"] as string; } catch { }
                if (m == "ovChiudi") Hide();
                else if (m == "ovLato")
                {
                    sinistra = !sinistra;
                    try { File.WriteAllText(Pref, sinistra ? "sinistra" : "destra"); } catch { }
                    Posiziona();
                }
            };
            cw.Navigate("https://" + host + "/overlay.html");
        }

        public void CambiaCartella(string h, string root)
        {
            if (web.CoreWebView2 == null) return;
            web.CoreWebView2.ClearVirtualHostNameToFolderMapping(h);
            web.CoreWebView2.SetVirtualHostNameToFolderMapping(h, root, CoreWebView2HostResourceAccessKind.Allow);
            web.CoreWebView2.Reload();
        }

        public void CambiaMappa(int d)
        {
            try { web.CoreWebView2.ExecuteScriptAsync("window.__ovMappa&&window.__ovMappa(" + d + ")"); } catch { }
        }

        Screen schermo;

        void Posiziona()
        {
            Screen scr = schermo ?? Screen.PrimaryScreen;
            Rectangle b = scr.Bounds;
            float k = DeviceDpi / 96f;
            int w = (int)Math.Min(b.Width * 0.4, 460 * k);
            int h = (int)Math.Min(b.Height - 80 * k, 1100 * k);
            int y = b.Top + (b.Height - h) / 2;
            int x = sinistra ? b.Left + (int)(12 * k) : b.Right - w - (int)(12 * k);
            Bounds = new Rectangle(x, y, w, h);
        }

        public void MostraNascondi()
        {
            if (Visible) { Hide(); return; }
            IntPtr fg = GetForegroundWindow();
            schermo = fg != IntPtr.Zero ? Screen.FromHandle(fg) : Screen.PrimaryScreen;
            Posiziona();
            Show();
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            try { web.CoreWebView2.ExecuteScriptAsync("window.__ovAggiorna&&window.__ovAggiorna()"); } catch { }
        }
    }
}
