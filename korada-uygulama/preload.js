// What the game may know of the program round it, and the one thing it may ask of it (see korada/js/core/host.js).
const { contextBridge, ipcRenderer } = require('electron');
const version = (process.argv.find((a) => a.startsWith('--korada-surum=')) || '').split('=')[1] || '';
contextBridge.exposeInMainWorld('KORADA_APP', { version, kind: process.platform === 'win32' ? 'windows' : 'linux', quit: () => ipcRenderer.send('cik') });
