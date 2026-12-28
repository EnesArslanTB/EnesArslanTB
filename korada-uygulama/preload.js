// What the game may know of the program round it, the one thing it may ask of it, and how far its start has got (see korada/js/core/host.js).
const { contextBridge, ipcRenderer } = require('electron');
const version = (process.argv.find((a) => a.startsWith('--korada-surum=')) || '').split('=')[1] || '';
contextBridge.exposeInMainWorld('KORADA_APP', { version, kind: process.platform === 'win32' ? 'windows' : 'linux', quit: () => ipcRenderer.send('cik'), tell: (k, t) => ipcRenderer.send('haber', String(k).slice(0, 12), String(t ?? '').slice(0, 400)) });
