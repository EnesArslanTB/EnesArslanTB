return Object.values((await import('/js/game/items.js')).ITEMS).filter((i) => i.held || i.dmg || i.order < 40).map((i) => i.id + ':' + i.name + ':' + i.held + (i.two ? ':2' : '')).join(', ');
