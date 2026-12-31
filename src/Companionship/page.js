// Companionship's web half. Runs in Root.html, the document every game page iframe sits in. Draws her panel and the
// click menu over the game, and puts a heart button with a count badge in the HUD's tool column. Talks to the plugin
// through Exiled's Toolkit's page API ("slmod|companionship|<verb>" over vuplex) and is driven by
// window.__slcompanionship. It draws what the plugin's view says and sends back what the player pressed; every rule
// about what she does lives in the plugin.
(function () {
  if (window.__slcompanionship) return;

  var PREFIX = 'slmod|companionship|';
  var HUD_CLASS = 'cmp-hud-btn';
  var DOCK_ORDER = '11';
  var UI_SIZE_NAME = 'Companionship';
  var SVG_NS = 'http://www.w3.org/2000/svg';
  var MENU_WIDTH = 290;
  var COOK_WIDTH = 680;
  var EDGE = 8;
  var MAX_KEEP = 99;
  var FULL_AT = 0.9;
  var DISHES_TAG = 1002;
  // How many rows of a long list are drawn first, and how many more each time the player nears the end.
  var FIRST_ROWS = 40;
  var MORE_ROWS = 40;
  // How many entries a job's page shows of what is due and what she did.
  var JOB_LOG = 8;
  var SCREEN = { width: 1920, height: 1080 };

  var PATHS = {
    day: 'M19 4h-1V2h-2v2H8V2H6v2H5c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h14c1.1 0 2-.9 2-2V6c0-1.1-.9-2-2-2zm0 16H5V9h14v11zM7 11h5v5H7z',
    heart: 'M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z',
    sliders: 'M3 17v2h6v-2H3zM3 5v2h10V5H3zm10 16v-2h8v-2h-8v-2h-2v6h2zM7 9v2H3v2h4v2h2V9H7zm14 4v-2H11v2h10zm-6-4h2V7h4V5h-4V3h-2v6z',
    person: 'M12 12c2.21 0 4-1.79 4-4s-1.79-4-4-4-4 1.79-4 4 1.79 4 4 4zm0 2c-2.67 0-8 1.34-8 4v2h16v-2c0-2.66-5.33-4-8-4z'
  };

  var PRIORITIES = ['Low', 'Normal', 'High'];
  var PAUSES = ['TwoHours', 'Tomorrow', 'UntilISay'];
  var STAT_COLOR = { Satiety: '#e8a33d', Stamina: '#5fb8d8', Morale: '#c9a4ff', Life: '#ff8a78' };
  var PILLS = { now: ['good', 'pill.now'], skip: ['', 'pill.skip'], wait: ['warn', 'pill.wait'], asked: ['good', 'pill.asked'] };
  var COVERAGE_PILL = { ok: 'good', full: 'warn', none: 'bad' };

  var EATING = ['Eating.Below', 'Eating.Order', 'Eating.Never', 'Eating.LeaveDishes', 'Eating.HotPot', 'Eating.CookForHerself'];
  var SLEEP = ['Sleep.ShareBed', 'Sleep.NapBelow'];
  var PASTIMES = ['Pastimes.Enabled', 'Pastimes.Chance', 'Pastimes.Walk', 'Pastimes.Rest', 'Pastimes.Window', 'Pastimes.Read', 'Pastimes.Sit',
    'Pastimes.Plants', 'Pastimes.Art', 'Pastimes.Tidy', 'Pastimes.Stretch', 'Pastimes.Dance', 'Pastimes.SitOnFloor'];
  var TOASTS = ['Toasts.Bag', 'Toasts.NeedsYou', 'Toasts.JobDone'];
  var PANEL = ['Panel.ShowButton', 'Panel.ShowBadge'];

  // The tabs' two halves: build makes a tab's frame, fill writes the view into it. Every chore tab uses the same pair.
  var PAGES = {
    today: { build: buildToday, fill: fillToday },
    chores: { build: buildChores, fill: fillChores },
    her: { build: buildBoxes, fill: fillHer },
    settings: { build: buildBoxes, fill: fillSettings }
  };

  // The jobs whose icons stand for the click menu's rows.
  var COOK_JOB = 1700;
  var REPAIR_JOB = 9121;
  var HARVEST_JOB = 1617;
  var CRAFT_JOB = 37;
  var BAGS_JOB = 1654;
  var FIXES_JOB = 220;

  // Unity KeyCode names for the keys the Set button can take that are not a letter, a digit or F1 to F15.
  var KEY_NAMES = {
    Space: 'Space', Tab: 'Tab', Backquote: 'BackQuote', Minus: 'Minus', Equal: 'Equals', BracketLeft: 'LeftBracket',
    BracketRight: 'RightBracket', Backslash: 'Backslash', Semicolon: 'Semicolon', Quote: 'Quote', Comma: 'Comma',
    Period: 'Period', Slash: 'Slash', Insert: 'Insert', Delete: 'Delete', Home: 'Home', End: 'End', PageUp: 'PageUp',
    PageDown: 'PageDown'
  };

  var state = {
    view: null,
    isOpen: false,
    tab: 'today',
    sel: {},
    isLive: false,
    showButton: true,
    showBadge: true,
    key: '',
    badge: 0,
    isTyping: false,
    isListening: false,
    picker: null,
    menu: null,
    menuRows: null,
    menuAt: { x: 0, y: 0 },
    menuKey: null
  };
  var ui = null;
  var menuRoot = null;

  // Clicks that only change what the window shows; everything else goes to the plugin.
  var LOCAL = {
    tab: function (id) { showTab(id); },
    gojob: function (id) { showJob(Number(id)); },
    job: function (id) { state.sel[state.tab] = Number(id); render(); },
    close: function () { send('close'); close(); },
    flip: function (name) { setValue(name, value(name) === 'true' ? 'false' : 'true'); },
    choose: function (args) { var at = args.lastIndexOf('|'); setValue(args.slice(0, at), args.slice(at + 1)); },
    step: function (args) { stepNumber(args.split('|')[0], Number(args.split('|')[1])); },
    stock: function (args) { var parts = args.split('|'); stepStock(parts[0], Number(parts[1]), Number(parts[2])); },
    drop: function (args) { var parts = args.split('|'); dropId(parts[0], Number(parts[1])); },
    tagflip: function (tag) { flipFoodTag(Number(tag)); },
    pick: function (name) { openPicker(name); },
    pickitem: function (id) { pickItem(Number(id)); },
    pickclose: function () { closePicker(); render(); },
    keyset: function () { listenForKey(); },
    donow: function (key) { send('donow|' + key); },
    skip: function (key) { send('skip|' + key); },
    unskip: function (key) { send('unskip|' + key); },
    pause: function (forHow) { send('pause|' + forHow); },
    resume: function () { send('resume'); },
    movein: function () { send('movein'); },
    ask: function (kind) { send('ask|' + kind); }
  };

  // The click menu's own clicks. Each one that runs something shuts the menu first.
  var MENU = {
    cookmenu: function () { state.menu = state.menu === 'cook' ? 'main' : 'cook'; drawMenu(); },
    menuclose: function () { hideMenu(); send('close'); },
    cook: function (stat) { hideMenu(); send('cook|' + stat); },
    ask: function (kind) { hideMenu(); send('ask|' + kind); },
    pause: function (forHow) { hideMenu(); send('pause|' + forHow); },
    resume: function () { hideMenu(); send('resume'); },
    open: function () { hideMenu(); send('open|today'); }
  };

  function look() {
    return window.ExiledLook;
  }

  // ---------- words ----------

  function words() {
    return window.__slcompanionshipWords || {};
  }

  function has(key) {
    return Object.prototype.hasOwnProperty.call(words(), key);
  }

  // The word for a key in the game's language, with {0}, {1} filled in; the key itself when it has no word. A count
  // (PageCounts) takes the line for its number, which goes first.
  function say(key) {
    if (has(key + '.one') && window.ExiledText) {
      var args = Array.prototype.slice.call(arguments, 1);

      return window.ExiledText.countNamed.apply(null, [words(), key, Number(args[0])].concat(args.slice(1)));
    }

    var text = has(key) ? words()[key] : key;

    for (var i = 1; i < arguments.length; i++) text = text.split('{' + (i - 1) + '}').join(String(arguments[i]));

    return text;
  }

  // A phrase with nodes in its {0}, {1} places, for words that are bold inside a sentence.
  function sayWith(key) {
    var nodes = Array.prototype.slice.call(arguments, 1);
    var span = el('span');

    say(key).split(/(\{\d\})/).forEach(function (part) {
      var match = /^\{(\d)\}$/.exec(part);

      put(span, match ? nodes[Number(match[1])] : text(part));
    });

    return span;
  }

  function joinAnd(list) {
    if (list.length < 2) return list.join('');

    return say('and', list.slice(0, -1).join(say('listSep')), list[list.length - 1]);
  }

  function duration(minutes) {
    var hours = Math.floor(minutes / 60);
    var rest = minutes % 60;

    if (hours && rest) return say('durHM', hours, rest);

    return hours ? say('durH', hours) : say('durM', rest);
  }

  function statWord(stat) {
    return say('stat.' + stat);
  }

  function choiceWord(name, choice) {
    return say('ch.' + name + '.' + choice);
  }

  // ---------- messages ----------

  // Through the Toolkit's bridge. Nothing goes before its page API is there; the page says it is ready once it is.
  function send(message) {
    if (etk) etk.send(PREFIX, message);
  }

  // "set|<section>|<key>|<value>", a setting's name split at its first dot. The window shows the new value at once;
  // the plugin's next view has the value it really kept.
  function setValue(name, newValue) {
    var dot = name.indexOf('.');

    send('set|' + name.slice(0, dot) + '|' + name.slice(dot + 1) + '|' + newValue);

    if (state.view) state.view.settings[name] = newValue;

    render();
  }

  // ---------- the view ----------

  function view() {
    return state.view;
  }

  function value(name) {
    var settings = view() ? view().settings : null;

    return settings && settings[name] != null ? String(settings[name]) : '';
  }

  function isOn(name) {
    return value(name) === 'true';
  }

  function rowOf(name) {
    return (view() && view().rows[name]) || { kind: 'OnOff' };
  }

  function ids(name) {
    return value(name).split(',').filter(function (part) { return part !== ''; }).map(Number);
  }

  // "id:count,id:count" as [id, count] pairs.
  function counts(name) {
    return value(name).split(',').filter(function (part) { return part !== ''; }).map(function (part) {
      var pair = part.split(':');

      return [Number(pair[0]), Number(pair[1])];
    });
  }

  function writeCounts(list) {
    return list.map(function (pair) { return pair[0] + ':' + pair[1]; }).join(',');
  }

  function itemOf(id) {
    var items = view() ? view().items : {};

    return items[id] || { name: '#' + id, icon: '' };
  }

  function tagOf(id) {
    var tags = view() ? view().tags : {};

    return tags[id] || { name: '#' + id, color: '#a9a196' };
  }

  function tabOf(id) {
    return find(view() ? view().tabs : [], function (tab) { return tab.id === id; });
  }

  function jobOf(actionId) {
    var found = null;

    (view() ? view().tabs : []).forEach(function (tab) {
      tab.jobs.forEach(function (job) { if (job.id === actionId) found = job; });
    });

    return found;
  }

  function jobIcon(actionId) {
    var job = jobOf(actionId);

    return job ? job.icon : '';
  }

  function jobsOn(tab) {
    return tab.jobs.filter(function (job) { return isOn(job.enabled); }).length;
  }

  function storagesWithTag(tag) {
    return (view() ? view().storages : []).filter(function (storage) { return storage.tags.indexOf(tag) >= 0; });
  }

  function currentModel() {
    var her = view().her;
    var models = view().models;

    return find(models, function (m) { return m.choice === her.model || m.name === her.model; })
      || find(models, function (m) { return m.choice === value('Model.Model'); })
      || models[0] || { name: her.name, pic: '' };
  }

  function isPaused() {
    return !!(view() && view().her.pausedFor);
  }

  function find(list, isWanted) {
    for (var i = 0; i < list.length; i++) {
      if (isWanted(list[i])) return list[i];
    }

    return null;
  }

  // ---------- elements ----------

  function el(tag, className, content) {
    var node = document.createElement(tag);

    if (className) node.className = className;
    if (content != null) node.textContent = content;

    return node;
  }

  function text(content) {
    return content ? document.createTextNode(content) : null;
  }

  function put(parent) {
    for (var i = 1; i < arguments.length; i++) {
      if (arguments[i]) parent.appendChild(arguments[i]);
    }

    return parent;
  }

  function styled(node, css) {
    Object.keys(css).forEach(function (name) { node.style[name] = css[name]; });

    return node;
  }

  function act(node, action, args) {
    node.setAttribute('data-act', action);

    if (args != null) node.setAttribute('data-args', String(args));

    return node;
  }

  function button(className, content, action, args, isEnabled) {
    var node = act(el('button', className, content), action, args);

    if (isEnabled === false) node.disabled = true;

    return node;
  }

  function picture(src, className) {
    var node = el('img', className);

    if (src) node.src = src;
    else node.style.visibility = 'hidden';

    node.setAttribute('alt', '');

    return node;
  }

  function face(className, src) {
    var node = el('div', className);

    if (src) node.style.backgroundImage = "url('" + src + "')";

    return node;
  }

  function icon(name) {
    var svg = document.createElementNS(SVG_NS, 'svg');
    var path = document.createElementNS(SVG_NS, 'path');

    svg.setAttribute('viewBox', '0 0 24 24');
    path.setAttribute('d', PATHS[name]);
    svg.appendChild(path);

    return svg;
  }

  function nodes() {
    var fragment = document.createDocumentFragment();

    for (var i = 0; i < arguments.length; i++) {
      if (arguments[i]) fragment.appendChild(arguments[i]);
    }

    return fragment;
  }

  // Fills parent with one node per item: { id, cls, key, make, act, args }. A node's inside is made again only when its
  // key changed, so a click or a new view redraws just the rows it touched and the lists keep their place.
  function blocks(parent, items) {
    look().list(parent, items.filter(Boolean), function (item) { return item.id; }, function (item) {
      return el(item.tag || 'div', item.cls);
    }, function (node, item) {
      var key = typeof item.key === 'string' ? item.key : JSON.stringify(item.key);

      look().cls(node, item.cls || '');
      look().attr(node, 'data-act', item.act || null);
      look().attr(node, 'data-args', item.act && item.args != null ? item.args : null);

      if (node.__cmpKey === key) return;

      node.__cmpKey = key;
      node.textContent = '';
      put(node, item.make());
    });
  }

  function scroller(className) {
    return el('div', 'ex-scroll' + (className ? ' ' + className : ''));
  }

  // The first rows of a long list are drawn at once and the rest as the player scrolls down to them.
  function growing(node, name, count) {
    ui.limits[name] = typeof IntersectionObserver === 'undefined' ? Infinity : FIRST_ROWS;

    var more = look().grow(node, function () {
      if (ui.limits[name] >= count()) return;

      ui.limits[name] += MORE_ROWS;
      render();
      more.again();
    });

    return more;
  }

  function heading(title, right) {
    return put(el('div', 'ex-h', title), right != null ? el('em', '', String(right)) : null);
  }

  function soft(words) {
    return el('div', 'ex-soft', words);
  }

  function toggle(isOnNow, action, args) {
    return button('ex-sw' + (isOnNow ? ' on' : ''), null, action, args);
  }

  function pill(className, words) {
    return el('span', 'ex-pill' + (className ? ' ' + className : ''), words);
  }

  function tagDot(tag) {
    return styled(el('i', 'cmp-dot'), { background: tagOf(tag).color });
  }

  function bar(fraction) {
    var node = put(el('span', 'ex-bar' + (fraction >= FULL_AT ? ' warn' : '')), el('i'));

    look().bar(node, fraction);

    return node;
  }

  function srow(label, control, isStacked) {
    return put(el('div', isStacked ? 'cmp-set stack' : 'cmp-set'), el('span', 'k', label), put(el('span', 'v'), control));
  }

  // ---------- style: only what the Toolkit's shared look does not have ----------

  var CSS = [
    '#cmp-root{z-index:2147483000}',
    '#cmp-menu{position:fixed;inset:0;z-index:2147483001;display:none}',
    '.cmp-win{position:relative;width:min(1500px,96vw);height:min(880px,92vh)}',
    '.cmp .w{flex:1;min-width:0}',
    '.cmp .w>b,.cmp .w>small{display:block}',
    '.cmp small{color:#a9a196;font-size:12px}',
    '.cmp .ex-row>img,.cmp-nav>img,.cmp-mi>img{flex:none;object-fit:contain}',
    '.cmp-face,.cmp-photo,.cmp-model{flex:none;background:#0f0c0a center top/cover no-repeat}',
    '.cmp-face{width:40px;height:40px;border-radius:10px}',
    '.cmp-time{color:#d9cfc0;font-size:14px;font-weight:700}',
    '.cmp .ex-sub b{margin-right:8px;color:#ffc933}',
    '.cmp-kbd{display:inline-block;padding:1px 7px;border-radius:5px;background:#40372d;color:#f4efe6;font-size:12px}',
    '.cmp-line{display:flex;align-items:center;gap:8px}',
    '.cmp-dot{display:inline-block;width:9px;height:9px;flex:none;margin-right:6px;border-radius:5px}',
    '.cmp .ex-grp{display:flex;flex-direction:column;align-items:stretch;gap:8px;margin-bottom:0}',
    '.cmp .ex-grp>.ex-go,.cmp .ex-grp>.ex-chip,.cmp .ex-grp>.ex-btn{align-self:flex-start}',
    // Her, the tabs, pausing
    '.cmp-side{width:268px}',
    '.cmp-sides{display:flex;flex-direction:column;gap:8px}',
    '.cmp-her{display:flex;flex-direction:column;flex:none;gap:8px;padding:10px;border-radius:10px;background:#0f1316}',
    '.cmp-herc{display:flex;gap:10px}',
    '.cmp-photo{width:68px;height:84px;border-radius:8px}',
    '.cmp-lines{display:grid;flex:1;min-width:0;grid-template-columns:auto minmax(0,1fr);gap:4px 8px;align-content:center}',
    '.cmp-stats{display:grid;grid-template-columns:auto minmax(0,1fr) 26px;gap:4px 8px;align-items:center;color:#d9cfc0;font-size:12px}',
    '.cmp-stats .ex-bar{display:block;height:6px}',
    '.cmp-stats b{text-align:right}',
    '.cmp-navs{display:flex;flex-direction:column;flex:none;gap:2px}',
    '.cmp-navh{padding:6px 10px 2px}',
    '.cmp-navl{height:1px;margin:5px 0;background:#ffffff1c}',
    '.cmp-nav{display:flex;align-items:center;gap:10px;min-height:42px;padding:3px 10px;border-radius:8px;cursor:pointer}',
    '.cmp-nav:hover{background:#2a3138}',
    '.cmp-nav.on{background:#51442f}',
    '.cmp-nav>img{width:28px;height:28px}',
    '.cmp-nav>svg,.cmp-mi>svg{width:22px;height:22px;flex:none;margin:0 3px;fill:#ffc933}',
    '.cmp-nav.off>img,.cmp-nav.off>.w{opacity:.5}',
    '.cmp-count{margin-left:auto;padding:0 7px;border-radius:9px;background:#ff6b57;color:#17110a;font-size:12px;font-style:normal;font-weight:700;line-height:18px}',
    '.cmp-pause{flex:none}',
    '.cmp-seg{display:flex;flex-wrap:wrap;gap:4px}',
    // Rows
    '.cmp-body{padding-bottom:10px}',
    '.cmp-rows{display:flex;flex-direction:column;gap:4px}',
    '.cmp-rows>*{flex:none}',
    '.cmp .ex-row{padding:6px 8px}',
    '.cmp-today,.cmp-work{display:flex;flex:1;gap:12px;min-height:0}',
    '.cmp-col{display:flex;flex:1;flex-direction:column;gap:8px;min-width:0;min-height:0}',
    '.cmp-right{flex:0 0 38%}',
    '.cmp-top{display:flex;flex-direction:column;gap:4px;padding-right:8px}',
    '.cmp-needs{flex:0 1 auto;max-height:46%}',
    '.cmp-plan.skip>img,.cmp-plan.skip>.w{opacity:.5}',
    '.cmp-plan.now{background:#2c251e}',
    '.cmp-plan,.cmp-need{flex-wrap:wrap;justify-content:flex-end}',
    '.cmp-plan>.w,.cmp-need>.w{flex:1 1 190px}',
    '.cmp-rows>.ex-note{margin:0 auto}',
    '.cmp-need{border-left:3px solid #ff6b57}',
    '.cmp-need.soft{border-color:#ffb02e}',
    '.cmp-what{flex-wrap:wrap;gap:2px 8px}',
    '.cmp-when{flex:none;color:#a9a196;font-size:12px}',
    // Chore tabs
    '.cmp .cmp-ctop{flex-direction:row;align-items:center;gap:16px;margin-right:8px}',
    '.cmp-ctop.off{border-color:#40372d}',
    '.cmp-say{flex:1;min-width:0;color:#d9cfc0}',
    '.cmp-say b{color:#f4efe6}',
    '.cmp-prio{flex:none;max-width:44%}',
    '.cmp-jobs{flex:0 0 32%}',
    '.cmp-job{border:2px solid transparent}',
    '.cmp-job.on{border-color:#ffc933;background:#2c251e}',
    '.cmp-job.off>img,.cmp-job.off>.w{opacity:.55}',
    '.cmp-parts,.cmp-boxes{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,370px),1fr));gap:12px;align-items:start}',
    '.cmp-parts.wide{grid-template-columns:repeat(auto-fit,minmax(min(100%,470px),1fr))}',
    '.cmp-part{display:flex;flex-direction:column;gap:8px;min-width:0}',
    '.cmp-parts .ex-dtop{padding:10px;border-radius:10px;background:#2c251e}',
    '.cmp-parts .ex-plate{width:64px;height:64px}',
    '.cmp-parts .ex-plate img{width:48px;height:48px}',
    '.cmp-desc,.cmp-why{margin-top:4px}',
    '.cmp-gaph{margin-top:6px}',
    '.cmp-facts{display:grid;grid-template-columns:auto minmax(0,1fr);gap:8px 12px}',
    '.cmp-facts .ex-btn{height:22px;margin-left:4px;font-size:12px}',
    '.cmp-dest{display:flex;flex-direction:column;gap:4px}',
    '.cmp-tag{display:flex;align-items:center;font-weight:700}',
    '.cmp-store{display:flex;align-items:center;gap:8px}',
    '.cmp-store img{width:24px;height:24px;flex:none;object-fit:contain}',
    '.cmp-store .ex-bar{width:54px;flex:none}',
    '.cmp-store .ex-soft{min-width:44px;text-align:right}',
    // Settings
    '.cmp-set{display:flex;align-items:center;gap:10px;min-height:30px}',
    '.cmp-set .k{flex:1;min-width:0;color:#d9cfc0}',
    '.cmp-set .v{display:flex;flex-wrap:wrap;align-items:center;justify-content:flex-end;gap:8px;max-width:70%}',
    '.cmp-set.stack{flex-direction:column;align-items:stretch;gap:6px}',
    '.cmp-set.stack .v{justify-content:flex-start;max-width:none}',
    '.cmp-set .ex-chips{flex:0 1 auto;min-width:0}',
    '.cmp-item{display:inline-flex;align-items:center;gap:6px;height:30px;padding:0 4px 0 8px;border-radius:15px;background:#40372d}',
    '.cmp-item img{width:22px;height:22px;object-fit:contain}',
    '.cmp-drop{width:22px;height:22px;padding:0;border:0;border-radius:11px;background:transparent;color:#a9a196;font:inherit;cursor:pointer}',
    '.cmp-drop:hover{background:#5a4d3e;color:#ff8a78}',
    '.cmp-stock{display:grid;grid-template-columns:minmax(0,1.3fr) auto minmax(0,.9fr) minmax(0,1fr);gap:8px 12px;align-items:center}',
    '.cmp-stock .it{display:flex;align-items:center;gap:6px;min-width:0}',
    '.cmp-stock .it img{width:28px;height:28px;flex:none;object-fit:contain}',
    '.cmp-stock .it span{min-width:0}',
    '.cmp-stock .ex-step{gap:2px}',
    '.cmp-stock .ex-step b{min-width:26px}',
    '.cmp-stock .have{display:flex;flex-wrap:wrap;align-items:center;gap:2px 8px}',
    '.cmp-preview{display:flex;align-items:center;gap:10px;padding:8px 10px;border-radius:8px;background:#17130f}',
    '.cmp-preview img{width:44px;height:44px;flex:none;object-fit:contain}',
    '.cmp-models{display:grid;grid-template-columns:repeat(auto-fill,minmax(112px,1fr));gap:8px}',
    '.cmp-models .ex-card{display:flex;flex-direction:column;align-items:flex-start;gap:4px;padding:6px;background:#17130f}',
    '.cmp-models .ex-card.on{background:#2c251e}',
    '.cmp-models .ex-pill{margin-top:auto;white-space:normal}',
    '.cmp-model{align-self:stretch;height:112px;border-radius:7px}',
    '.cmp-model svg{display:block;width:60px;height:112px;margin:0 auto;fill:#5a4d3e}',
    // Off-screen rows aren't laid out until they scroll into view
    '.cmp-store,.cmp-bags>*{content-visibility:auto;contain-intrinsic-height:auto 28px}',
    '.cmp-bags>*{contain-intrinsic-height:auto 64px}',
    '.cmp-cov,.cmp-bags{display:flex;flex-direction:column;gap:6px}',
    '.cmp-use{display:flex;flex-direction:column;gap:4px;padding:8px 10px;border-radius:8px;background:#17130f}',
    '.cmp ol{margin:0;padding-left:20px}',
    // The item picker
    '.cmp-pick{position:absolute;inset:0;z-index:5;display:flex;align-items:center;justify-content:center;background:#0000008c}',
    '.cmp-pickb{display:flex;flex-direction:column;gap:10px;width:min(760px,92%);height:78%;padding:12px 8px 12px 14px;border:1px solid #ffffff1c;border-radius:12px;background:#211b16}',
    '.cmp-picks{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:4px;align-content:start}',
    '.cmp-picks .have{opacity:.45}',
    '.cmp-picks .ex-more{grid-column:1/-1}',
    // The click menu and Cook a Meal
    '.cmp-cm,.cmp-cook{position:absolute;border:1px solid #ffffff1c;border-radius:12px;background:#17130f}',
    '.cmp-cm{width:290px;padding:8px}',
    '.cmp-cmh{display:flex;align-items:center;gap:10px;margin-bottom:6px;padding:4px 4px 8px;border-bottom:1px solid #ffffff1c}',
    '.cmp-cmh b{font-size:15px}',
    '.cmp-mi{display:flex;align-items:center;gap:10px;width:100%;min-height:42px;padding:5px 8px;border:0;border-radius:8px;background:transparent;color:#f4efe6;font:inherit;text-align:left;cursor:pointer}',
    '.cmp-mi:hover{background:#352d25}',
    '.cmp-mi.on{background:#51442f}',
    '.cmp-mi>img{width:28px;height:28px}',
    '.cmp-cook{width:680px;padding:12px}',
    '.cmp-opts{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:8px;margin:10px 0}',
    '.cmp-opt{display:flex;flex-direction:column;gap:8px;padding:10px;border:2px solid transparent;border-radius:10px;background:#211b16;color:#f4efe6;font:inherit;text-align:left;cursor:pointer}',
    '.cmp-opt:hover{border-color:#ffc933;background:#2c251e}',
    '.cmp-opt.none{border-color:transparent;background:#211b16;opacity:.6;cursor:default}',
    '.cmp-opt .kind{font-weight:700}',
    '.cmp-opt .main{display:flex;align-items:center;gap:10px}',
    '.cmp-opt .main img{width:52px;height:52px;flex:none;object-fit:contain}',
    '.cmp-opt .main b{font-size:15px}',
    '.cmp-opt .big{flex:none;font-size:22px;font-weight:700;line-height:1.1;text-align:right}',
    '.cmp-opt .big small{display:block;font-weight:400}',
    '.cmp-opt .oth{display:flex;flex-wrap:wrap;gap:2px 12px;color:#a9a196;font-size:12px}',
    '.cmp-opt .ing{display:flex;flex-direction:column;gap:3px;font-size:12px}',
    '.cmp-opt .ing>div{display:flex;align-items:center;gap:6px}',
    '.cmp-opt .ing img{width:20px;height:20px;flex:none;object-fit:contain}',
    '.cmp-opt .short{margin-top:auto;padding-top:6px;border-top:1px solid #ffffff1c;color:#a9a196;font-size:12px}',
    '.cmp-opt .short b{color:#ffc933;font-weight:400}',
    // Small screens: a shorter side, so every tab fits
    '@media (max-height:800px){.cmp-nav{min-height:32px;padding:2px 10px}.cmp-nav>img{width:24px;height:24px}.cmp-nav small{line-height:14px}.cmp-navh{display:none}.cmp-navl{margin:3px 0}.cmp-photo{width:52px;height:62px}.cmp-her{gap:6px;padding:8px}.cmp-stats{gap:1px 8px}}'
  ].join('\n');

  // ---------- the window ----------

  function build() {
    if (ui && document.body.contains(ui.root) && ui.words === shownWords()) return;

    if (ui) dropWindow();

    addStyle();

    var root = el('div', 'ex-mask ex-ui cmp');
    var win = el('div', 'ex-win cmp-win');
    var head = el('div', 'ex-head');
    var foot = el('div', 'ex-foot');

    ui = { root: root, win: win, limits: {}, words: shownWords(), page: null, pg: null, watches: [], pick: null, pickFor: null };
    root.id = 'cmp-root';
    root.style.display = 'none';
    ui.pic = el('div', 'cmp-face');
    ui.name = el('b');
    ui.doing = el('span');
    ui.time = el('span', 'cmp-time');
    put(head, ui.pic, put(el('div'), el('div', 'ex-title', say('title')), put(el('div', 'ex-sub'), ui.name, ui.doing)),
      el('div', 'ex-gap'), ui.time, button('ex-x', '\u00d7', 'close'));
    ui.main = el('div', 'ex-main cmp-body');
    put(foot, el('span', '', say('footer')), el('span', 'ex-gap'), put(el('span'), el('span', 'cmp-kbd', 'Esc'), text(' ' + say('escClose'))));
    put(win, head, put(el('div', 'ex-cols'), buildSide(), ui.main), foot);
    root.appendChild(win);
    document.body.appendChild(root);
    listen(root, onClick);
    sizeWindow();
  }

  // The game's language can change while the window is up; its fixed words are drawn once, so it is built again then.
  function shownWords() {
    return say('title') + '\n' + say('footer');
  }

  function dropWindow() {
    dropPage();
    ui.root.remove();
    ui = null;
  }

  function buildMenu() {
    if (menuRoot && document.body.contains(menuRoot)) return;

    addStyle();
    menuRoot = el('div', 'ex-ui cmp');
    menuRoot.id = 'cmp-menu';
    document.body.appendChild(menuRoot);
    listen(menuRoot, onMenuClick);

    if (etk) etk.size(menuRoot, { mod: UI_SIZE_NAME, fit: false });
  }

  function listen(root, onRootClick) {
    root.addEventListener('click', onRootClick);
    root.addEventListener('input', onInput);
    root.addEventListener('focusin', onFocus);
    root.addEventListener('focusout', onBlur);
    root.addEventListener('keydown', onKey);
    // Clicks on the window must not reach the game pages underneath.
    root.addEventListener('mousedown', function (e) { e.stopPropagation(); });
    // A broken icon is hidden; error events do not bubble, so they are caught on the way down.
    root.addEventListener('error', function (e) {
      if (e.target && e.target.tagName === 'IMG') e.target.style.visibility = 'hidden';
    }, true);
  }

  // Drawn at the player's UI size (Exiled's Toolkit). The full-screen mask always fills the screen, so the window on
  // it is what must fit.
  function sizeWindow() {
    if (etk && ui) etk.size(ui.root, { mod: UI_SIZE_NAME, fit: ui.win });
  }

  function addStyle() {
    look().dress(document);

    if (etk) etk.addStyle(document, 'cmp-style', CSS);
  }

  function onClick(e) {
    var target = e.target.closest('[data-act]');

    if (!target) return;

    e.stopPropagation();

    if (target.disabled) return;

    var action = target.getAttribute('data-act');
    var args = target.getAttribute('data-args');

    if (LOCAL[action]) LOCAL[action](args);
  }

  function onMenuClick(e) {
    var target = e.target.closest('[data-act]');

    e.stopPropagation();

    // A click beside the menu shuts it, as a click away from any game menu does.
    if (!target) {
      if (e.target === menuRoot) MENU.menuclose();

      return;
    }

    if (target.disabled) return;

    var action = target.getAttribute('data-act');

    if (MENU[action]) MENU[action](target.getAttribute('data-args'));
  }

  // Typing pauses the game's keys.
  function onFocus(e) {
    if (!isTextBox(e.target)) return;

    state.isTyping = true;
    send('focus|1');
  }

  function onBlur(e) {
    if (!isTextBox(e.target)) return;

    stopTyping();

    if (fieldOf(e.target) === 'key' && state.isListening) {
      state.isListening = false;
      render();
    }
  }

  function onKey(e) {
    if (fieldOf(e.target) === 'key') {
      takeKey(e);

      return;
    }

    if (e.key === 'Escape' && isTextBox(e.target) && e.target.blur) e.target.blur();
  }

  function onInput(e) {
    if (fieldOf(e.target) !== 'search' || !state.picker) return;

    state.picker.search = e.target.value;
    ui.limits.pick = ui.limits.pick === Infinity ? Infinity : FIRST_ROWS;
    ui.pickList.scrollTop = 0;
    fillPickList();
  }

  function stopTyping() {
    if (state.isTyping) send('focus|0');

    state.isTyping = false;
  }

  function fieldOf(node) {
    return node && node.getAttribute ? node.getAttribute('data-field') : null;
  }

  function isTextBox(node) {
    return !!node && node.tagName === 'INPUT';
  }

  function showTab(id) {
    state.tab = id;
    state.isListening = false;
    closePicker();
    render();
    send('open|' + id);
  }

  // A job on its own tab, from a row that names it.
  function showJob(id) {
    var tab = find(view().tabs, function (t) { return t.jobs.some(function (job) { return job.id === id; }); });

    if (!tab) return;

    state.sel[tab.id] = id;
    showTab(tab.id);
  }

  // Every part draws itself again only when what it shows changed (see blocks), so this is cheap to call.
  function render() {
    if (!ui || !state.isOpen) return;

    renderHead();
    renderSide();
    renderPage();
    renderPicker();
    focusKeyBox();
  }

  function renderHead() {
    var v = view();

    if (!v) return;

    paint(ui.pic, currentModel().pic);
    look().text(ui.name, v.her.name);
    look().text(ui.doing, v.her.doing);
    look().text(ui.time, say('headDay', v.day, v.time));
  }

  function paint(node, src) {
    if (node.__cmpPic === src) return;

    node.__cmpPic = src;
    node.style.backgroundImage = src ? "url('" + src + "')" : '';
  }

  // The open tab. Its frame is built once when it opens; after that only its rows change.
  function renderPage() {
    if (!view()) return;

    var page = tabOf(state.tab) || state.tab === 'her' || state.tab === 'settings' ? state.tab : 'today';
    var kind = PAGES[page] || PAGES.chores;

    if (ui.page !== page) {
      dropPage();
      ui.page = page;
      ui.pg = {};
      kind.build(ui.pg);
    }

    kind.fill(ui.pg, tabOf(page));
  }

  function dropPage() {
    ui.watches.forEach(function (watch) { watch.stop(); });
    ui.watches = [];
    ui.main.textContent = '';
    ui.page = null;
  }

  // ---------- the side: her, the tabs, pausing ----------

  function buildSide() {
    var side = el('div', 'ex-side cmp-side');
    var card = el('div', 'cmp-her');
    var lines = el('div', 'cmp-lines');
    var stats = el('div', 'cmp-stats');

    ui.photo = el('div', 'cmp-photo');
    ui.now = el('div');
    ui.where = el('div');
    ui.next = el('div');
    ui.away = el('div', 'ex-soft', say('notHome'));
    [['now', ui.now], ['where', ui.where], ['next', ui.next]].forEach(function (line) {
      put(lines, el('span', 'ex-soft', say(line[0])), line[1]);
    });
    ui.stats = ['Satiety', 'Stamina', 'Morale'].map(function (stat) {
      var fill = put(el('span', 'ex-bar'), styled(el('i'), { background: STAT_COLOR[stat] }));
      var count = el('b');

      put(stats, el('span', '', statWord(stat)), fill, count);

      return { bar: fill, count: count };
    });
    ui.nav = el('div', 'cmp-navs');
    ui.pause = el('div', 'cmp-pause');
    put(card, put(el('div', 'cmp-herc'), ui.photo, lines), stats, ui.away);

    return put(side, put(scroller('cmp-sides'), card, ui.nav, ui.pause));
  }

  function renderSide() {
    var v = view();

    if (!v) return;

    var next = find(v.upNext, function (row) { return row.group === 'due'; });

    paint(ui.photo, currentModel().pic);
    look().text(ui.now, v.her.doing);
    look().text(ui.where, v.her.where);
    look().text(ui.next, next ? next.what : say('nothingDue'));
    look().show(ui.away, !v.her.isHome);
    [v.her.sat, v.her.sta, v.her.mor].forEach(function (stat, i) {
      look().bar(ui.stats[i].bar, stat / 100);
      look().text(ui.stats[i].count, stat);
    });
    blocks(ui.nav, [navRow('today', { svg: 'day' }, v.needs.length)]
      .concat([{ id: 'chores', cls: 'ex-soft cmp-navh', key: '', make: function () { return text(say('choresTitle')); } }])
      .concat(v.tabs.map(choreNav))
      .concat([{ id: 'line', cls: 'cmp-navl', key: '', make: function () { return null; } }, navRow('her', { svg: 'person' }), navRow('settings', { svg: 'sliders' })]));
    blocks(ui.pause, [{ id: 'pause', cls: 'ex-grp', key: [v.her.pausedFor], make: pauseBox }]);
  }

  function navRow(id, pic, count) {
    return {
      id: id, cls: 'cmp-nav' + (state.tab === id ? ' on' : ''), act: 'tab', args: id, key: [count || 0],
      make: function () { return nodes(icon(pic.svg), el('b', '', say('tab.' + id)), count ? el('em', 'cmp-count', String(count)) : null); }
    };
  }

  function choreNav(tab) {
    var isTabOn = isOn(tab.enabled);
    var on = jobsOn(tab);
    var pic = tab.jobs.length ? tab.jobs[0].icon : '';

    return {
      id: tab.id, cls: 'cmp-nav' + (state.tab === tab.id ? ' on' : '') + (isTabOn ? '' : ' off'), act: 'tab', args: tab.id,
      key: [isTabOn, on, tab.jobs.length, pic],
      make: function () {
        return nodes(picture(pic), put(el('span', 'w'), el('b', '', say('tab.' + tab.id)), el('small', '', say('jobsOn', on, tab.jobs.length))),
          toggle(isTabOn, 'flip', tab.enabled));
      }
    };
  }

  function pauseBox() {
    if (isPaused()) {
      return nodes(heading(say('pauseTitle')), el('div', 'ex-warn', say('paused', view().her.pausedFor)), button('ex-go', say('resume'), 'resume'));
    }

    var choices = el('div', 'cmp-seg');

    PAUSES.forEach(function (forHow) { choices.appendChild(button('ex-btn', say('pause.' + forHow), 'pause', forHow)); });

    return nodes(heading(say('pauseTitle')), soft(say('pauseNote')), choices);
  }

  // ---------- Today ----------

  function buildToday(pg) {
    var left = el('div', 'cmp-col');
    var right = el('div', 'cmp-col cmp-right');

    pg.plan = scroller('cmp-rows');
    pg.planTop = el('div');
    pg.needsTop = el('div');
    pg.needs = scroller('cmp-rows cmp-needs');
    pg.log = scroller('cmp-rows');
    put(left, pg.planTop, pg.plan);
    put(right, pg.needsTop, pg.needs, heading(say('wentTitle'), say('wentToday')), pg.log);
    put(ui.main, put(el('div', 'cmp-today'), left, right));
    ui.watches.push(growing(pg.plan, 'plan', function () { return view().upNext.length; }),
      growing(pg.log, 'log', function () { return view().went.length; }));
  }

  function fillToday(pg) {
    var v = view();
    var pausedFor = v.her.pausedFor;

    blocks(pg.planTop, [{
      id: 'top', cls: 'cmp-top', key: [v.upNext.length, pausedFor, value('Eating.Below'), value('Sleep.NapBelow')],
      make: function () {
        return nodes(heading(say('upNext'), v.upNext.length || null), soft(say('upNextNote')),
          soft(say('herNote', value('Eating.Below'), value('Sleep.NapBelow'))),
          pausedFor ? el('div', 'ex-warn', say('upNextPaused', pausedFor)) : null);
      }
    }]);
    blocks(pg.plan, v.upNext.slice(0, ui.limits.plan).map(function (row) { return upNextRow(row, true); })
      .concat(v.upNext.length ? [] : [emptyLine('upNextEmpty')]));
    blocks(pg.needsTop, [{ id: 'top', key: [v.needs.length], make: function () { return heading(say('needsTitle'), v.needs.length || null); } }]);
    blocks(pg.needs, v.needs.map(needRow).concat(v.bags.length ? [bagsNote(v.bags.length)] : [])
      .concat(v.needs.length ? [] : [emptyLine('needsNone')]));
    blocks(pg.log, v.went.slice(0, ui.limits.log).map(function (entry, i) { return wentRow(entry, i); })
      .concat(v.went.length ? [] : [emptyLine('wentNone')]));
  }

  function emptyLine(word) {
    return { id: 'empty', cls: 'ex-note', key: word, make: function () { return text(say(word)); } };
  }

  // One thing she has to do. On Today a click on it opens its job.
  function upNextRow(row, canOpen) {
    var job = jobOf(row.action);
    var tag = PILLS[row.group] || (row.asked ? PILLS.asked : null);

    return {
      id: row.key, cls: 'ex-row cmp-plan ' + row.group + (canOpen && job ? ' act' : ''), act: canOpen && job ? 'gojob' : null, args: row.action,
      key: [row.what, row.where, row.why, row.group, row.asked, job ? job.icon : ''],
      make: function () {
        return nodes(picture(job ? job.icon : ''),
          put(el('div', 'w'), put(el('div', 'cmp-line cmp-what'), el('b', '', row.what), tag ? pill(tag[0], say(tag[1])) : null),
            el('small', '', say('whereWhy', row.where, row.why))),
          row.group === 'skip' ? button('ex-btn', say('undo'), 'unskip', row.key) : null,
          row.group === 'due' ? button('ex-btn', say('doNext'), 'donow', row.key) : null,
          row.group === 'due' ? button('ex-btn', say('skipToday'), 'skip', row.key) : null);
      }
    };
  }

  function needRow(need) {
    return {
      id: need.title + '\n' + need.text, cls: 'ex-row cmp-need', key: need,
      make: function () {
        return nodes(picture(need.icon), put(el('div', 'w'), el('b', '', need.title), el('small', '', need.text)),
          button('ex-btn on', need.button, 'tab', need.tab));
      }
    };
  }

  function bagsNote(count) {
    var job = jobOf(BAGS_JOB);

    return {
      id: 'bags', cls: 'ex-row cmp-need soft', key: [count, job ? job.icon : ''],
      make: function () {
        return nodes(picture(job ? job.icon : ''), put(el('div', 'w'), el('b', '', say('bagsTitle')), el('small', '', say('bagsCount', count))),
          button('ex-btn', say('bagsAsk'), 'ask', 'bags'));
      }
    };
  }

  // What she did, the thing and where it went. A dish has no item id; its name is the entry's own words.
  function wentRow(entry, i, isForJob) {
    var job = jobOf(entry.action);
    var item = entry.item ? itemOf(entry.item) : null;
    var isToday = entry.day === view().day;

    return {
      id: [entry.day, entry.time, entry.action, entry.item, entry.what].join('|'), cls: 'ex-row cmp-log',
      key: [entry, item, isToday, job ? job.name : ''],
      make: function () {
        var to = entry.storage ? el('span', 'ex-good', say('toStorage', entry.storage))
          : nodes(el('span', 'ex-warn', say('toBag')), entry.bagWhy ? text(' (' + entry.bagWhy + ')') : null);

        return nodes(picture(entry.icon || (item ? item.icon : '')),
          put(el('div', 'w'), el('b', '', item ? say('itemCount', item.name, entry.count) : entry.what),
            put(el('small'), isForJob ? null : text((job ? job.name + ': ' : say('did'))), to)),
          el('span', 'cmp-when', isToday ? entry.time : say('wentDay', entry.day, entry.time)));
      }
    };
  }

  // ---------- chore tabs ----------

  function buildChores(pg) {
    pg.top = el('div');
    pg.jobs = scroller('cmp-rows cmp-jobs');
    pg.det = scroller('cmp-det');
    pg.sets = el('div', 'cmp-part');
    pg.facts = el('div', 'cmp-part');
    pg.parts = put(el('div', 'cmp-parts'), pg.sets, pg.facts);
    put(pg.det, pg.parts);
    put(ui.main, pg.top, put(el('div', 'cmp-work'), pg.jobs, pg.det));
  }

  function fillChores(pg, tab) {
    var selected = jobOf(state.sel[tab.id]) || tab.jobs[0];
    var isTabOn = isOn(tab.enabled);

    blocks(pg.top, [{
      id: 'top', cls: 'ex-grp cmp-ctop' + (isTabOn ? '' : ' off'),
      key: [isTabOn, value(tab.priority), tab.jobs.map(function (job) { return [isOn(job.enabled), job.rows.map(value)]; })],
      make: function () { return choreTop(tab, isTabOn); }
    }]);
    blocks(pg.jobs, tab.jobs.map(function (job) { return jobRow(job, job === selected); }));

    if (!selected) return;

    if (pg.job !== selected.id) pg.det.scrollTop = 0;

    pg.job = selected.id;
    fillJob(pg, tab, selected);
  }

  function choreTop(tab, isTabOn) {
    return nodes(put(el('div', 'cmp-say'), tabSummary(tab)),
      put(el('div', 'cmp-prio'), put(el('div', 'cmp-line'), el('span', 'ex-soft', say('prio')), choiceButtons(tab.priority, PRIORITIES, 'ch.prio.')),
        soft(say('prioNote.' + value(tab.priority)))),
      toggle(isTabOn, 'flip', tab.enabled));
  }

  // A job in the list. Its line says when she last did it, or why it is off.
  function jobRow(job, isSelected) {
    var on = isOn(job.enabled);
    var last = view().last[job.id];
    var small = on ? (last ? say('last', last) : '') : has('why.' + job.id) ? say('why.' + job.id) : say('off');
    var now = find(view().upNext, function (row) { return row.action === job.id && (row.group === 'now' || row.group === 'wait'); });
    var tag = now ? PILLS[now.group] : null;

    return {
      id: job.id, cls: 'ex-row act cmp-job' + (on ? '' : ' off') + (isSelected ? ' on' : ''), act: 'job', args: job.id,
      key: [on, small, tag, job.icon, job.name],
      make: function () {
        return nodes(picture(job.icon), put(el('div', 'w'), el('b', '', job.name), small ? el('small', '', small) : null),
          tag ? pill(tag[0], say(tag[1])) : null, toggle(on, 'flip', job.enabled));
      }
    };
  }

  // The tab's top line: each job that is on, in a few words, with its settings filled in.
  function tabSummary(tab) {
    if (!isOn(tab.enabled)) return text(say('tabSumOff', say('tabWhat.' + tab.id)));

    var parts = tab.jobs.filter(function (job) { return isOn(job.enabled); }).map(jobSummary);

    return parts.length ? sayWith('tabSum', el('b', '', joinAnd(parts))) : text(say('tabSumNone'));
  }

  // sum.<id>.<first choice>, else sum.<id>, which is a count when the first setting is a number or a list. The words
  // get each row's value in order.
  function jobSummary(job) {
    var first = job.rows[0];
    var args = job.rows.map(rowWord);
    var keys = [];

    if (first) {
      var kind = rowOf(first).kind;

      if (kind === 'Choice') keys.push('sum.' + job.id + '.' + value(first));
    }

    keys.push('sum.' + job.id);

    var key = find(keys, has);

    return key ? say.apply(null, [key].concat(args)) : job.name;
  }

  function rowNumber(name) {
    var kind = rowOf(name).kind;

    if (kind === 'Ids') return ids(name).length;
    if (kind === 'Counts') return counts(name).length;

    return Number(value(name));
  }

  function rowWord(name) {
    var kind = rowOf(name).kind;

    if (kind === 'Choice') return choiceWord(name, value(name));
    if (kind === 'OnOff') return isOn(name) ? say('on') : say('off');

    return rowNumber(name);
  }

  function fillJob(pg, tab, job) {
    var v = view();
    var id = job.id;
    var on = isOn(job.enabled);
    var due = v.upNext.filter(function (row) { return row.action === id; });
    var went = v.went.filter(function (entry) { return entry.action === id; }).slice(0, JOB_LOG);
    var isCook = id === COOK_JOB;
    var hasFixes = id === FIXES_JOB && v.fixes.length > 0;

    // The keep in stock table needs more room than the other settings
    look().cls(pg.parts, 'cmp-parts' + (job.rows.some(function (name) { return rowOf(name).kind === 'Counts' && isShown(name); }) ? ' wide' : ''));
    blocks(pg.sets, [{ id: id + '.head', cls: 'ex-dtop', key: [on, job.icon], make: function () { return jobHead(tab, job, on); } }]
      .concat(job.rows.filter(isShown).map(function (name) { return settingBlock(name); }))
      .concat([
        isCook ? { id: 'cook', key: [value('Kitchen.Cooking.BestFor'), v.cook], make: function () { return cookPreview(value('Kitchen.Cooking.BestFor')); } } : null,
        hasFixes ? { id: 'fixes', cls: 'ex-grp', key: v.fixes, make: fixList } : null
      ]));
    blocks(pg.facts, [
      due.length ? headBlock('dueHead', say('upNext')) : null
    ].concat(due.slice(0, JOB_LOG).map(function (row) { return upNextRow(row, false); })).concat([
      { id: id + '.facts', cls: 'ex-grp', key: [value('Storage.NoRoom'), v.last[id], job.to.map(function (tag) { return [tagOf(tag), storagesWithTag(tag)]; })], make: function () { return facts(job); } },
      went.length ? headBlock('wentHead', say('wentTitle')) : null
    ]).concat(went.map(function (entry, i) { return wentRow(entry, i, true); })));
  }

  function headBlock(id, words) {
    return { id: id, cls: 'cmp-gaph', key: words, make: function () { return heading(words); } };
  }

  function jobHead(tab, job, on) {
    var desc = say('desc.' + job.id);

    return nodes(put(el('div', 'ex-plate'), picture(job.icon)),
      put(el('div', 'w'), put(el('div', 'cmp-line'), el('div', 'ex-name', job.name), pill(on ? 'good' : '', on ? say('on') : say('off'))),
        el('div', 'cmp-desc', desc),
        job.tip ? put(el('div', 'ex-soft'), text(say('gameTip') + ' "' + job.tip + '"')) : null,
        has('why.' + job.id) ? el('div', 'ex-warn cmp-why', say('why.' + job.id)) : null),
      toggle(on, 'flip', job.enabled));
  }

  // A row with a showIf is drawn only while that other setting has that value.
  function isShown(name) {
    var showIf = rowOf(name).showIf;

    return !showIf || Object.keys(showIf).every(function (other) { return value(other) === showIf[other]; });
  }

  function facts(job) {
    var grid = el('div', 'cmp-facts');
    var add = function (label, content) { put(grid, el('span', 'ex-soft', label), put(el('div'), content)); };

    add(say('fUses'), text(say('uses.' + job.id)));

    if (job.to.length) {
      add(say('fTo'), destList(job.to));
      add(say('fNoRoom'), nodes(text(say('noRoom.' + value('Storage.NoRoom')) + ' '), button('ex-btn', say('change'), 'tab', 'settings')));
    }

    if (has('limit.' + job.id)) add(say('fLimit'), text(say('limit.' + job.id)));

    add(say('fLast'), text(view().last[job.id] || say('never')));

    return nodes(heading(say('details')), grid);
  }

  function destList(tags) {
    var list = el('div', 'cmp-dest');
    var noStorage = value('Storage.NoRoom') === 'WaitForRoom' ? 'destNoStorageWait' : 'destNoStorage';

    tags.forEach(function (tag) {
      var storages = storagesWithTag(tag);

      list.appendChild(put(el('span', 'cmp-tag'), tagDot(tag), text(tagOf(tag).name)));

      if (!storages.length) list.appendChild(el('div', 'ex-warn', say(noStorage)));

      storages.forEach(function (storage) {
        list.appendChild(put(el('div', 'cmp-store'), picture(storage.icon), el('span', 'w', storage.name),
          bar(storage.cap ? storage.used / storage.cap : 1), el('span', 'ex-soft', storage.used + '/' + storage.cap)));
      });
    });

    return list;
  }

  function fixList() {
    return nodes.apply(null, [heading(say('eachFix'))].concat(view().fixes.map(function (fix) {
      return srow(fix.name, pill(fix.done ? 'good' : 'warn', fix.state));
    })));
  }

  function cookPreview(stat) {
    var option = find(view().cook, function (o) { return o.stat === stat; });

    if (!option || !option.dish) return el('div', 'ex-warn', say('cookNone', statWord(stat)));

    var dish = el('b', '', option.dish);
    var gain = text(String(option.gain));
    var sources = sourcesOf(option);
    // A dish with no ingredients listed has no "from" part, so the line never reads "from ."
    var line = sources.length
      ? sayWith('cookNow', dish, gain, text(statWord(stat)), text(joinAnd(sources)), text(duration(option.minutes)), text(option.station))
      : sayWith('cookNowHere', dish, gain, text(statWord(stat)), text(duration(option.minutes)), text(option.station));

    return put(el('div', 'cmp-preview'), picture(option.icon), put(el('div'), line));
  }

  function sourcesOf(option) {
    var from = [];

    option.parts.forEach(function (part) { if (part.from && from.indexOf(part.from) < 0) from.push(part.from); });

    return from;
  }

  // ---------- setting rows ----------

  function label(name) {
    return say('row.' + name);
  }

  function settingBlock(name) {
    return { id: name, cls: 'ex-grp', key: settingKey(name), make: function () { return settingRow(name); } };
  }

  // What a setting's row draws from: its value, and for lists the names and places of what is on them.
  function settingKey(name) {
    var kind = rowOf(name).kind;
    var key = [value(name)];

    if (kind === 'Ids') key.push(ids(name).map(itemOf));
    if (kind === 'Counts') {
      key.push(counts(name).map(function (pair) {
        var place = (view().places || {})[pair[0]];

        return [itemOf(pair[0]), place, place && place.missingTag ? tagOf(place.missingTag) : null];
      }));
    }

    return key;
  }

  // The same for several settings and whatever else a box shows.
  function boxKey(names, others) {
    return [names.map(settingKey), others || null];
  }

  function settingRow(name, isStacked) {
    var row = rowOf(name);

    if (row.kind === 'Counts') return stockTable(name);

    var control = row.kind === 'OnOff' ? toggle(isOn(name), 'flip', name)
      : row.kind === 'Number' ? numberControl(name)
      : row.kind === 'Choice' ? choiceButtons(name, row.choices, 'ch.' + name + '.')
      : row.kind === 'Ids' ? idChips(name)
      : null;

    return control ? srow(label(name), control, isStacked || row.kind === 'Ids') : null;
  }

  function numberControl(name) {
    var unit = has('unit.' + name) ? el('span', 'ex-soft', say('unit.' + name)) : null;

    return nodes(stepper(Number(value(name)), rowOf(name), 'step', name), unit);
  }

  function stepper(shown, row, action, args) {
    var min = row.min != null ? row.min : 0;
    var max = row.max != null ? row.max : MAX_KEEP;

    return put(el('span', 'ex-step'), button('ex-btn', '-', action, args + '|-1', shown > min), el('b', '', String(shown)),
      button('ex-btn', '+', action, args + '|1', shown < max));
  }

  function stepNumber(name, direction) {
    var row = rowOf(name);
    var next = Number(value(name)) + direction * (row.step || 1);

    if (next < row.min || next > row.max) return;

    setValue(name, String(next));
  }

  function choiceButtons(name, choices, wordPrefix) {
    var current = value(name);
    var seg = el('span', 'cmp-seg');

    choices.forEach(function (choice) {
      seg.appendChild(button('ex-btn' + (choice === current ? ' on' : ''), say(wordPrefix + choice), 'choose', name + '|' + choice));
    });

    return seg;
  }

  function idChips(name) {
    var chips = el('span', 'ex-chips');
    var picker = rowOf(name).picker;
    var list = ids(name);

    list.forEach(function (id) {
      chips.appendChild(put(el('span', 'cmp-item'), picture(itemOf(id).icon), text(itemOf(id).name), button('cmp-drop', '\u00d7', 'drop', name + '|' + id)));
    });

    if (!list.length) chips.appendChild(el('span', 'ex-soft', say('listEmpty')));
    if (picker) chips.appendChild(button('ex-chip', say('add.' + picker), 'pick', name));

    return chips;
  }

  function dropId(name, id) {
    if (rowOf(name).kind === 'Counts') {
      setValue(name, writeCounts(counts(name).filter(function (pair) { return pair[0] !== id; })));

      return;
    }

    setValue(name, ids(name).filter(function (other) { return other !== id; }).join(','));
  }

  function stockTable(name) {
    var table = el('div', 'cmp-stock');
    var list = counts(name);

    if (list.length) ['colItem', 'colKeep', 'colNow', 'colGoes'].forEach(function (key) { table.appendChild(el('span', 'ex-soft', say(key))); });

    list.forEach(function (pair) { put(table, stockRow(name, pair[0], pair[1])); });

    return nodes(heading(label(name), say('keepInStockNote')), list.length ? table : el('div', 'ex-soft', say('stockEmpty')),
      button('ex-chip', say('add.' + (rowOf(name).picker || 'craftable')), 'pick', name));
  }

  function stockRow(name, id, keep) {
    var place = (view().places || {})[id] || { have: 0, storage: '', missingTag: 0 };
    var goes = place.storage ? el('span', 'ex-good', place.storage)
      : nodes(el('span', 'ex-warn', say('shoppingBag')), place.missingTag ? el('span', 'ex-soft', ' ' + say('noTagStorage', tagOf(place.missingTag).name)) : null);
    var isShort = place.have < keep;

    return nodes(put(el('div', 'it'), picture(itemOf(id).icon), el('span', '', itemOf(id).name)),
      stepper(keep, { min: 0, max: MAX_KEEP }, 'stock', name + '|' + id),
      put(el('div', 'have'), el('span', '', say('have', place.have)), isShort ? pill('warn', say('makes', keep - place.have)) : null),
      put(el('div'), goes));
  }

  // A keep amount stepped down to 0 takes the row out of the table.
  function stepStock(name, id, direction) {
    var list = counts(name).map(function (pair) {
      return pair[0] === id ? [id, Math.min(MAX_KEEP, pair[1] + direction)] : pair;
    }).filter(function (pair) { return pair[1] > 0; });

    setValue(name, writeCounts(list));
  }

  // ---------- Her and Settings: boxes in three columns ----------

  function buildBoxes(pg) {
    pg.cols = [el('div', 'cmp-part'), el('div', 'cmp-part'), el('div', 'cmp-part')];
    put(ui.main, put(scroller(), put(el('div', 'cmp-boxes'), pg.cols[0], pg.cols[1], pg.cols[2])));
  }

  function boxBlock(id, key, make) {
    return { id: id, cls: 'ex-grp', key: key, make: make };
  }

  function fillHer(pg) {
    var v = view();

    blocks(pg.cols[0], [boxBlock('look', [value('Model.Model'), v.models], modelBox)]);
    blocks(pg.cols[1], [boxBlock('eat', boxKey(EATING, [value('Eating.Tags'), v.foodTags, v.meal, v.tags]), eatingBox)]);
    blocks(pg.cols[2], [boxBlock('sleep', boxKey(SLEEP), sleepBox), boxBlock('pastimes', boxKey(PASTIMES), pastimeBox),
      boxBlock('movein', boxKey(['MoveIn.When'], [v.saveNote, v.canAskMoveIn]), moveInBox)]);
  }

  function rowsOf(names) {
    return nodes.apply(null, names.map(function (name) { return settingRow(name, name === 'Eating.Order'); }));
  }

  function modelBox() {
    var models = view().models;
    var untried = models.filter(function (m) { return !m.tried; });
    var isDefault = value('Model.Model') === 'Auto';

    return nodes(heading(say('herLook')), modelCards(models.filter(function (m) { return m.tried; })),
      button('ex-btn' + (isDefault ? ' on' : ''), say('lookDefault'), 'choose', 'Model.Model|Auto'), soft(say('lookNote')),
      untried.length ? nodes(put(el('div', 'cmp-gaph'), heading(say('moreLooks'))), modelCards(untried), soft(say('moreNote'))) : null);
  }

  function modelCards(models) {
    return put.apply(null, [el('div', 'cmp-models')].concat(models.map(modelCard)));
  }

  function modelCard(model) {
    var pic = face('cmp-model', model.pic);

    if (!model.pic) pic.appendChild(icon('person'));

    return put(act(el('div', 'ex-card act' + (value('Model.Model') === model.choice ? ' on' : '')), 'choose', 'Model.Model|' + model.choice), pic,
      el('b', '', model.name), el('small', 'ex-soft', model.note), pill(model.tried ? 'good' : '', say(model.tried ? 'safe' : 'notTried')));
  }

  function eatingBox() {
    return nodes(heading(say('eating')), rowsOf(['Eating.Below', 'Eating.Order']), srow(label('Eating.Tags'), foodTagChips(), true),
      rowsOf(['Eating.Never', 'Eating.LeaveDishes', 'Eating.HotPot', 'Eating.CookForHerself']),
      put(el('div', 'cmp-gaph'), heading(say('rightNow'))), mealPreview(), soft(say('eatNote')));
  }

  function foodTagChips() {
    var chosen = ids('Eating.Tags');
    var chips = el('span', 'ex-chips');

    (view().foodTags || []).forEach(function (tag) {
      chips.appendChild(put(button('ex-chip' + (chosen.indexOf(tag) >= 0 ? ' on' : ''), null, 'tagflip', tag), tagDot(tag), text(tagOf(tag).name)));
    });

    return chips;
  }

  function flipFoodTag(tag) {
    var chosen = ids('Eating.Tags');
    var next = chosen.indexOf(tag) >= 0 ? chosen.filter(function (other) { return other !== tag; }) : chosen.concat([tag]);

    setValue('Eating.Tags', next.join(','));
  }

  function mealPreview() {
    var meal = view().meal;
    var preview = el('div', 'cmp-preview');

    if (!meal) return put(preview, el('div', '', say('twoSentences', say('mealNone'), isOn('Eating.CookForHerself') ? say('mealCookOwn') : say('mealWait'))));

    return put(preview, picture(meal.icon),
      put(el('div'), put(el('div'), sayWith('mealNext', el('b', '', meal.name), text(meal.from))), soft(say('mealGain', meal.sat, meal.worth))));
  }

  function sleepBox() {
    return nodes(heading(say('sleep')), rowsOf(SLEEP), soft(say('sleepNote')));
  }

  function pastimeBox() {
    return nodes(heading(say('pastimes')), rowsOf(PASTIMES), soft(say('pastimesNote')));
  }

  function moveInBox() {
    var when = value('MoveIn.When');
    var saveNote = view().saveNote;
    var rule = when === 'FromStart' ? text(say('moveInStart'))
      : sayWith(when === 'AfterNeighborQuest' ? 'moveInQuest' : 'moveInAfter', el('b', '', say('endingGirl')), el('b', '', say('endingCompanion')));

    return nodes(heading(say('moveIn')), choiceButtons('MoveIn.When', rowOf('MoveIn.When').choices || [], 'ch.MoveIn.When.'),
      put(el('div'), rule),
      saveNote ? put(el('div', 'cmp-preview'), put(el('div'), el('b', '', say('thisSave')), text(' ' + saveNote))) : null,
      view().canAskMoveIn ? button('ex-go', say('askMoveIn'), 'movein') : null);
  }

  // ---------- Settings ----------

  function fillSettings(pg) {
    var v = view();
    var bagJob = jobOf(BAGS_JOB);
    var bagItems = v.bags.map(function (bag) {
      var place = (v.places || {})[bag.item];

      return [bag, itemOf(bag.item), place, place && place.missingTag ? tagOf(place.missingTag) : null];
    });
    var uses = (v.coverage || []).map(function (use) { return [use, tagOf(use.tag), storagesWithTag(use.tag)]; });

    blocks(pg.cols[0], [boxBlock('where', boxKey(['Storage.NoRoom'], bagJob ? bagJob.name : ''), whereBox), boxBlock('cover', uses, coverageBox)]);
    blocks(pg.cols[1], [boxBlock('bags', bagItems, bagsBox)]);
    blocks(pg.cols[2], [boxBlock('panel', boxKey(PANEL.concat(['Panel.Hotkey']), state.isListening), panelBox), boxBlock('toasts', boxKey(TOASTS), toastBox),
      boxBlock('uninstall', boxKey(['Uninstall.UninstallPrep']), uninstallBox)]);
  }

  function whereBox() {
    var noRoom = value('Storage.NoRoom');
    var bagJob = jobOf(BAGS_JOB);
    var after = noRoom === 'ShoppingBag'
      ? sayWith('noRoomNote.ShoppingBag', el('b', '', bagJob ? bagJob.name : ''))
      : text(say('noRoomNote.' + noRoom));

    return nodes(heading(say('whereTitle')), put(el('div'), sayWith('whereRule', el('b', '', say('tagged')))), settingRow('Storage.NoRoom'),
      put(el('div', 'ex-soft'), after));
  }

  function coverageBox() {
    var table = el('div', 'cmp-cov');

    (view().coverage || []).forEach(function (use) { table.appendChild(coverageRow(use)); });

    return nodes(heading(say('covTitle')), table, soft(say('covNote')));
  }

  // A tag, who fills it, and each storage that has it with how full it is.
  function coverageRow(use) {
    var storages = storagesWithTag(use.tag);
    var used = storages.reduce(function (sum, s) { return sum + s.used; }, 0);
    var cap = storages.reduce(function (sum, s) { return sum + s.cap; }, 0);
    var fill = !storages.length ? 'none' : cap && used / cap >= FULL_AT ? 'full' : 'ok';
    var row = put(el('div', 'cmp-use'), put(el('div', 'cmp-line'), put(el('span', 'cmp-tag'), tagDot(use.tag), text(tagOf(use.tag).name)),
      el('span', 'ex-gap'), storages.length ? el('span', 'ex-soft', used + '/' + cap) : null, pill(COVERAGE_PILL[fill], say('cov.' + fill))),
      put(el('div', 'ex-soft'), text(say('covWho') + ': ' + joinAnd(use.who))));

    storages.forEach(function (storage) {
      row.appendChild(put(el('div', 'cmp-store'), picture(storage.icon), el('span', 'w', storage.name), bar(storage.cap ? storage.used / storage.cap : 1),
        el('span', 'ex-soft', storage.used + '/' + storage.cap)));
    });

    return row;
  }

  function bagsBox() {
    var bags = view().bags;
    var list = el('div', 'cmp-bags');

    bags.forEach(function (bag) { list.appendChild(bagRow(bag)); });

    // The button comes first, so a long list doesn't push it out of sight
    return nodes(heading(say('bagsTitle'), say('bagsWhere')), button('ex-go', say('bagsAsk'), 'ask', 'bags', bags.length > 0),
      bags.length ? list : el('div', 'ex-soft', say('bagsNone')));
  }

  function bagRow(bag) {
    var item = itemOf(bag.item);
    var place = (view().places || {})[bag.item];
    // With no tag to name (its storage is full, or where it goes is unknown), the line just says it stays.
    var goes = place && place.storage ? el('small', 'ex-good', say('bagGoes', place.storage))
      : el('small', 'ex-warn', place && place.missingTag ? say('bagStays', tagOf(place.missingTag).name) : say('bagStaysHere'));

    return put(el('div', 'ex-row'), picture(item.icon), put(el('div', 'w'), put(el('div', 'cmp-line'), el('b', '', say('itemCount', item.name, bag.count)),
      el('span', 'ex-soft', say('box', bag.box))), bag.why ? el('small', '', bag.why) : null, goes));
  }

  function toastBox() {
    return nodes(heading(say('toastsTitle')), rowsOf(TOASTS));
  }

  function panelBox() {
    var key = value('Panel.Hotkey');
    var isSet = key !== '' && key !== 'None';
    var shown = state.isListening ? keyBox() : el('span', 'cmp-kbd', isSet ? key : say('notSet'));

    return nodes(heading(say('panelTitle')),
      srow(label('Panel.Hotkey'), nodes(shown, button('ex-btn', say('setKey'), 'keyset'), isSet ? button('ex-btn', say('clearKey'), 'choose', 'Panel.Hotkey|None') : null)),
      rowsOf(PANEL), soft(say('panelNote')));
  }

  // While Set listens, the key box is a read-only text box: it takes the keyboard, so the game's keys wait, and the
  // next key pressed in it becomes the hotkey.
  function keyBox() {
    var input = el('input', 'ex-in');

    input.setAttribute('data-field', 'key');
    input.setAttribute('readonly', 'readonly');
    input.value = say('pressKey');

    return input;
  }

  function listenForKey() {
    state.isListening = true;
    render();
  }

  function focusKeyBox() {
    if (!state.isListening) return;

    var input = find(ui.root.querySelectorAll('input'), function (node) { return fieldOf(node) === 'key'; });

    if (input && input.focus && document.activeElement !== input) input.focus();
  }

  // KeyJ is J, Digit1 is Alpha1, Numpad1 is Keypad1, as Unity names them. Escape stops listening; a key Unity has no
  // name for here is ignored and Set keeps listening.
  function takeKey(e) {
    var code = String(e.code || '');
    var name = /^Key[A-Z]$/.test(code) ? code.slice(3)
      : /^Digit\d$/.test(code) ? 'Alpha' + code.slice(5)
      : /^Numpad\d$/.test(code) ? 'Keypad' + code.slice(6)
      : /^F\d{1,2}$/.test(code) && Number(code.slice(1)) <= 15 ? code
      : KEY_NAMES[code] || '';

    if (e.preventDefault) e.preventDefault();
    if (e.stopPropagation) e.stopPropagation();

    if (code !== 'Escape' && !name) return;

    state.isListening = false;

    if (e.target.blur) e.target.blur();

    stopTyping();

    if (name) setValue('Panel.Hotkey', name);
    else render();
  }

  function uninstallBox() {
    var isPrepped = isOn('Uninstall.UninstallPrep');
    var steps = put(el('ol'), el('li', '', say('uninstall1')), el('li', '', say('uninstall2')), el('li', '', say('uninstall3')));

    return nodes(heading(say('uninstallTitle')), settingRow('Uninstall.UninstallPrep'),
      isPrepped ? el('b', 'ex-good', say('uninstallOn')) : null, isPrepped ? el('div', '', say('uninstallLeft')) : null,
      el('div', '', say('uninstallHow')), steps, soft(say('uninstallKeep')));
  }

  // ---------- item picker ----------

  function openPicker(name) {
    var word = rowOf(name).picker;

    if (!word) return;

    state.picker = { setting: name, word: word, list: null, search: '' };
    send('items|' + word);
    render();
  }

  function closePicker() {
    if (!state.picker) return;

    state.picker = null;
    stopTyping();
  }

  // The picker sits over the window. It is built when it opens; after that only its list changes, so the search box
  // keeps the cursor and what was typed.
  function renderPicker() {
    var picker = state.picker;

    if (ui.pickFor === picker) {
      if (picker) fillPickList();

      return;
    }

    if (ui.pick) ui.pick.remove();
    if (ui.pickWatch) ui.pickWatch.stop();

    ui.pickFor = picker;
    ui.pick = null;
    ui.pickList = null;
    ui.pickWatch = null;

    if (!picker) return;

    var search = el('input');

    search.setAttribute('data-field', 'search');
    search.setAttribute('placeholder', say('search'));
    ui.pickList = scroller('cmp-picks');
    ui.pickSay = el('div', 'ex-note');
    ui.pick = put(el('div', 'cmp-pick'), put(el('div', 'cmp-pickb'),
      put(el('div', 'cmp-line'), el('div', 'ex-title', say('pick.' + picker.word)), el('span', 'ex-gap'), button('ex-x', '\u00d7', 'pickclose')),
      put(el('div', 'ex-find'), search), ui.pickSay, ui.pickList));
    ui.win.appendChild(ui.pick);
    ui.pickWatch = growing(ui.pickList, 'pick', function () { return found().length; });
    fillPickList();
  }

  function found() {
    var picker = state.picker;
    var wanted = picker ? picker.search.toLowerCase() : '';

    return ((picker && picker.list) || []).filter(function (item) { return item.name.toLowerCase().indexOf(wanted) >= 0; });
  }

  function fillPickList() {
    var picker = state.picker;

    if (!picker || !ui || !ui.pickList) return;

    var chosen = pickedIds(picker.setting);
    var shown = found();

    look().text(ui.pickSay, picker.list ? say('pickNone') : say('pickLoading'));
    look().show(ui.pickSay, !shown.length);
    blocks(ui.pickList, shown.slice(0, ui.limits.pick).map(function (item) {
      var isChosen = chosen.indexOf(item.id) >= 0;

      return {
        id: item.id, cls: 'ex-row' + (isChosen ? ' have' : ' act'), act: isChosen ? null : 'pickitem', args: item.id, key: [item, isChosen],
        make: function () { return nodes(picture(item.icon), put(el('div', 'w'), el('b', '', item.name), isChosen ? el('small', '', say('pickHave')) : null)); }
      };
    }));
  }

  function pickedIds(name) {
    return rowOf(name).kind === 'Counts' ? counts(name).map(function (pair) { return pair[0]; }) : ids(name);
  }

  // A new keep-in-stock row starts at 1.
  function pickItem(id) {
    var name = state.picker.setting;
    var item = find(state.picker.list || [], function (entry) { return entry.id === id; });

    if (item && view()) view().items[id] = { name: item.name, icon: item.icon };

    closePicker();

    if (rowOf(name).kind === 'Counts') setValue(name, writeCounts(counts(name).concat([[id, 1]])));
    else setValue(name, ids(name).concat([id]).join(','));
  }

  // ---------- click menu ----------

  function drawMenu() {
    if (!menuRoot || !state.menu || !view()) return;

    var v = view();
    var her = v.her;
    var key = JSON.stringify([state.menu, state.menuAt, state.menuRows || v.menu, her.name, her.doing, her.where, her.model,
      her.pausedFor, v.models, state.menu === 'cook' ? [v.cook, v.dishesTo, v.cookLevel, v.items] : null]);

    // The menu is drawn again only when something it shows changed, since placing it on screen measures it.
    if (key === state.menuKey && menuRoot.firstChild) return;

    state.menuKey = key;

    var at = menuPlace();

    menuRoot.textContent = '';
    placeOnScreen(clickMenu(), at.left, at.top, at.height);

    if (state.menu === 'cook') placeOnScreen(cookMenu(), at.cookLeft, at.top, at.height);
  }

  // Puts a menu at its spot, then moves it up if its bottom would go past the bottom of the screen.
  function placeOnScreen(node, left, top, screenHeight) {
    menuRoot.appendChild(styled(node, { left: left + 'px', top: top + 'px' }));

    var lowestTop = screenHeight - EDGE - node.offsetHeight;

    if (top > lowestTop) node.style.top = Math.max(EDGE, lowestTop) + 'px';
  }

  // Where the menu goes: at the click, kept on screen, with Cook a Meal beside it on whichever side has room. The
  // plugin sends the click as a share of the screen (0 to 1 from the top left).
  function menuPlace() {
    var zoom = Number(menuRoot.style.zoom) || 1;
    var width = (window.innerWidth || SCREEN.width) / zoom;
    var height = (window.innerHeight || SCREEN.height) / zoom;
    var left = Math.max(EDGE, Math.min(state.menuAt.x * width, width - MENU_WIDTH - EDGE));
    var top = Math.max(EDGE, state.menuAt.y * height);
    var cookLeft = left + MENU_WIDTH + EDGE + COOK_WIDTH <= width ? left + MENU_WIDTH + EDGE : Math.max(EDGE, left - COOK_WIDTH - EDGE);

    return { left: left, top: top, cookLeft: cookLeft, height: height };
  }

  function clickMenu() {
    var her = view().her;
    var rows = state.menuRows || view().menu;
    var bags = rows.bags || 0;
    var low = (rows.low || []).map(function (entry) { return itemOf(entry.id).name; });

    return put(el('div', 'cmp-cm'),
      put(el('div', 'cmp-cmh'), face('cmp-face', currentModel().pic),
        put(el('div', 'w'), el('b', '', her.name), el('small', '', say('herDoingWhere', her.doing, her.where)))),
      menuRow('cookmenu', null, picture(jobIcon(COOK_JOB)), say('cookMeal'), say('cookMealSub'), true),
      rows.repair ? menuRow('ask', 'repair', picture(jobIcon(REPAIR_JOB)), say('repairNow'), rows.repair) : null,
      rows.harvest ? menuRow('ask', 'harvest', picture(jobIcon(HARVEST_JOB)), say('harvestNow'), rows.harvest) : null,
      low.length ? menuRow('ask', 'craft', picture(jobIcon(CRAFT_JOB)), say('craftLow'), say('craftLowSub', joinAnd(low))) : null,
      bags > 0 ? menuRow('ask', 'bags', picture(jobIcon(BAGS_JOB)), say('bagsAway'), say('bagsCount', bags)) : null,
      el('div', 'cmp-navl'),
      isPaused() ? menuRow('resume', null, icon('heart'), say('backToWork'), say('backSub'))
        : menuRow('pause', 'UntilISay', icon('heart'), say('takeBreak'), say('breakSub')),
      menuRow('open', null, icon('sliders'), say('openPanel'), say('openSub')));
  }

  function menuRow(action, args, picture, title, sub, hasArrow) {
    var row = button('cmp-mi' + (hasArrow && state.menu === 'cook' ? ' on' : ''), null, action, args);

    return put(row, picture, put(el('span', 'w'), el('b', '', title), sub ? el('small', '', sub) : null), hasArrow ? el('span', 'ex-soft', '\u203a') : null);
  }

  function cookMenu() {
    var v = view();
    var sub = v.dishesTo ? say('cookSub', v.dishesTo, tagOf(DISHES_TAG).name) : say('cookSubBag');

    return put(el('div', 'cmp-cook'),
      put(el('div', 'cmp-line'), put(el('div', 'w'), el('div', 'ex-title', say('cookMeal')), soft(sub)), button('ex-x', '\u00d7', 'menuclose')),
      put.apply(null, [el('div', 'cmp-opts')].concat(v.cook.map(cookCard))),
      put(el('div', 'cmp-line ex-soft'), el('span', '', say('cookFoot', v.cookLevel)), el('span', 'ex-gap'), el('span', '', say('tiesCheaper'))));
  }

  function cookCard(option) {
    var color = STAT_COLOR[option.stat] || '#ffc933';
    var kind = styled(el('div', 'kind', say('kind.' + option.stat)), { color: color });

    if (!option.dish) return put(el('div', 'cmp-opt none'), kind, soft(say('cookNothing')));

    var others = el('div', 'oth');
    var parts = el('div', 'ing');

    Object.keys(option.others).forEach(function (stat) {
      var gain = option.others[stat];

      put(others, put(el('span', '', statWord(stat) + ' '), styled(el('b', '', (gain > 0 ? '+' : '') + gain), { color: STAT_COLOR[stat] || '' })));
    });

    if (!others.children.length) others.appendChild(el('span', '', say('nothingElse')));

    option.parts.forEach(function (part) {
      put(parts, put(el('div'), picture(part.icon), el('span', 'w', part.count > 1 ? say('itemCount', part.name, part.count) : part.name),
        el('span', 'ex-soft', part.from)));
    });

    return put(button('cmp-opt', null, 'cook', option.stat), kind,
      put(el('div', 'main'), picture(option.icon), put(el('div', 'w'), el('b', '', option.dish), el('small', '', say('onThe', duration(option.minutes), option.station))),
        put(styled(el('div', 'big', '+' + option.gain), { color: color }), el('small', '', statWord(option.stat)))),
      others, parts,
      option.nearDish ? put(el('div', 'short'), oneShortLine(option)) : null);
  }

  function oneShortLine(option) {
    var needs = option.nearCount > 1 ? say('itemCount', option.nearNeeds, option.nearCount) : option.nearNeeds;

    return sayWith('oneShort', el('b', '', option.nearDish), text(String(option.nearGain)), text(needs));
  }

  function hideMenu() {
    state.menu = null;

    if (menuRoot) {
      menuRoot.textContent = '';
      menuRoot.style.display = 'none';
    }
  }

  // ---------- what the plugin calls ----------

  function show(data) {
    state.view = data;

    if (state.menu && data && data.menu) state.menuRows = data.menu;

    if (ui && state.isOpen && ui.words !== shownWords()) {
      build();
      ui.root.style.display = 'flex';
    }

    render();
    drawMenu();
    showHudState();
  }

  function open(tab) {
    build();
    hideMenu();
    state.isOpen = true;
    state.isTyping = false;
    state.isListening = false;

    if (tab) state.tab = tab;

    closePicker();
    ui.root.style.display = 'flex';
    render();
  }

  function close() {
    state.isOpen = false;
    state.isListening = false;
    closePicker();
    stopTyping();
    hideMenu();

    if (ui) ui.root.style.display = 'none';
  }

  // The click menu at the click, as a share of the screen. The panel shuts while it is up.
  function menu(rows, x, y) {
    if (state.isOpen) close();

    buildMenu();
    state.menuRows = rows;
    state.menuAt = { x: Number(x) || 0, y: Number(y) || 0 };
    state.menu = 'main';
    menuRoot.style.display = 'block';
    drawMenu();
  }

  // Whether a game with her home is loaded, whether the HUD button and its count are shown, and the hotkey's name
  // ('' or 'None' for none).
  function live(isLive, showButton, showBadge, key) {
    state.isLive = !!isLive;
    state.showButton = showButton !== false;
    state.showBadge = showBadge !== false;
    state.key = key && key !== 'None' ? String(key) : '';
    showHudState();
  }

  // The count on the HUD button: what needs the player.
  function badge(count) {
    state.badge = Math.max(0, count | 0);
    showHudState();
  }

  // The list a + Add button asked for. A list for a picker that has since closed is dropped.
  function items(picker, list) {
    if (!state.picker || state.picker.word !== picker) return;

    state.picker.list = list || [];
    fillPickList();
  }

  // ---------- HUD button ----------

  // The Toolkit's page API (window.ExiledToolkit). The game can run its script after this one, so this stays null
  // until it has; the HUD button and the messages to the plugin start then.
  var etk = null;
  var hudButton = null;
  // What the button was last told, so it is told again only when something changed.
  var shownHud = { shown: null, key: null, badge: null, words: null };

  function startWithToolkit(api) {
    etk = api;

    // A window drawn before the Toolkit arrived gets its style and its size now.
    if (ui) {
      addStyle();
      sizeWindow();
    }

    hudButton = etk.addHudButton({
      id: HUD_CLASS, order: DOCK_ORDER, icon: PATHS.heart, title: say('title'), badgeClass: 'cmp-hud-badge', shown: false,
      onClick: function () { send('toggle'); }
    });
    shownHud = { shown: null, key: null, badge: null, words: null };
    showHudState();
    send('ready');
  }

  // Shown only in a game where she lives and only while Show the button is on; the count only while Show a count is on.
  function showHudState() {
    if (!hudButton) return;

    var shown = state.isLive && state.showButton;
    var count = state.showBadge ? state.badge : 0;
    // The plugin sends the words again before every call, so they are compared by their text.
    var currentWords = say('title') + '\n' + say('tip');

    if (shownHud.shown === shown && shownHud.key === state.key && shownHud.badge === count && shownHud.words === currentWords) return;

    shownHud = { shown: shown, key: state.key, badge: count, words: currentWords };
    hudButton.update({ shown: shown, key: state.key, badge: count, title: say('title'), tip: say('tip') });
  }

  window.__slcompanionship = { show: show, open: open, close: close, menu: menu, live: live, badge: badge, items: items };
  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(startWithToolkit);
})();
