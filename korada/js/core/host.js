// What the game knows of the program round it. The app (korada-uygulama) offers KORADA_APP with quit(). When the Unity project starts the game, the page keeps a line open to it, so that closing one of the two closes the other.
const on = new URLSearchParams(location.search).has('pencere');
export const lang = 'tr'; // the language of these files; the English edition is made from them
export const host = window.KORADA_APP ? { quit() { window.KORADA_APP.quit(); } } : on ? { quit() { fetch('/__cik', { method: 'POST' }).catch(() => close()); } } : null;
if (on) new EventSource('/__bag').addEventListener('kapan', () => { close(); setTimeout(() => location.replace('about:blank'), 600); }); // a tab that was not allowed to close goes blank, leaving the page saves the game
