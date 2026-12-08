package it.gaurav.arcraiders;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.view.Window;
import android.webkit.JavascriptInterface;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.net.URLEncoder;
import java.util.HashMap;
import java.util.Map;
import org.json.JSONArray;
import org.json.JSONObject;

public class MainActivity extends Activity {
    static final String HOST = "appassets.androidplatform.net";
    static final int APP_VERSION = 3; // aumentare quando cambia l'app (non i dati)
    WebView web;

    File dataDir() { return new File(getFilesDir(), "contenuti"); }

    static String readAll(InputStream in) throws Exception {
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        byte[] b = new byte[8192]; int n;
        while ((n = in.read(b)) > 0) o.write(b, 0, n);
        in.close();
        return o.toString("UTF-8");
    }

    int bundledVer() {
        try { return new JSONObject(readAll(getAssets().open("www/versione.json"))).optInt("contenuti", 0); } catch (Exception e) { return 0; }
    }
    int storedVer() {
        try { return new JSONObject(readAll(new FileInputStream(new File(dataDir(), "versione.json")))).optInt("contenuti", 0); } catch (Exception e) { return 0; }
    }
    boolean useStored() {
        return storedVer() > bundledVer() && new File(dataDir(), "index.html").exists();
    }

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        Window w = getWindow();
        w.setStatusBarColor(Color.parseColor("#17111c"));
        w.setNavigationBarColor(Color.parseColor("#17111c"));
        web = new WebView(this);
        web.setBackgroundColor(Color.parseColor("#17111c"));
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setDatabaseEnabled(true);
        s.setAllowFileAccess(false);
        s.setTextZoom(100);
        web.addJavascriptInterface(new Bridge(), "ArcApp");
        web.setWebViewClient(new WebViewClient() {
            @Override
            public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
                Uri u = r.getUrl();
                if (!HOST.equals(u.getHost())) return null;
                String p = u.getPath();
                if (p == null || p.equals("/") || p.isEmpty()) p = "/index.html";
                Map<String, String> h = new HashMap<String, String>();
                h.put("Access-Control-Allow-Origin", "*");
                h.put("Cache-Control", "no-cache");
                try {
                    InputStream in;
                    if (p.contains("..")) throw new Exception("bad");
                    File f = new File(dataDir(), p.substring(1));
                    if (useStored() && f.exists()) in = new FileInputStream(f);
                    else in = getAssets().open("www" + p);
                    String m = mime(p);
                    return new WebResourceResponse(m, (m.startsWith("text") || p.endsWith(".json") || p.endsWith(".js")) ? "utf-8" : null, 200, "OK", h, in);
                } catch (Exception e) {
                    return new WebResourceResponse("text/plain", "utf-8", 404, "Not Found", h, null);
                }
            }
            @Override
            public boolean shouldOverrideUrlLoading(WebView v, String url) {
                Uri u = Uri.parse(url);
                if (HOST.equals(u.getHost())) return false;
                openExternal(url);
                return true;
            }
        });
        setContentView(web);
        if (b != null) web.restoreState(b);
        else web.loadUrl("https://" + HOST + "/index.html");
    }

    void chiediPermessoNotifiche() {
        if (android.os.Build.VERSION.SDK_INT >= 33 && checkSelfPermission("android.permission.POST_NOTIFICATIONS") != android.content.pm.PackageManager.PERMISSION_GRANTED) {
            runOnUiThread(new Runnable() { public void run() {
                requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"}, 7);
            }});
        }
    }

    void openExternal(String url) {
        try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url))); } catch (Exception e) {}
    }

    void send(final String json) {
        runOnUiThread(new Runnable() { public void run() {
            web.evaluateJavascript("window.__arcUpd&&window.__arcUpd(" + JSONObject.quote(json) + ")", null);
        }});
    }

    static void deleteTree(File f) {
        if (f.isDirectory()) { File[] l = f.listFiles(); if (l != null) for (File c : l) deleteTree(c); }
        f.delete();
    }

    class Bridge {
        @JavascriptInterface
        public String info() {
            try {
                JSONObject o = new JSONObject();
                o.put("app", APP_VERSION);
                o.put("contenuti", useStored() ? storedVer() : bundledVer());
                o.put("os", "android");
                return o.toString();
            } catch (Exception e) { return "{}"; }
        }
        @JavascriptInterface
        public String httpGet(String url, String headersJson) {
            try {
                if (url == null || !url.startsWith("https://")) throw new Exception("solo https");
                HttpURLConnection c = (HttpURLConnection) new URL(url).openConnection();
                c.setConnectTimeout(15000); c.setReadTimeout(20000); c.setUseCaches(false);
                c.setRequestProperty("User-Agent", "ArcRaidersDB");
                if (headersJson != null && headersJson.length() > 0) {
                    JSONObject h = new JSONObject(headersJson);
                    java.util.Iterator<String> it = h.keys();
                    while (it.hasNext()) { String k = it.next(); c.setRequestProperty(k, h.optString(k)); }
                }
                int code = c.getResponseCode();
                InputStream in = code >= 400 ? c.getErrorStream() : c.getInputStream();
                String body = in == null ? "" : readAll(in);
                c.disconnect();
                return new JSONObject().put("status", code).put("body", body).toString();
            } catch (Exception e) {
                try { return new JSONObject().put("status", 0).put("body", "").put("error", String.valueOf(e.getMessage())).toString(); } catch (Exception x) { return "{\"status\":0}"; }
            }
        }
        @JavascriptInterface
        public String scheduleNotifications(String json) {
            try {
                chiediPermessoNotifiche();
                Avvisi.programma(getApplicationContext(), json);
                return "ok";
            } catch (Exception e) { return "errore: " + e.getMessage(); }
        }
        @JavascriptInterface
        public String notify(String title, String body) {
            chiediPermessoNotifiche();
            Avvisi.mostra(getApplicationContext(), (int) (System.currentTimeMillis() % 100000) + 5000, title, body);
            return "ok";
        }
        @JavascriptInterface
        public void apri(String url) { if (url != null && url.startsWith("https://")) openExternal(url); }
        @JavascriptInterface
        public void update(final String base, final String filesJson, final String ver) {
            new Thread(new Runnable() { public void run() {
                File tmp = new File(getFilesDir(), "contenuti-nuovo");
                try {
                    if (!base.startsWith("https://raw.githubusercontent.com/")) throw new Exception("indirizzo non valido");
                    deleteTree(tmp);
                    JSONArray files = new JSONArray(filesJson);
                    for (int i = 0; i < files.length(); i++) {
                        String f = files.getString(i);
                        if (f.contains("..") || f.startsWith("/")) throw new Exception("file non valido");
                        StringBuilder enc = new StringBuilder();
                        for (String part : f.split("/")) { if (enc.length() > 0) enc.append('/'); enc.append(URLEncoder.encode(part, "UTF-8").replace("+", "%20")); }
                        HttpURLConnection c = (HttpURLConnection) new URL(base + enc + "?v=" + ver).openConnection();
                        c.setConnectTimeout(20000); c.setReadTimeout(60000); c.setUseCaches(false);
                        if (c.getResponseCode() != 200) throw new Exception(f + " " + c.getResponseCode());
                        File out = new File(tmp, f);
                        out.getParentFile().mkdirs();
                        InputStream in = c.getInputStream();
                        OutputStream os = new FileOutputStream(out);
                        byte[] buf = new byte[16384]; int n;
                        while ((n = in.read(buf)) > 0) os.write(buf, 0, n);
                        os.close(); in.close(); c.disconnect();
                        send("{\"stato\":\"progress\",\"fatto\":" + (i + 1) + ",\"totale\":" + files.length() + "}");
                    }
                    FileOutputStream vf = new FileOutputStream(new File(tmp, "versione.json"));
                    vf.write(("{\"contenuti\":" + Integer.parseInt(ver) + "}").getBytes("UTF-8")); vf.close();
                    if (!new File(tmp, "index.html").exists()) throw new Exception("manca index.html");
                    deleteTree(dataDir());
                    if (!tmp.renameTo(dataDir())) throw new Exception("salvataggio non riuscito");
                    send("{\"stato\":\"ok\"}");
                } catch (Exception e) {
                    deleteTree(tmp);
                    try { send(new JSONObject().put("stato", "errore").put("msg", String.valueOf(e.getMessage())).toString()); } catch (Exception x) {}
                }
            }}).start();
        }
    }

    static String mime(String p) {
        if (p.endsWith(".html")) return "text/html";
        if (p.endsWith(".json")) return "application/json";
        if (p.endsWith(".css")) return "text/css";
        if (p.endsWith(".js")) return "application/javascript";
        if (p.endsWith(".jpg") || p.endsWith(".jpeg")) return "image/jpeg";
        if (p.endsWith(".png")) return "image/png";
        if (p.endsWith(".webp")) return "image/webp";
        if (p.endsWith(".woff2")) return "font/woff2";
        if (p.endsWith(".svg")) return "image/svg+xml";
        return "application/octet-stream";
    }

    @Override
    protected void onSaveInstanceState(Bundle o) { super.onSaveInstanceState(o); web.saveState(o); }

    @Override
    public void onBackPressed() {
        if (web.canGoBack()) web.goBack(); else super.onBackPressed();
    }
}
