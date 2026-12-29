// the bow both ways, and putting the arrow back
const P = K.player, out = {}; K.noWild = true; K.inv.load({}); K.inv.give('yay', 1); K.inv.give('ok', 20); await tap('Digit1'); await tick(1.2); const n = () => K.inv.count('ok'), C = K.combat; const step = async (l, r, s) => { BTN(0, l && !K.input.b[0] ? true : l); K.input.b[2] = r; K.input.b[0] = l; await tick(s); };
const press = (i) => { K.input.b[i] = true; K.input.hit.add('M' + i); }, lift = (i) => { K.input.b[i] = false; };
let a = n(); press(0); await tick(1); const d1 = C.draw; lift(0); await tick(0.2); out.left = [d1, a - n()]; await tick(1.2);
a = n(); press(2); await tick(1); const d2 = C.draw; press(0); await tick(0.1); lift(0); await tick(0.1); out.right = [d2, a - n()]; await tick(0.3); lift(2); await tick(1.5); out.back = [C.draw, a - n()];
a = n(); press(2); await tick(1); lift(2); await tick(0.3); out.cancelRight = [C.draw, a - n()]; await tick(1);
a = n(); press(0); await tick(1); press(2); await tick(0.2); lift(0); await tick(0.2); const d3 = C.draw; lift(2); await tick(0.3); out.cancelLeft = [d3, C.draw, a - n()]; await tick(1);
a = n(); press(2); await tick(0.2); press(0); fr(); lift(0); await tick(1.2); out.early = [a - n()]; lift(2); await tick(1.2);
a = n(); press(2); fr(); lift(2); press(0); fr(); lift(0); await tick(1.5); out.nothing = [a - n(), C.due]; return out;
