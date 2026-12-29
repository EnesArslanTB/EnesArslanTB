// The journal: small tasks that teach the island, then the story of the lighthouse. Each task counts one kind of event.
import { ITEMS } from './items.js';

export const PLACES = { wreck: 'Shipwreck', lighthouse: 'Lighthouse Islet', village: 'Silent Harbor', salt: 'Salt Works', observatory: 'Observatory', geo: 'Steam Plant', mine: 'Basalt Quarry', airship: 'Fallen Airship', camp1: 'Creek Camp', camp2: 'Hillside Camp', camp3: 'Rift Camp', chapel: 'Ruined Chapel', radio: 'Radio Station', spring: 'Sulfur Spring', cove: 'North Cape', crater: 'Ember Crater', kervan: 'Trading Camp', marti: 'Gull Rock' };
const got = (id) => ({ got: (e) => (e.id === id ? e.n : 0) }), made = (id) => ({ made: (x) => +(x === id) }), placed = (id) => ({ placed: (D) => +(D.id === id) });
// k: id, t: title, d: how to do it, p: the same on a phone, which has buttons instead of keys, n: how many, on: {event: fn → progress}
export const how = (x, pad) => (pad && x.p) || x.d;
export const CHAPTERS = [
  { t: 'Washed ashore', d: 'Your ship sank and the waves threw you onto the black beach. First you have to make it through the night.', q: [
    { k: 'ara', t: 'Search the crates on the beach', d: 'Look at a crate and press F. The compass at the top of the screen points to the nearest one.', p: 'Look at a crate and press the hand button. The compass at the top of the screen points to the nearest one.', n: 2, on: { searched: () => 1 } },
    { k: 'arac', t: 'Search the vehicles on the old road', d: 'The old road runs around the whole island. Look into the trunks, cabs and beds of abandoned vehicles with F. The compass points to the nearest one.', p: 'The old road runs around the whole island. Look into the trunks, cabs and beds of abandoned vehicles with the hand button. The compass points to the nearest one.', n: 2, on: { searched: (C) => +!!C?.car } },
    { k: 'odun', t: 'Gather wood', d: 'Hit a tree, a log or driftwood on the beach with your shovel. Keep hitting the same notch for more wood.', n: 120, on: got('odun') },
    { k: 'lif', t: 'Gather fiber plants', d: 'Look at the tall, light green plant and press F.', p: 'Look at the tall, light green plant and press the hand button.', n: 30, on: got('lif') },
    { k: 'tas', t: 'Break some stone', d: 'Hit the rocks on the ground with your shovel.', n: 80, on: got('tas') },
    { k: 'balta', t: 'Make a stone axe', d: 'Open the inventory with E and click Stone axe under quick crafting on the right.', p: 'Open the bag and tap Stone axe under quick crafting on the right.', n: 1, on: made('balta_tas') },
    { k: 'kazma', t: 'Make a stone pick', d: 'A pick breaks rock twice as fast as a shovel.', n: 1, on: made('kazma_tas') },
    { k: 'ates', t: 'Light a campfire', d: 'Craft the campfire in the inventory. Press its number on the belt and left click to put it down. Open it with F, put in wood, light it with T.', p: 'Craft the campfire in the bag. Tap it on the belt and put it down with the hit button. Open it with the hand button, put in wood, light it with the second button.', n: 1, on: { lit: (D) => +(D.id === 'ates') } },
    { k: 'pisir', t: 'Cook food on the fire', d: 'Put a wild root, a fish or raw meat on the fire. Tall grass sometimes gives wild roots.', n: 1, on: { cooked: (x) => +!!ITEMS[x].eat } } ] },
  { t: 'Four walls', d: 'Wolves and Ashmen roam at night. Build yourself a base.', q: [
    { k: 'plan', t: 'Make a Builder', d: 'Craft it in the inventory and press its number on the belt to take it in hand. Right click opens the menu of parts, left click places, R turns.', p: 'Craft it in the bag and tap it on the belt to take it in hand. The aim button opens the menu of parts, the hit button places, the reload button turns.', n: 1, on: made('plan') },
    { k: 'temel', t: 'Lay a floor', d: 'Square and triangle floors snap to each other at the edges.', n: 1, on: { built: (p) => +(p.type === 'temel' || p.type === 'ucgen') } },
    { k: 'duvar', t: 'Put up walls', d: 'Don\'t forget a door on one side.', n: 4, on: { built: (p) => +(p.type === 'duvar' || p.type === 'kapi' || p.type === 'kapig' || p.type === 'pencere') } },
    { k: 'tavan', t: 'Add a ceiling and a door', d: 'Here a ceiling or roof keeps out wolves, not rain.', n: 2, on: { built: (p) => +(p.type === 'tavan' || p.type === 'tavanu' || p.type === 'cati' || p.type === 'kapik' || p.type === 'kapic') } },
    { k: 'cekic', t: 'Upgrade a part with the Mender', d: 'Make the Mender from stone and iron, look at a wall and right click. Iron comes from the wrecked vehicles on the road.', p: 'Make the Mender from stone and iron, look at a wall and press the aim button. Iron comes from the wrecked vehicles on the road.', n: 1, on: { upgraded: () => 1 } },
    { k: 'uyku', t: 'Lay out a bedroll', d: 'You wake up here if you die. You can also sleep through the night.', n: 1, on: { placed: (D) => +(D.id === 'uyku' || D.id === 'yatak') } },
    { k: 'takas', opt: true, t: 'Visit the Trading Camp and make a trade', d: 'Travelers live behind the flagged gate by the road on the south coast. No weapons are drawn there, you trade materials for goods.', n: 1, on: { traded: () => 1 } },
    { k: 'deniz', opt: true, t: 'Row to Gull Rock', d: 'South of the island a rock stands in the open sea. Look at a rowboat on the shore, push it into the water with F, get in and row with W.', p: 'South of the island a rock stands in the open sea. Look at a rowboat on the shore, push it into the water with the hand button, get in and row with the stick.', n: 1, on: { found: (z) => +(z === 'marti') } },
    { k: 'yilki', opt: true, t: 'Tame a wild horse', d: 'Horses graze on the flats in the south and don\'t run from you. Give one roots, mushrooms or bilberries with F. Three or four bites win it over.', p: 'Horses graze on the flats in the south and don\'t run from you. Give one roots, mushrooms or bilberries with the hand button. Three or four bites win it over.', n: 1, on: { tamed: () => 1 } },
    { k: 'ocak', t: 'Build and light an Ember Hearth', d: 'It stands on a foundation. While it has fuel, your base does not decay.', n: 1, on: { lit: (D) => +(D.id === 'ocak') } } ] },
  { t: 'Iron and smoke', d: 'Stone tools won\'t get you across this island. Find what the old expedition left behind.', q: [
    { k: 'tezgah', t: 'Build a workbench', d: 'Standing near it opens new recipes.', n: 1, on: placed('tezgah1') },
    { k: 'firin', t: 'Smelt iron in a smelter', d: 'Reddish-brown rocks give ore, put it into the smelter with fuel.', n: 40, on: { cooked: (x) => +(x === 'demir') } },
    { k: 'alet', t: 'Make an iron axe or an iron pick', d: 'Iron tools work twice as fast.', n: 1, on: { made: (x) => +(x === 'balta' || x === 'kazma') } },
    { k: 'yer', t: 'Discover three ruins', d: 'Follow the distant buildings on the compass. Open the map with Tab.', p: 'Follow the distant buildings on the compass. The map button shows the whole island.', n: 3, on: { found: () => 1 } },
    { k: 'us', opt: true, t: 'Capture an Ashmen base', d: 'The buildings with flags. The chief walking around outside has the key to the doors. Defeat the guards, put out their hearth and the base is yours.', n: 1, on: { claimed: () => 1 } },
    { k: 'kamyon', opt: true, t: 'Repair a broken truck', d: 'Some trucks by the road have a toolbox beside them. Iron, gears, pipe and grease get them running again, and the tank takes kerosene.', n: 1, on: { fixed: () => 1 } },
    { k: 'kanat', opt: true, t: 'Get the expedition\'s autogyro into the air', d: 'One stands at the Salt Works, one on Heather Flats, each beside a striped windsock. Repair it with steel, gears, rope, cloth and grease. Speed up on flat ground, then lift off with Space.', p: 'One stands at the Salt Works, one on Heather Flats, each beside a striped windsock. Repair it with steel, gears, rope, cloth and grease. Speed up on flat ground, then lift off with the up arrow button.', n: 1, on: { flew: () => 1 } },
    { k: 'sokum', opt: true, t: 'Break something down in a breaker machine', d: 'There is one in the village, the mine, the radio station and the steam plant. It turns spare tools and weapons into iron and parts, and its noise draws attention.', n: 1, on: { scrapped: () => 1 } },
    { k: 'sayfa', t: 'Find an explorer\'s page', d: 'On tables and in crates among the ruins. Pages unlock master recipes.', n: 2, on: got('sayfa') },
    { k: 'kor', t: 'Gather ember stones during the Mountain\'s Breath', d: 'When the mountain growls, ember stones fall from the sky. Break them with a pick before they go cold.', n: 3, on: got('kor') },
    { k: 'demirci', t: 'Build a smith\'s bench', d: 'Rifles, armor and steel are made here.', n: 1, on: placed('tezgah2') } ] },
  { t: 'The dark lighthouse', d: 'If the lighthouse burns, passing ships will see the island.', q: [
    { k: 'fener', t: 'Climb the lighthouse and look at the mechanism', d: 'Lighthouse Islet lies off the southwest coast. The stairs go up inside.', n: 1, on: { lampseen: () => 1 }, at: 'lighthouse' },
    { k: 'mercek', t: 'Take the lighthouse lens from the observatory', d: 'The domed building in the northeast. Ashmen stand guard.', n: 1, on: { part: (x) => +(x === 'mercek') }, at: 'observatory' },
    { k: 'bobin', t: 'Take the coil from the Steam Plant', d: 'The guards at the plant are armored and armed.', n: 1, on: { part: (x) => +(x === 'bobin') }, at: 'geo' },
    { k: 'kulgemi', opt: true, t: 'Bring down the Ash Ship', d: 'Every two or three days the Ashmen\'s flying ship circles the island. It hunts you if you hold a weapon. Shoot the engines on its sides or drop bombs on it from an autogyro, and the crates in the wreck are yours.', n: 1, on: { shipdown: () => 1 } },
    { k: 'cekirdek', t: 'Take the ember core from the crater floor', d: 'The crater is full of poison gas, don\'t go down without a gas mask.', n: 1, on: { part: (x) => +(x === 'cekirdek') }, at: 'crater' },
    { k: 'tak', t: 'Fit the three parts into the lighthouse', d: 'With the parts in your bag, press F at the lamp mechanism.', p: 'With the parts in your bag, look at the lamp mechanism and press the hand button.', n: 3, on: { lampset: () => 1 }, at: 'lighthouse' },
    { k: 'yak', t: 'Light the lamp in the evening and protect the generator', d: 'Every Ashman who sees the light will come. Have ammo and bandages ready.', n: 1, on: { lamplit: () => 1 }, at: 'lighthouse' } ] },
];
export const word = (e, x) => (e === 'built' ? x.type : e === 'placed' || e === 'lit' ? x.id : e === 'searched' ? (x?.car ? 'arac' : '') : typeof x === 'string' ? x : ''); // an event as one word, to tell another game of it
export const thing = (e, w) => (e === 'built' ? { type: w } : e === 'placed' || e === 'lit' ? { id: w } : e === 'searched' ? { car: w === 'arac' } : w); // and back, as much of it as the tasks look at
export class Quests {
  constructor(G) { this.G = G; this.p = {}; const E = new Set(); for (const c of CHAPTERS) for (const q of c.q) for (const e in q.on) E.add(e); for (const e of E) G.on(e, (...a) => this.feed(e, a)); this.ch = 0; }
  done(q) { return (this.p[q.k] || 0) >= q.n; }
  chapterDone(i) { return CHAPTERS[i].q.every((q) => q.opt || this.done(q)); } // side tasks never hold the story up
  get chapter() { for (let i = 0; i < CHAPTERS.length; i++) if (!this.chapterDone(i)) return i; return CHAPTERS.length; }
  feed(e, a) {
    const G = this.G; for (let c = 0; c < CHAPTERS.length; c++) for (const q of CHAPTERS[c].q) { const f = q.on[e]; if (!f || this.done(q)) continue; const k = f(...a) || 0; if (!k) continue; const was = this.chapterDone(c); this.p[q.k] = Math.min(q.n, (this.p[q.k] || 0) + k); if (this.done(q)) { G.emit('task', q); if (c <= this.ch) { G.ui.toast(q.t, 'task'); G.audio.play('gorev', null, 0.5); } if (!was && this.chapterDone(c) && c === this.ch) { this.ch = this.chapter; const n = CHAPTERS[this.ch]; if (n) G.later(2.6, () => G.ui.title(n.t, n.d)); } } G.ui.questDirty = true; }
  }
  current(n = 2) { const c = CHAPTERS[this.ch = this.chapter]; if (!c) return []; return c.q.filter((q) => !this.done(q)).sort((a, b) => !!a.opt - !!b.opt).slice(0, n); }
  near(car) { // the closest place that has not been searched yet
    const G = this.G, p = G.player.pos; let b = null, bd = 1e9; for (const C of G.sites.crates) { if (!!C.car !== car || C.box || C.lock || (C.site !== 'yol' && C.site !== 'spawn')) continue; const d = (C.x - p[0]) ** 2 + (C.z - p[2]) ** 2; if (d < bd) { bd = d; b = C; } } return b;
  }
  goals() { const o = [], P = this.G.isl.pos; if (this.chapter === 0) for (const [k, car, t] of [['ara', false, 'Crate'], ['arac', true, 'Abandoned vehicle']]) if (!this.done(CHAPTERS[0].q.find((q) => q.k === k))) { const C = this.near(car); if (C) o.push({ x: C.x, z: C.z, t }); } if (this.chapter < 3 && !this.p.fener) return o; for (const q of CHAPTERS[3].q) if (q.at && !this.done(q)) { if (q.k === 'tak' && !(this.done(CHAPTERS[3].q[1]) || this.done(CHAPTERS[3].q[2]) || this.done(CHAPTERS[3].q[3]))) continue; if (q.k === 'yak' && !this.p.tak) continue; const p = q.at === 'crater' ? [-70, 0, -300] : P[q.at]; if (!o.some((g) => g.x === p[0])) o.push({ x: p[0], z: p[2], t: PLACES[q.at] }); if (q.k === 'fener') break; } return o; }
  save() { return this.p; } load(p) { this.p = { ...(p || {}) }; this.ch = this.chapter; }
}
