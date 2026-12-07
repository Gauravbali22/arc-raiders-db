const { app, BrowserWindow, protocol, net, shell, Menu, ipcMain } = require('electron');
const path = require('path');
const fs = require('fs');
const { pathToFileURL } = require('url');

const APP_VERSION = 1; // aumentare quando cambia l'app (non i dati)

protocol.registerSchemesAsPrivileged([
  { scheme: 'app', privileges: { standard: true, secure: true, supportFetchAPI: true, corsEnabled: true, stream: true } }
]);

if (!app.requestSingleInstanceLock()) { app.quit(); }

const BUNDLED = path.join(__dirname, 'www');
const DATA = () => path.join(app.getPath('userData'), 'contenuti');
const readVer = (dir) => { try { return JSON.parse(fs.readFileSync(path.join(dir, 'versione.json'), 'utf8')).contenuti || 0; } catch (e) { return 0; } };
function activeRoot() {
  const d = DATA();
  return (readVer(d) > readVer(BUNDLED) && fs.existsSync(path.join(d, 'index.html'))) ? d : BUNDLED;
}

let win;
function create() {
  win = new BrowserWindow({
    width: 1400, height: 900, minWidth: 360, minHeight: 500,
    backgroundColor: '#ebe8e1', title: 'Arc Raiders DB', autoHideMenuBar: true,
    icon: path.join(__dirname, 'icon.png'),
    webPreferences: { contextIsolation: true, sandbox: true, spellcheck: false, preload: path.join(__dirname, 'preload.js') }
  });
  win.maximize();
  win.loadURL('app://arc/index.html');
  win.webContents.setWindowOpenHandler(({ url }) => { if (/^https?:/.test(url)) shell.openExternal(url); return { action: 'deny' }; });
  win.webContents.on('will-navigate', (e, url) => { if (!url.startsWith('app://')) { e.preventDefault(); if (/^https?:/.test(url)) shell.openExternal(url); } });
  win.webContents.on('before-input-event', (e, i) => { if (i.type === 'keyDown' && (i.key === 'F5' || (i.control && i.key.toLowerCase() === 'r'))) { win.webContents.reload(); e.preventDefault(); } });
  win.on('app-command', (e, cmd) => { const h = win.webContents.navigationHistory; if (cmd === 'browser-backward' && h.canGoBack()) h.goBack(); });
}

app.on('second-instance', () => { if (win) { if (win.isMinimized()) win.restore(); win.focus(); } });

const send = (m) => { if (win && !win.isDestroyed()) win.webContents.executeJavaScript('window.__arcUpd&&window.__arcUpd(' + JSON.stringify(m) + ')').catch(() => {}); };

ipcMain.handle('arc-info', () => JSON.stringify({ app: APP_VERSION, contenuti: readVer(activeRoot()), os: 'windows' }));
ipcMain.handle('arc-apri', (_e, url) => { if (/^https:\/\//.test(url)) shell.openExternal(url); });
ipcMain.handle('arc-update', async (_e, base, filesJson, ver) => {
  const tmp = DATA() + '-nuovo';
  try {
    const files = JSON.parse(filesJson);
    if (!/^https:\/\/raw\.githubusercontent\.com\//.test(base)) throw new Error('indirizzo non valido');
    fs.rmSync(tmp, { recursive: true, force: true });
    let fatto = 0;
    for (const f of files) {
      if (typeof f !== 'string' || f.includes('..') || f.startsWith('/')) throw new Error('file non valido');
      const r = await net.fetch(base + f.split('/').map(encodeURIComponent).join('/') + '?v=' + ver, { cache: 'no-store' });
      if (!r.ok) throw new Error(f + ' ' + r.status);
      const buf = Buffer.from(await r.arrayBuffer());
      const out = path.join(tmp, f);
      fs.mkdirSync(path.dirname(out), { recursive: true });
      fs.writeFileSync(out, buf);
      send({ stato: 'progress', fatto: ++fatto, totale: files.length });
    }
    fs.writeFileSync(path.join(tmp, 'versione.json'), JSON.stringify({ contenuti: Number(ver) }));
    if (!fs.existsSync(path.join(tmp, 'index.html'))) throw new Error('manca index.html');
    fs.rmSync(DATA(), { recursive: true, force: true });
    fs.renameSync(tmp, DATA());
    send({ stato: 'ok' });
  } catch (e) {
    fs.rmSync(tmp, { recursive: true, force: true });
    send({ stato: 'errore', msg: String(e.message || e) });
  }
});

app.whenReady().then(() => {
  Menu.setApplicationMenu(null);
  protocol.handle('app', (req) => {
    const root = activeRoot();
    let p = decodeURIComponent(new URL(req.url).pathname);
    if (p === '/' || p === '') p = '/index.html';
    const full = path.normalize(path.join(root, p));
    if (!full.startsWith(root)) return new Response('no', { status: 403 });
    return net.fetch(pathToFileURL(full).toString());
  });
  create();
});
app.on('window-all-closed', () => app.quit());
