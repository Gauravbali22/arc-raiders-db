using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ArcRaidersDB
{
    // Lettura dello schermo: SOLO una foto dello schermo (come uno screenshot) quando l'utente
    // preme la scorciatoia o il tasto nell'app. Non tocca il gioco, la sua memoria o i suoi file.
    static class Schermo
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;

        public class Risultato
        {
            public string img;      // data:image/jpeg;base64
            public int w, h;
            public bool nero;
            public string finestra, processo, errore, lingua;
            public List<Dictionary<string, object>> testo = new List<Dictionary<string, object>>();
        }

        public static Risultato Cattura(IntPtr esclusa)
        {
            var r = new Risultato();
            try
            {
                IntPtr fg = GetForegroundWindow();
                try
                {
                    var sb = new StringBuilder(256); GetWindowText(fg, sb, 256); r.finestra = sb.ToString();
                    uint pid; GetWindowThreadProcessId(fg, out pid);
                    r.processo = Process.GetProcessById((int)pid).ProcessName;
                }
                catch { }
                Screen scr = (fg != IntPtr.Zero && fg != esclusa) ? Screen.FromHandle(fg) : Screen.PrimaryScreen;
                Rectangle b = scr.Bounds;
                using (var full = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(full)) g.CopyFromScreen(b.Left, b.Top, 0, 0, b.Size, CopyPixelOperation.SourceCopy);
                    r.nero = QuasiNero(full);
                    // immagine per il riconoscimento delle icone (max 2560 px di larghezza)
                    double k = Math.Min(1.0, 2560.0 / full.Width);
                    int W = (int)Math.Round(full.Width * k), H = (int)Math.Round(full.Height * k);
                    using (var small = new Bitmap(W, H, PixelFormat.Format24bppRgb))
                    {
                        using (var g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(full, 0, 0, W, H); }
                        r.w = W; r.h = H;
                        r.img = "data:image/jpeg;base64," + Convert.ToBase64String(Jpeg(small, 90));
                    }
                    if (!r.nero)
                    {
                        try { Ocr(full, r); } catch (Exception ex) { r.lingua = "errore: " + ex.Message; }
                    }
                }
            }
            catch (Exception ex) { r.errore = ex.Message; }
            return r;
        }

        static bool QuasiNero(Bitmap bmp)
        {
            int chiari = 0, tot = 0;
            for (int y = 0; y < bmp.Height; y += Math.Max(1, bmp.Height / 60))
                for (int x = 0; x < bmp.Width; x += Math.Max(1, bmp.Width / 80))
                {
                    var c = bmp.GetPixel(x, y); tot++;
                    if (c.R + c.G + c.B > 40) chiari++;
                }
            return tot > 0 && chiari < tot * 0.02;
        }

        static byte[] Jpeg(Bitmap bmp, long q)
        {
            var enc = ImageCodecInfo.GetImageEncoders().First(e => e.FormatID == ImageFormat.Jpeg.Guid);
            var p = new EncoderParameters(1); p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q);
            using (var ms = new MemoryStream()) { bmp.Save(ms, enc, p); return ms.ToArray(); }
        }

        // Riconoscimento del testo integrato in Windows 10/11 (Windows.Media.Ocr), in italiano se installato.
        static void Ocr(Bitmap full, Risultato r)
        {
            Windows.Media.Ocr.OcrEngine eng = null;
            foreach (var tag in new[] { "it-IT", "it" })
            {
                var lang = new Windows.Globalization.Language(tag);
                if (Windows.Media.Ocr.OcrEngine.IsLanguageSupported(lang)) { eng = Windows.Media.Ocr.OcrEngine.TryCreateFromLanguage(lang); break; }
            }
            if (eng == null) eng = Windows.Media.Ocr.OcrEngine.TryCreateFromUserProfileLanguages();
            if (eng == null) { r.lingua = "nessuna"; return; }
            r.lingua = eng.RecognizerLanguage.LanguageTag;
            int max = (int)Windows.Media.Ocr.OcrEngine.MaxImageDimension;
            double k = Math.Min(1.0, (double)max / Math.Max(full.Width, full.Height));
            int W = (int)(full.Width * k), H = (int)(full.Height * k);
            byte[] png;
            using (var bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(bmp)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(full, 0, 0, W, H); }
                using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); png = ms.ToArray(); }
            }
            var res = Task.Run(async () =>
            {
                using (var stream = new Windows.Storage.Streams.InMemoryRandomAccessStream())
                {
                    using (var wr = new Windows.Storage.Streams.DataWriter(stream.GetOutputStreamAt(0)))
                    {
                        wr.WriteBytes(png);
                        await wr.StoreAsync();
                        await wr.FlushAsync();
                        wr.DetachStream();
                    }
                    stream.Seek(0);
                    var dec = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
                    var sbmp = await dec.GetSoftwareBitmapAsync(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied);
                    return await eng.RecognizeAsync(sbmp);
                }
            }).GetAwaiter().GetResult();
            foreach (var line in res.Lines)
            {
                double x0 = double.MaxValue, y0 = double.MaxValue, x1 = 0, y1 = 0;
                foreach (var w in line.Words)
                {
                    var rc = w.BoundingRect;
                    x0 = Math.Min(x0, rc.X); y0 = Math.Min(y0, rc.Y); x1 = Math.Max(x1, rc.X + rc.Width); y1 = Math.Max(y1, rc.Y + rc.Height);
                }
                if (x1 <= 0) continue;
                // coordinate da 0 a 1 rispetto allo schermo
                r.testo.Add(new Dictionary<string, object> {
                    { "t", line.Text },
                    { "x", Math.Round(x0 / W, 4) }, { "y", Math.Round(y0 / H, 4) },
                    { "w", Math.Round((x1 - x0) / W, 4) }, { "h", Math.Round((y1 - y0) / H, 4) } });
            }
        }

        public static void Suono(string tipo)
        {
            try
            {
                if (tipo == "ok") SystemSounds.Asterisk.Play();
                else if (tipo == "no") SystemSounds.Hand.Play();
                else SystemSounds.Beep.Play();
            }
            catch { }
        }
    }
}
