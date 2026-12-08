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
        static void Main()
        {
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

    public class MainForm : Form
    {
        const int APP_VERSION = 3; // aumentare quando cambia l'app (non i dati)
        const string HOST = "arcraiders.example";
        static readonly string AppDir = AppDomain.CurrentDomain.BaseDirectory;
        static readonly string Bundled = Path.Combine(AppDir, "www");
        static readonly string DataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArcRaidersDB");
        readonly WebView2 web = new WebView2();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        string root;
        bool busy, tastoOk, catturando;
        const string TASTO = "Ctrl+Alt+P";

        const string BridgeJs = @"(function(){if(!window.chrome||!window.chrome.webview)return;var n=0,p={};
window.chrome.webview.addEventListener('message',function(e){var d=e.data;if(d&&d.__arc&&p[d.id]){p[d.id](d.r);delete p[d.id];}});
function c(m,a){return new Promise(function(res){var id=++n;p[id]=res;window.chrome.webview.postMessage({__arc:1,id:id,m:m,a:a||[]});});}
window.ArcApp={info:function(){return c('info');},update:function(b,f,v){return c('update',[b,f,v]);},apri:function(u){return c('apri',[u]);},httpGet:function(u,h){return c('httpGet',[u,h||'{}']);},cattura:function(s){return c('cattura',[s||0]);},suono:function(t){return c('suono',[t||'']);}};})();";

        public MainForm()
        {
            Text = "Arc Raiders DB";
            try { Icon = new Icon(typeof(MainForm).Assembly.GetManifestResourceStream("ArcRaidersDB.icon.ico")); } catch { }
            BackColor = ColorTranslator.FromHtml("#ebe8e1");
            MinimumSize = new Size(380, 500);
            Size = new Size(1400, 900);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            web.Dock = DockStyle.Fill;
            web.DefaultBackgroundColor = BackColor;
            Controls.Add(web);
            Load += async (s, e) => await Avvia();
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
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(DataRoot, "WebView2"));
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
                Rispondi(id, json.Serialize(new Dictionary<string, object> { { "app", APP_VERSION }, { "contenuti", ReadVer(root) }, { "os", "windows" }, { "schermo", 1 }, { "tasto", tastoOk ? TASTO : "" } }));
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
            else if (m == "cattura")
            {
                int sec = 0; try { sec = a != null && a.Count > 0 ? Convert.ToInt32(a[0]) : 0; } catch { }
                Rispondi(id, null);
                AvviaCattura(Math.Max(0, Math.Min(15, sec)));
            }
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
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            try { Schermo.UnregisterHotKey(Handle, 1); } catch { }
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message msg)
        {
            if (msg.Msg == Schermo.WM_HOTKEY && msg.WParam.ToInt32() == 1) { AvviaCattura(0); return; }
            base.WndProc(ref msg);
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
                BeginInvoke((Action)(() =>
                {
                    root = dest;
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
}
