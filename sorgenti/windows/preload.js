const { contextBridge, ipcRenderer } = require('electron');
contextBridge.exposeInMainWorld('ArcApp', {
  info: () => ipcRenderer.invoke('arc-info'),
  update: (base, files, ver) => ipcRenderer.invoke('arc-update', base, files, ver),
  apri: (url) => ipcRenderer.invoke('arc-apri', url)
});
