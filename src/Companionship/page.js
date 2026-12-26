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
  var SCREEN = { width: 1920, height: 1080 };

  var PATHS = {
    heart: 'M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z',
    bag: 'M20 6h-4V4c0-1.11-.89-2-2-2h-4c-1.11 0-2 .89-2 2v2H4c-1.11 0-1.99.89-1.99 2L2 19c0 1.11.89 2 2 2h16c1.11 0 2-.89 2-2V8c0-1.11-.89-2-2-2zm-6 0h-4V4h4v2z',
    sliders: 'M3 17v2h6v-2H3zM3 5v2h10V5H3zm10 16v-2h8v-2h-8v-2h-2v6h2zM7 9v2H3v2h4v2h2V9H7zm14 4v-2H11v2h10zm-6-4h2V7h4V5h-4V3h-2v6z',
    person: 'M12 12c2.21 0 4-1.79 4-4s-1.79-4-4-4-4 1.79-4 4 1.79 4 4 4zm0 2c-2.67 0-8 1.34-8 4v2h16v-2c0-2.66-5.33-4-8-4z'
  };

  var PRIORITIES = ['Low', 'Normal', 'High'];
  var PAUSES = ['TwoHours', 'Tomorrow', 'UntilISay'];
  var STAT_COLOR = { Satiety: 'var(--sat)', Stamina: 'var(--sta)', Morale: 'var(--mor)', Life: 'var(--life)' };
  var PILLS = { now: ['p-now', 'pill.now'], skip: ['p-dim', 'pill.skip'], wait: ['p-warn', 'pill.wait'] };
  var COVERAGE_PILL = { ok: 'p-good', full: 'p-warn', none: 'p-bad' };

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
    isStale: false,
    isListening: false,
    picker: null,
    menu: null,
    menuRows: null,
    menuAt: { x: 0, y: 0 },
    bodyKey: null,
    menuKey: null
  };
  var ui = null;
  var menuRoot = null;

  // Clicks that only change what the window shows; everything else goes to the plugin.
  var LOCAL = {
    tab: function (id) { showTab(id); },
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

    return tags[id] || { name: '#' + id, color: 'var(--t3)' };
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

  function scrollBox(className, name, css) {
    var node = el('div', className ? 'scroll ' + className : 'scroll');

    node.setAttribute('data-scroll', name);

    return css ? styled(node, css) : node;
  }

  function box(title, right, css) {
    var node = el('div', 'box');

    if (css) styled(node, css);
    if (title) node.appendChild(section(title, right));

    return node;
  }

  function section(title, right, css) {
    var head = el('div', 'sect', title);

    if (right != null) head.appendChild(el('span', 'r', String(right)));

    return css ? styled(head, css) : head;
  }

  function note(words, css) {
    var node = el('div', 'small muted', words);

    return css ? styled(node, css) : node;
  }

  function toggle(isOnNow, action, args, isBig) {
    return button('tog' + (isBig ? ' big' : '') + (isOnNow ? ' on' : ''), null, action, args);
  }

  function pill(className, words) {
    return el('span', 'pill ' + className, words);
  }

  function tagDot(tag) {
    return styled(el('i', 'tagdot'), { background: tagOf(tag).color });
  }

  function bar(fraction, color) {
    var fill = styled(el('i'), { width: Math.max(0, Math.min(100, Math.round(fraction * 100))) + '%', background: color });

    return put(el('span', 'bar'), fill);
  }

  function srow(label, control, css) {
    var row = put(el('div', 'srow'), el('span', 'k', label), put(el('span', 'v'), control));

    return css ? styled(row, css) : row;
  }

  // A row whose control is too wide to sit beside its label.
  function stackRow(label, control) {
    return put(el('div', 'srow stack'), el('span', 'k', label), put(el('span', 'v'), control));
  }

  function nodes() {
    var fragment = document.createDocumentFragment();

    for (var i = 0; i < arguments.length; i++) {
      if (arguments[i]) fragment.appendChild(arguments[i]);
    }

    return fragment;
  }

  // ---------- style ----------

  var CSS = [
    '.cmp{--ac:#FFC83A;--tx:#f0e8d8;--t2:#cbbfa8;--t3:#a89a82;--t4:#7a6e5a;--ln:rgba(220,188,120,.20);--ls:rgba(220,188,120,.11);--cf:rgba(70,58,44,.55);--gr:#8cc56a;--rd:#e57373;--or:#ffa726;--sat:#E8A33D;--sta:#5FB8D8;--mor:#c9a4ff;--life:#e57373;font-family:"Microsoft YaHei",sans-serif;font-size:14px;color:var(--tx);user-select:none}',
    '.cmp *{box-sizing:border-box}',
    '.cmp button{font:inherit}',
    '#cmp-root{position:fixed;inset:0;z-index:2147483000;display:none;align-items:center;justify-content:center;background:rgba(0,0,0,.45)}',
    '#cmp-menu{position:fixed;inset:0;z-index:2147483001;display:none}',
    '.cmp .win{ position: relative; width: min(1580px,96vw); height: min(920px,92vh); display: flex; flex-direction: column; padding: 20px 24px 12px; border: 1px solid rgba(220,188,120,.28); border-radius: 4px; background: radial-gradient(ellipse at 15% 0%, rgba(150,100,40,.30), transparent 55%), linear-gradient(180deg, #3a3129 0%, #2b241d 55%, #241e18 100%); box-shadow: 0 18px 60px rgba(0,0,0,.7), inset 0 1px 0 rgba(255,220,150,.08); }',
    '.cmp .win::before{ content: ""; position: absolute; left: 24px; right: 24px; top: 0; height: 2px; background: linear-gradient(90deg, transparent, var(--ac), transparent); opacity: .75; }',
    '.cmp .whd{ display: flex; align-items: center; gap: 14px; padding-bottom: 12px; border-bottom: 1px solid var(--ln); }',
    '.cmp .face{ width: 50px; height: 50px; flex: none; border-radius: 4px; background: #2b241d center 8%/170% no-repeat; border: 1px solid rgba(255,200,58,.45); box-shadow: 0 2px 8px rgba(0,0,0,.4); }',
    '.cmp .ttl{ font-size: 26px; letter-spacing: 6px; text-transform: uppercase; color: #fff; font-weight: 700; line-height: 1.1; text-shadow: 0 2px 6px rgba(0,0,0,.5); }',
    '.cmp .ttl small{ display: block; font-size: 14px; letter-spacing: 0; text-transform: none; color: var(--t3); font-weight: 400; margin-top: 4px; text-shadow: none; }',
    '.cmp .ttl small b{ color: var(--ac); font-weight: 400; }',
    '.cmp .tabs{ margin-left: auto; display: flex; gap: 6px; }',
    '.cmp .tab{ position: relative; display: flex; align-items: center; gap: 7px; padding: 8px 15px; border: 1px solid var(--ln); border-radius: 3px; background: rgba(0,0,0,.18); color: var(--t2); font-size: 15px; cursor: pointer; white-space: nowrap; }',
    '.cmp .tab:hover{ color: #fff; border-color: rgba(255,200,58,.45); }',
    '.cmp .tab.on{ color: var(--ac); border-color: var(--ac); background: rgba(255,200,58,.13); box-shadow: var(--glow); font-weight: 700; }',
    '.cmp .tab .dot{ width: 7px; height: 7px; border-radius: 50%; background: var(--gr); flex: none; }',
    '.cmp .tab .dot.off{ background: var(--t4); }',
    '.cmp .tab .cnt{ font-size: 12px; color: var(--t3); font-weight: 400; }',
    '.cmp .tab .n{ position: absolute; top: -9px; right: -9px; min-width: 20px; height: 20px; padding: 0 6px; border-radius: 10px; background: #d84a3a; color: #fff; font-size: 12px; font-weight: 700; line-height: 20px; text-align: center; }',
    '.cmp .x{ width: 36px; height: 36px; flex: none; padding: 0; border: 1px solid var(--ln); border-radius: 3px; background: rgba(0,0,0,.18); color: var(--t3); font-size: 20px; line-height: 32px; cursor: pointer; }',
    '.cmp .x:hover{ color: #fff; border-color: var(--ac); }',
    '.cmp .wbody{ flex: 1; min-height: 0; display: flex; gap: 18px; padding-top: 14px; }',
    '.cmp .wfoot{ display: flex; align-items: center; gap: 16px; margin-top: 10px; padding-top: 9px; border-top: 1px solid var(--ln); color: var(--t3); font-size: 13px; }',
    '.cmp .wfoot .sp{ flex: 1; }',
    '.cmp .kbd{ display: inline-block; font-family: Consolas, monospace; font-size: 13px; color: var(--tx); border: 1px solid var(--ln); border-bottom-width: 2px; border-radius: 3px; padding: 0 6px; background: rgba(0,0,0,.25); }',
    '.cmp .col{ min-height: 0; display: flex; flex-direction: column; gap: 10px; }',
    '.cmp .box{ padding: 12px 14px; border: 1px solid var(--ls); border-radius: 3px; background: rgba(0,0,0,.18); }',
    '.cmp .scroll{ min-height: 0; overflow-y: auto; padding-right: 6px; }',
    '.cmp .scroll::-webkit-scrollbar{ width: 6px; }',
    '.cmp .scroll::-webkit-scrollbar-thumb{ background: rgba(255,200,58,.35); border-radius: 3px; }',
    '.cmp .sect{ display: flex; align-items: center; gap: 10px; font-size: 14px; font-weight: 700; letter-spacing: 3px; text-transform: uppercase; color: var(--ac); margin: 2px 0 8px; }',
    '.cmp .sect::before{ content: ""; width: 4px; height: 15px; background: var(--ac); flex: none; border-radius: 1px; }',
    '.cmp .sect::after{ content: ""; flex: 1; height: 1px; background: linear-gradient(90deg, var(--ln), transparent); order: 1; }',
    '.cmp .sect .r{ order: 2; letter-spacing: 0; text-transform: none; font-weight: 400; font-size: 13px; color: var(--t3); }',
    '.cmp .muted{ color: var(--t3); }',
    '.cmp .small{ font-size: 12px; }',
    '.cmp .btn{ display: inline-flex; align-items: center; justify-content: center; gap: 6px; padding: 7px 13px; border: 1px solid var(--ln); border-radius: 3px; background: linear-gradient(180deg, rgba(92,78,60,.9), rgba(66,55,42,.92)); color: var(--tx); font-size: 14px; cursor: pointer; white-space: nowrap; }',
    '.cmp .btn:hover:not(:disabled){ border-color: var(--ac); color: #fff; }',
    '.cmp .btn:disabled{ opacity: .4; cursor: default; }',
    '.cmp .btn.sm{ padding: 3px 9px; font-size: 12px; }',
    '.cmp .btn.gold{ background: linear-gradient(180deg, #ffd25a, #e8a91c); border-color: #ffd25a; color: #2a1f10; font-weight: 700; }',
    '.cmp .btn.gold:hover:not(:disabled){ color: #000; box-shadow: var(--glow); }',
    '.cmp .btn.ghost{ background: none; border-color: transparent; color: var(--ac); padding-left: 0; padding-right: 0; }',
    '.cmp .btn img{ width: 16px; height: 16px; object-fit: contain; }',
    '.cmp .seg{ display: inline-flex; border: 1px solid var(--ln); border-radius: 3px; overflow: hidden; flex: none; }',
    '.cmp .sg{ padding: 5px 12px; border: none; border-right: 1px solid var(--ls); background: rgba(0,0,0,.18); color: var(--t2); font-size: 13px; cursor: pointer; white-space: nowrap; }',
    '.cmp .sg:last-child{ border-right: none; }',
    '.cmp .sg:hover{ color: #fff; }',
    '.cmp .sg.on{ background: var(--ac); color: #2a1f10; font-weight: 700; }',
    '.cmp .tog{ width: 40px; height: 22px; padding: 0; border-radius: 11px; background: rgba(0,0,0,.35); border: 1px solid var(--ln); position: relative; flex: none; cursor: pointer; }',
    '.cmp .tog::after{ content: ""; position: absolute; top: 3px; left: 3px; width: 14px; height: 14px; border-radius: 50%; background: var(--t4); transition: left .15s; }',
    '.cmp .tog.on{ background: rgba(255,200,58,.3); border-color: var(--ac); }',
    '.cmp .tog.on::after{ left: 21px; background: var(--ac); }',
    '.cmp .tog.big{ width: 52px; height: 28px; border-radius: 14px; }',
    '.cmp .tog.big::after{ width: 20px; height: 20px; }',
    '.cmp .tog.big.on::after{ left: 27px; }',
    '.cmp .stepper{ display: inline-flex; align-items: center; border: 1px solid var(--ln); border-radius: 3px; overflow: hidden; font-size: 13px; flex: none; }',
    '.cmp .stp{ padding: 3px 9px; color: var(--t3); background: rgba(0,0,0,.2); border: none; cursor: pointer; }',
    '.cmp .stp:hover{ color: var(--ac); }',
    '.cmp .stepper b{ padding: 3px 8px; color: var(--ac); font-weight: 700; min-width: 34px; text-align: center; }',
    '.cmp .chip{ display: inline-flex; align-items: center; gap: 6px; padding: 3px 10px; border-radius: 3px; background: rgba(0,0,0,.2); border: 1px solid var(--ln); color: var(--t2); font-size: 13px; white-space: nowrap; cursor: pointer; }',
    '.cmp .chip:hover{ border-color: rgba(255,200,58,.6); color: #fff; }',
    '.cmp .chip.on{ border-color: var(--ac); color: var(--ac); background: rgba(255,200,58,.12); }',
    '.cmp .chip.add{ border-style: dashed; color: var(--t3); background: none; }',
    '.cmp .chip img{ width: 18px; height: 18px; object-fit: contain; }',
    '.cmp .chip .x2{ color: var(--t4); margin-left: 2px; }',
    '.cmp .chip .x2:hover{ color: var(--rd); }',
    '.cmp .chips{ display: flex; gap: 6px; flex-wrap: wrap; }',
    '.cmp .tagdot{ width: 9px; height: 9px; border-radius: 2px; flex: none; display: inline-block; }',
    '.cmp .pill{ display: inline-block; flex: none; padding: 2px 9px; border-radius: 10px; font-size: 12px; white-space: nowrap; background: rgba(255,255,255,.08); color: var(--t2); }',
    '.cmp .p-now{ background: var(--ac); color: #2a1f10; font-weight: 700; }',
    '.cmp .p-good{ background: rgba(140,197,106,.18); color: var(--gr); }',
    '.cmp .p-warn{ background: rgba(255,167,38,.18); color: var(--or); }',
    '.cmp .p-bad{ background: rgba(229,115,115,.22); color: var(--rd); }',
    '.cmp .p-dim{ background: rgba(255,255,255,.05); color: var(--t4); }',
    '.cmp .bar{ display: inline-block; width: 100%; height: 7px; border-radius: 4px; background: rgba(0,0,0,.4); overflow: hidden; }',
    '.cmp .bar i{ display: block; height: 100%; }',
    '.cmp .herc{ display: flex; gap: 14px; }',
    '.cmp .herc .pic{ width: 92px; height: 120px; flex: none; border-radius: 3px; border: 1px solid var(--ln); background: #2b241d center 6%/160% no-repeat; }',
    '.cmp .herc .lines{ flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 6px; font-size: 14px; }',
    '.cmp .herc .lines > div:not(.stats){ display: flex; }',
    '.cmp .herc .lines div span{ color: var(--t3); display: inline-block; width: 48px; flex: none; }',
    '.cmp .stats{ display: grid; grid-template-columns: 74px 1fr 34px; gap: 7px 10px; align-items: center; font-size: 13px; margin-top: 4px; }',
    '.cmp .stats b{ text-align: right; font-weight: 400; color: var(--t2); }',
    '.cmp .pause{ display: flex; flex-direction: column; gap: 8px; }',
    '.cmp .pause .seg{ align-self: flex-start; }',
    '.cmp .seg.rows{ display: flex; flex-direction: column; }',
    '.cmp .seg.rows .sg{ border-left: 0; border-right: 0; text-align: left; }',
    '.cmp .seg.rows .sg + .sg{ border-top: 1px solid var(--ln); }',
    '.cmp .paused{ padding: 9px 12px; border-radius: 3px; background: rgba(255,167,38,.14); border: 1px solid rgba(255,167,38,.45); color: var(--or); display: flex; align-items: center; gap: 10px; font-size: 13px; }',
    '.cmp .paused .btn{ margin-left: auto; }',
    '.cmp .plan{ display: flex; flex-direction: column; gap: 5px; }',
    '.cmp .prow{ position: relative; display: flex; align-items: center; gap: 12px; padding: 7px 12px; border-radius: 3px; background: var(--cf); min-height: 46px; }',
    '.cmp .prow:hover{ background: rgba(92,76,56,.7); }',
    '.cmp .prow img.ic{ width: 28px; height: 28px; object-fit: contain; flex: none; }',
    '.cmp .prow .w{ flex: 1; min-width: 0; }',
    '.cmp .prow .w b{ display: block; font-weight: 400; color: #fff; font-size: 14px; }',
    '.cmp .prow .w small{ display: block; font-size: 12px; color: var(--t3); }',
    '.cmp .prow.now{ box-shadow: var(--glow); background: rgba(92,76,56,.75); }',
    '.cmp .prow.now::before,.cmp .prow.wait::before{ content: ""; position: absolute; left: 0; top: 6px; bottom: 6px; width: 3px; border-radius: 2px; background: var(--ac); }',
    '.cmp .prow.wait::before{ background: var(--or); }',
    '.cmp .prow.skip{ opacity: .4; }',
    '.cmp .prow.skip .w b{ text-decoration: line-through; }',
    '.cmp .prow .acts{ display: flex; gap: 6px; opacity: 0; }',
    '.cmp .prow:hover .acts{ opacity: 1; }',
    '.cmp .prow.added{ animation: cmp-flash 1.2s ease-out; }',
    '.cmp .need{ display: flex; gap: 10px; padding: 9px 11px; border-radius: 3px; background: rgba(255,167,38,.10); border: 1px solid rgba(255,167,38,.35); margin-bottom: 7px; font-size: 13px; color: var(--t2); }',
    '.cmp .need img{ width: 30px; height: 30px; object-fit: contain; flex: none; }',
    '.cmp .need b{ color: #fff; font-weight: 400; display: block; font-size: 14px; }',
    '.cmp .need .btn{ margin-top: 6px; }',
    '.cmp .logr{ display: flex; align-items: center; gap: 9px; padding: 6px 2px; border-bottom: 1px solid var(--ls); font-size: 13px; }',
    '.cmp .logr .tm{ font-family: Consolas, monospace; color: var(--t4); width: 40px; flex: none; }',
    '.cmp .logr img{ width: 24px; height: 24px; object-fit: contain; flex: none; }',
    '.cmp .logr .w{ flex: 1; min-width: 0; color: var(--t2); }',
    '.cmp .logr .w b{ color: #fff; font-weight: 400; }',
    '.cmp .logr .to{ color: var(--gr); }',
    '.cmp .logr .to.bag{ color: var(--or); }',
    '.cmp .ctop{ display: flex; align-items: center; gap: 14px; padding: 10px 14px; border: 1px solid var(--ls); border-radius: 3px; background: rgba(0,0,0,.18); margin-bottom: 10px; }',
    '.cmp .ctop .lbl{ font-size: 16px; color: #fff; white-space: nowrap; }',
    '.cmp .ctop .say{ flex: 1; min-width: 0; color: var(--t2); font-size: 14px; line-height: 1.45; }',
    '.cmp .ctop .say b{ color: var(--ac); font-weight: 400; }',
    '.cmp .ctop.off .say{ color: var(--t4); }',
    '.cmp .ctop .prio{ flex: none; width: 236px; display: flex; flex-direction: column; align-items: flex-start; gap: 4px; }',
    '.cmp .ctop .prio .k{ font-size: 12px; color: var(--t3); }',
    '.cmp .ctop .prio small{ font-size: 12px; color: var(--t3); line-height: 1.35; }',
    '.cmp .jlist{ width: 420px; flex: none; }',
    '.cmp .jrow{ position: relative; display: flex; align-items: center; gap: 12px; padding: 8px 12px; border-radius: 3px; background: var(--cf); border: 1px solid transparent; cursor: pointer; min-height: 58px; margin-bottom: 5px; }',
    '.cmp .jrow:hover{ background: rgba(92,76,56,.7); }',
    '.cmp .jrow.sel{ border-color: var(--ac); box-shadow: var(--glow); }',
    '.cmp .jrow img{ width: 34px; height: 34px; object-fit: contain; flex: none; }',
    '.cmp .jrow .w{ flex: 1; min-width: 0; }',
    '.cmp .jrow .w b{ display: block; font-weight: 400; color: #fff; font-size: 15px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }',
    '.cmp .jrow .w small{ display: block; font-size: 12px; color: var(--t3); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }',
    '.cmp .jrow.off .w b,.cmp .jrow.off img{ opacity: .5; }',
    '.cmp .jdet{ flex: 1; min-width: 0; display: flex; flex-direction: column; border: 1px solid var(--ls); border-radius: 3px; background: rgba(0,0,0,.18); padding: 14px 18px; }',
    '.cmp .jhd{ display: flex; align-items: center; gap: 14px; padding-bottom: 12px; border-bottom: 1px solid var(--ls); margin-bottom: 12px; }',
    '.cmp .jhd img{ width: 46px; height: 46px; object-fit: contain; }',
    '.cmp .jhd .w{ flex: 1; min-width: 0; }',
    '.cmp .jhd .w b{ display: block; font-size: 21px; font-weight: 700; color: #fff; }',
    '.cmp .jhd .w small{ display: block; font-size: 13px; color: var(--t3); margin-top: 2px; }',
    '.cmp .gtip{ font-size: 13px; color: var(--t2); padding: 8px 12px; border-left: 3px solid var(--ln); background: rgba(0,0,0,.15); margin-bottom: 12px; }',
    '.cmp .gtip i{ color: var(--t3); font-style: normal; }',
    '.cmp .srow{ display: flex; align-items: center; gap: 14px; padding: 9px 0; border-bottom: 1px solid var(--ls); font-size: 14px; }',
    '.cmp .srow .k{ width: 290px; flex: none; color: var(--t2); }',
    '.cmp .srow .v{ flex: 1; min-width: 0; display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }',
    '.cmp .srow .u{ color: var(--t3); font-size: 13px; }',
    '.cmp .box .srow .k{ width: auto; flex: 1; }',
    '.cmp .box .srow .v{ flex: none; max-width: 62%; justify-content: flex-end; }',
    '.cmp .srow.stack{ flex-direction: column; align-items: stretch; gap: 8px; }',
    '.cmp .box .srow.stack .v{ max-width: none; justify-content: flex-start; }',
    '.cmp .facts{ display: grid; grid-template-columns: 150px 1fr; gap: 8px 14px; font-size: 13px; margin-top: 4px; }',
    '.cmp .facts span{ color: var(--t3); }',
    '.cmp .dest{ display: flex; flex-direction: column; gap: 6px; }',
    '.cmp .dest .d{ display: flex; align-items: center; gap: 9px; font-size: 13px; color: var(--t2); }',
    '.cmp .dest .d img{ width: 26px; height: 26px; object-fit: contain; }',
    '.cmp .dest .d .bar{ width: 90px; }',
    '.cmp .dest .d.bag{ color: var(--or); }',
    '.cmp .why{ margin-top: 10px; padding: 8px 12px; border-radius: 3px; background: rgba(255,255,255,.04); color: var(--t3); font-size: 13px; }',
    '.cmp .stock{ width: 100%; border-collapse: collapse; font-size: 13px; }',
    '.cmp .stock td{ padding: 5px 6px; border-bottom: 1px solid var(--ls); }',
    '.cmp .stock td img{ width: 24px; height: 24px; object-fit: contain; vertical-align: middle; margin-right: 6px; }',
    '.cmp .stock .have{ color: var(--t3); }',
    '.cmp .cards{ display: grid; grid-template-columns: repeat(2, 1fr); gap: 10px; }',
    '.cmp .mcard{ display: flex; gap: 12px; padding: 10px; border-radius: 3px; background: var(--cf); border: 1px solid transparent; cursor: pointer; }',
    '.cmp .mcard:hover{ background: rgba(92,76,56,.7); }',
    '.cmp .mcard.on{ border-color: var(--ac); box-shadow: var(--glow); }',
    '.cmp .mcard .pic{ width: 64px; height: 84px; flex: none; border-radius: 3px; background: #2b241d center 6%/170% no-repeat; }',
    '.cmp .mcard b{ display: block; color: #fff; font-weight: 400; font-size: 15px; }',
    '.cmp .mcard small{ display: block; color: var(--t3); font-size: 12px; margin-top: 3px; line-height: 1.4; }',
    '.cmp .more{ margin-top: 8px; }',
    '.cmp .more .mcard{ opacity: .8; }',
    '.cmp .preview{ display: flex; align-items: center; gap: 12px; padding: 10px 12px; border-radius: 3px; background: rgba(140,197,106,.08); border: 1px solid rgba(140,197,106,.3); font-size: 13px; }',
    '.cmp .preview img{ width: 36px; height: 36px; object-fit: contain; }',
    '.cmp .preview b{ color: #fff; font-weight: 400; font-size: 14px; }',
    '.cmp .cov{ width: 100%; border-collapse: collapse; font-size: 13px; }',
    '.cmp .cov th{ text-align: left; color: var(--t3); font-weight: 400; padding: 5px 8px; border-bottom: 1px solid var(--ln); }',
    '.cmp .cov td{ padding: 7px 8px; border-bottom: 1px solid var(--ls); vertical-align: middle; }',
    '.cmp .cov td:first-child,.cmp .cov td:nth-child(3){ white-space: nowrap; }',
    '.cmp .cov td img{ width: 22px; height: 22px; object-fit: contain; vertical-align: middle; margin-right: 4px; }',
    '.cmp .bagi{ display: flex; align-items: center; gap: 10px; padding: 7px 0; border-bottom: 1px solid var(--ls); font-size: 13px; }',
    '.cmp .bagi img{ width: 30px; height: 30px; object-fit: contain; }',
    '.cmp .bagi .w{ flex: 1; color: var(--t2); }',
    '.cmp .bagi .w b{ color: #fff; font-weight: 400; }',
    '.cmp .rule{ font-size: 14px; color: var(--t2); line-height: 1.55; }',
    '.cmp .rule ol{ margin: 6px 0 0; padding-left: 20px; }',
    '.cmp .rule li{ margin-bottom: 3px; }',
    '.cmp .rule b{ color: #fff; font-weight: 400; }',
    '.cmp .cmenu{ position: absolute; z-index: 12; width: 290px; border: 1px solid rgba(220,188,120,.35); border-radius: 4px; background: linear-gradient(180deg, #3a3129, #241e18); box-shadow: 0 12px 40px rgba(0,0,0,.7); padding: 8px; }',
    '.cmp .cmenu::before{ content: ""; position: absolute; left: 16px; right: 16px; top: 0; height: 2px; background: linear-gradient(90deg, transparent, var(--ac), transparent); opacity: .75; }',
    '.cmp .cm-hd{ display: flex; align-items: center; gap: 10px; padding: 4px 4px 9px; border-bottom: 1px solid var(--ln); margin-bottom: 6px; }',
    '.cmp .cm-hd .face{ width: 40px; height: 40px; }',
    '.cmp .cm-hd b{ display: block; color: #fff; font-size: 15px; }',
    '.cmp .cm-hd small{ display: block; color: var(--ac); font-size: 12px; }',
    '.cmp .cm-it{ display: flex; align-items: center; gap: 10px; width: 100%; padding: 8px 8px; border: 1px solid transparent; border-radius: 3px; background: none; color: var(--tx); font-size: 14px; cursor: pointer; text-align: left; }',
    '.cmp .cm-it:hover,.cmp .cm-it.on{ background: rgba(255,200,58,.12); border-color: rgba(255,200,58,.4); }',
    '.cmp .cm-it img{ width: 26px; height: 26px; object-fit: contain; }',
    '.cmp .cm-it .w{ flex: 1; }',
    '.cmp .cm-it small{ display: block; font-size: 12px; color: var(--t3); }',
    '.cmp .cm-it .arr{ color: var(--t3); }',
    '.cmp .cm-sep{ height: 1px; background: var(--ls); margin: 5px 0; }',
    '.cmp .cook{ position: absolute; z-index: 12; width: 680px; border: 1px solid rgba(220,188,120,.35); border-radius: 4px; background: linear-gradient(180deg, #3a3129, #241e18); box-shadow: 0 12px 40px rgba(0,0,0,.7); padding: 14px 16px; }',
    '.cmp .cook-hd{ display: flex; align-items: center; gap: 12px; margin-bottom: 10px; }',
    '.cmp .cook-hd .ttl{ font-size: 20px; letter-spacing: 4px; }',
    '.cmp .cook-hd .ttl small{ font-size: 13px; }',
    '.cmp .opts{ display: grid; grid-template-columns: repeat(2, 1fr); gap: 10px; }',
    '.cmp .opt{ position: relative; display: flex; flex-direction: column; gap: 7px; padding: 11px 12px 12px; border-radius: 3px; background: var(--cf); border: 1px solid var(--ls); cursor: pointer; text-align: left; color: var(--tx); }',
    '.cmp .opt:hover{ background: rgba(92,76,56,.75); border-color: var(--ac); box-shadow: var(--glow); }',
    '.cmp .opt .kind{ display: flex; align-items: center; gap: 8px; font-size: 12px; letter-spacing: 2px; text-transform: uppercase; font-weight: 700; }',
    '.cmp .opt .kind i{ width: 4px; height: 13px; border-radius: 1px; }',
    '.cmp .opt .main{ display: flex; align-items: center; gap: 12px; }',
    '.cmp .opt .main img{ width: 54px; height: 54px; object-fit: contain; flex: none; }',
    '.cmp .opt .main .w{ flex: 1; min-width: 0; }',
    '.cmp .opt .main b{ display: block; font-size: 17px; color: #fff; font-weight: 700; }',
    '.cmp .opt .main small{ display: block; font-size: 12px; color: var(--t3); }',
    '.cmp .opt .big{ font-size: 26px; font-weight: 700; line-height: 1; text-align: right; }',
    '.cmp .opt .big small{ display: block; font-size: 11px; font-weight: 400; color: var(--t3); }',
    '.cmp .opt .oth{ display: flex; gap: 10px; font-size: 12px; color: var(--t3); }',
    '.cmp .opt .oth span b{ font-weight: 400; }',
    '.cmp .opt .ing{ display: flex; flex-wrap: wrap; gap: 5px; }',
    '.cmp .opt .ing span{ display: inline-flex; align-items: center; gap: 4px; font-size: 12px; color: var(--t2); padding: 2px 7px 2px 3px; border-radius: 3px; background: rgba(0,0,0,.25); }',
    '.cmp .opt .ing img{ width: 18px; height: 18px; object-fit: contain; }',
    '.cmp .opt .ing em{ color: var(--t4); font-style: normal; }',
    '.cmp .opt .goes{ font-size: 12px; color: var(--t3); }',
    '.cmp .opt .goes b{ color: var(--gr); font-weight: 400; }',
    '.cmp .opt .short{ font-size: 12px; color: var(--t3); padding-top: 6px; border-top: 1px dashed var(--ls); }',
    '.cmp .opt .short b{ color: var(--ac); font-weight: 400; }',
    '.cmp .opt.none{ cursor: default; opacity: .6; }',
    '.cmp .cook-ft{ display: flex; align-items: center; gap: 12px; margin-top: 10px; font-size: 12px; color: var(--t3); }',
    '.cmp .cook-ft .sp{ flex: 1; }',
    '.cmp .cm-it svg{ width: 22px; height: 22px; margin: 0 2px; flex: none; fill: var(--ac); }',
    '.cmp .btn svg{ width: 16px; height: 16px; margin-right: 5px; vertical-align: -3px; fill: currentColor; }',
    '.cmp .mcard .pic svg{ width: 100%; height: auto; fill: currentColor; }',
    '.cmp .pick{position:absolute;inset:0;z-index:20;display:flex;align-items:center;justify-content:center;background:rgba(0,0,0,.45)}',
    '.cmp .pick-box{width:460px;max-height:80%;display:flex;flex-direction:column;gap:10px;padding:16px;border:1px solid rgba(220,188,120,.35);border-radius:4px;background:linear-gradient(180deg,#3a3129,#241e18);box-shadow:0 12px 40px rgba(0,0,0,.6)}',
    '.cmp .pick-hd{display:flex;align-items:center;gap:10px}',
    '.cmp .pick-hd .x{margin-left:auto}',
    '.cmp .pick input{width:100%;padding:6px 8px;border:1px solid var(--ln);border-radius:3px;background:rgba(0,0,0,.3);color:var(--tx);font:inherit;user-select:text}',
    '.cmp .pick-list{flex:1;min-height:120px;display:flex;flex-direction:column;gap:2px}',
    '.cmp .pick-it{display:flex;align-items:center;gap:8px;padding:5px 8px;border:1px solid transparent;border-radius:3px;background:none;color:var(--tx);text-align:left;cursor:pointer}',
    '.cmp .pick-it:hover{border-color:var(--ln);background:var(--cf)}',
    '.cmp .pick-it img{width:28px;height:28px;object-fit:contain}',
    '.cmp .pick-it[disabled]{opacity:.5;cursor:default}',
    '.cmp .pick-it small{margin-left:auto;color:var(--t3)}',
    '.cmp input.kbd{width:120px;text-align:center;font:inherit}'
  ].join('\n');

  // ---------- the window ----------

  function build() {
    if (ui && document.body.contains(ui.root)) return;

    addStyle();

    var root = el('div', 'cmp');
    var win = el('div', 'win');
    var head = el('div', 'whd');
    var pic = el('div', 'face');
    var title = el('div', 'ttl', say('title'));
    var sub = el('small');
    var tabs = el('div', 'tabs');
    var body = el('div', 'wbody');
    var foot = el('div', 'wfoot');

    root.id = 'cmp-root';
    title.appendChild(sub);
    put(head, pic, title, tabs, button('x', '\u00d7', 'close'));
    put(foot, el('span', '', say('footer')), el('span', 'sp'), put(el('span'), el('span', 'kbd', 'Esc'), text(' ' + say('escClose'))));
    put(win, head, body, foot);
    root.appendChild(win);
    document.body.appendChild(root);
    listen(root, onClick);

    ui = { root: root, win: win, pic: pic, sub: sub, tabs: tabs, body: body, foot: foot };
    sizeWindow();
  }

  function buildMenu() {
    if (menuRoot && document.body.contains(menuRoot)) return;

    addStyle();
    menuRoot = el('div', 'cmp');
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

  // Text boxes: typing pauses the game's keys, and the window is not redrawn under the cursor.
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
    } else if (state.isStale) {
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

  function render() {
    if (!ui || !state.isOpen) return;

    // Typing into a box must not lose the cursor to a redraw; the redraw shows when the box loses focus.
    if (state.isTyping) {
      state.isStale = true;

      return;
    }

    state.isStale = false;
    state.bodyKey = bodyKey();

    var scrolls = keepScrolls();

    ui.body.textContent = '';
    ui.stats = null;
    renderHead();
    renderTabs();

    if (view()) put(ui.body, tabBody());

    renderPicker();
    restoreScrolls(scrolls);
    focusKeyBox();
  }

  // What the open tab draws from, as text. A view that changes only the clock or her bars keeps the same key, so the tab
  // is left as it is and only the header and the bars move.
  function bodyKey() {
    var v = view();

    if (!v) return state.tab;

    var drawn = {};

    Object.keys(v).forEach(function (name) { if (name !== 'time') drawn[name] = v[name]; });

    drawn.her = {};
    Object.keys(v.her).forEach(function (name) { if (['sat', 'sta', 'mor'].indexOf(name) < 0) drawn.her[name] = v.her[name]; });

    if (state.tab !== 'today' && state.tab !== 'her') {
      drawn.her = { model: v.her.model, pausedFor: v.her.pausedFor };
      delete drawn.day;
      delete drawn.upNext;
      delete drawn.went;
      delete drawn.menu;
    }

    return state.tab + '\n' + JSON.stringify(drawn);
  }

  function tabBody() {
    if (state.tab === 'her') return herTab();
    if (state.tab === 'settings') return settingsTab();

    var tab = tabOf(state.tab);

    return tab ? choreTab(tab) : todayTab();
  }

  function keepScrolls() {
    var kept = {};

    ui.root.querySelectorAll('[data-scroll]').forEach(function (node) { kept[node.getAttribute('data-scroll')] = node.scrollTop; });

    return kept;
  }

  function restoreScrolls(kept) {
    ui.root.querySelectorAll('[data-scroll]').forEach(function (node) {
      var top = kept[node.getAttribute('data-scroll')];

      if (top) node.scrollTop = top;
    });
  }

  function renderHead() {
    var v = view();

    ui.sub.textContent = '';
    ui.pic.style.backgroundImage = '';

    if (!v) return;

    var pic = currentModel().pic;

    if (pic) ui.pic.style.backgroundImage = "url('" + pic + "')";

    put(ui.sub, el('b', '', v.her.name), text(' | ' + v.her.doing + ' | ' + say('headDay', v.day, v.time)));
  }

  function renderTabs() {
    var v = view();

    ui.tabs.textContent = '';

    if (!v) return;

    var needs = v.needs.length;

    ui.tabs.appendChild(tabButton('today', nodes(text(say('tab.today')), needs ? el('span', 'n', String(needs)) : null)));
    v.tabs.forEach(function (tab) {
      var on = jobsOn(tab);
      var isTabOn = isOn(tab.enabled);
      var count = el('span', 'cnt', isTabOn ? on + '/' + tab.jobs.length : say('tabOff'));

      ui.tabs.appendChild(tabButton(tab.id, nodes(el('span', 'dot' + (isTabOn && on ? '' : ' off')), text(say('tab.' + tab.id) + ' '), count)));
    });
    ui.tabs.appendChild(tabButton('her', text(say('tab.her'))));
    ui.tabs.appendChild(tabButton('settings', text(say('tab.settings'))));
  }

  function tabButton(id, content) {
    return put(button('tab' + (state.tab === id ? ' on' : ''), null, 'tab', id), content);
  }

  // ---------- Today ----------

  function todayTab() {
    var left = put(styled(el('div', 'col'), { width: '380px' }), herCard(), pauseBox(), quickSwitches());
    var middle = put(styled(el('div', 'col'), { flex: '1', minWidth: '0' }), upNextList(), whereThingsWent());
    var right = put(styled(el('div', 'col'), { width: '430px' }), needsBox());

    return nodes(left, middle, right);
  }

  function herCard() {
    var her = view().her;
    var next = find(view().upNext, function (row) { return row.group === 'due'; });
    var stats = el('div', 'stats');

    ui.stats = stats;
    fillStats();

    var lines = put(el('div', 'lines'),
      line(say('now'), her.doing), line(say('where'), her.where), line(say('next'), next ? next.what : say('nothingDue')), stats);

    return put(box(her.name), her.isHome ? null : note(say('notHome'), { marginBottom: '8px' }),
      put(el('div', 'herc'), face('pic', currentModel().pic), lines),
      note(say('herNote', value('Eating.Below'), value('Sleep.NapBelow')), { marginTop: '8px' }));
  }

  // Her three bars. They move every few seconds, so a new view fills them again without drawing the tab again.
  function fillStats() {
    var her = view().her;

    if (!ui.stats) return;

    ui.stats.textContent = '';

    [['Satiety', her.sat], ['Stamina', her.sta], ['Morale', her.mor]].forEach(function (stat) {
      put(ui.stats, el('span', '', statWord(stat[0])), bar(stat[1] / 100, STAT_COLOR[stat[0]]), el('b', '', String(stat[1])));
    });
  }

  function line(label, words) {
    return put(el('div'), el('span', '', label), text(words));
  }

  function pauseBox() {
    var node = el('div', 'box pause');

    node.appendChild(section(say('pauseTitle')));

    if (isPaused()) {
      node.appendChild(put(el('div', 'paused', say('paused', view().her.pausedFor)), button('btn sm gold', say('resume'), 'resume')));

      return node;
    }

    var choices = el('div', 'seg');

    PAUSES.forEach(function (forHow) { choices.appendChild(button('sg', say('pause.' + forHow), 'pause', forHow)); });

    return put(node, note(say('pauseNote')), choices);
  }

  function quickSwitches() {
    var node = box(say('choresTitle'));

    view().tabs.forEach(function (tab) {
      var label = put(styled(el('span', 'k'), { width: 'auto', flex: '1' }),
        button('btn ghost', say('tab.' + tab.id), 'tab', tab.id), el('span', 'small muted', ' ' + say('jobsOn', jobsOn(tab), tab.jobs.length)));

      node.appendChild(put(styled(el('div', 'srow'), { padding: '6px 0' }), label, toggle(isOn(tab.enabled), 'flip', tab.enabled)));
    });

    return node;
  }

  function upNextList() {
    var list = scrollBox('plan', 'plan');
    var rows = view().upNext;

    rows.forEach(function (row) { list.appendChild(upNextRow(row)); });

    if (!rows.length) list.appendChild(el('div', 'muted', say('upNextEmpty')));

    return nodes(section(say('upNext'), say('upNextHover')), note(say('upNextNote'), { margin: '-2px 0 8px' }),
      isPaused() ? styled(el('div', 'paused', say('upNextPaused', view().her.pausedFor)), { marginBottom: '6px' }) : null, list);
  }

  function upNextRow(row) {
    var acts = el('div', 'acts');
    var tag = PILLS[row.group];

    if (row.group === 'skip') acts.appendChild(button('btn sm', say('undo'), 'unskip', row.key));

    if (row.group === 'due') put(acts, button('btn sm', say('doNext'), 'donow', row.key), button('btn sm', say('skipToday'), 'skip', row.key));

    return put(el('div', 'prow ' + row.group), picture(jobIcon(row.action), 'ic'),
      put(el('div', 'w'), el('b', '', row.what), el('small', '', say('whereWhy', row.where, row.why))), acts,
      tag ? pill(tag[0], say(tag[1])) : row.asked ? pill('p-good', say('pill.asked')) : null);
  }

  function needsBox() {
    var needs = view().needs;
    var node = put(el('div'), section(say('needsTitle'), needs.length));

    needs.forEach(function (need) {
      node.appendChild(put(el('div', 'need'), picture(need.icon),
        put(el('div'), el('b', '', need.title), text(need.text), el('br'), button('btn sm', need.button, 'tab', need.tab))));
    });

    if (!needs.length) node.appendChild(el('div', 'muted', say('needsNone')));

    return node;
  }

  function whereThingsWent() {
    var list = scrollBox('', 'log', { flex: '1' });
    var went = view().went;

    went.forEach(function (entry) { list.appendChild(wentRow(entry)); });

    if (!went.length) list.appendChild(el('div', 'muted', say('wentNone')));

    return nodes(section(say('wentTitle'), say('wentToday'), { marginTop: '8px' }), list);
  }

  // What she did, the thing and where it went. A dish has no item id; its name is the entry's own words.
  function wentRow(entry) {
    var job = jobOf(entry.action);
    var thing = entry.item ? say('itemCount', itemOf(entry.item).name, entry.count) : entry.what;
    var src = entry.icon || (entry.item ? itemOf(entry.item).icon : '');
    var to = entry.storage
      ? el('span', 'to', say('toStorage', entry.storage))
      : nodes(el('span', 'to bag', say('toBag')), entry.bagWhy ? el('span', 'muted', ' (' + entry.bagWhy + ')') : null);
    var time = entry.day === view().day ? entry.time : say('wentDay', entry.day, entry.time);

    return put(el('div', 'logr'), el('span', 'tm', time), picture(src),
      put(el('div', 'w'), text((job ? job.name + ': ' : say('did'))), el('b', '', thing), text(' '), to));
  }

  // ---------- chore tabs ----------

  function choreTab(tab) {
    var selected = jobOf(state.sel[tab.id]) || tab.jobs[0];
    var isTabOn = isOn(tab.enabled);
    var list = scrollBox('jlist', 'jl-' + tab.id);
    var detail = scrollBox('jdet', 'jd-' + tab.id + '-' + selected.id);
    var priority = value(tab.priority);
    var top = put(el('div', 'ctop' + (isTabOn ? '' : ' off')), toggle(isTabOn, 'flip', tab.enabled, true),
      put(el('div', 'lbl', say('tab.' + tab.id)), note(say('jobsOn', jobsOn(tab), tab.jobs.length))),
      put(el('div', 'say'), tabSummary(tab)),
      put(el('div', 'prio'), el('span', 'k', say('prio')), choiceButtons(tab.priority, PRIORITIES, 'ch.prio.'), el('small', '', say('prioNote.' + priority))));

    tab.jobs.forEach(function (job) { list.appendChild(jobRow(job, job === selected)); });
    put(detail, jobDetail(tab, selected));

    return put(styled(el('div', 'col'), { flex: '1', minWidth: '0' }), top,
      put(styled(el('div'), { flex: '1', minHeight: '0', display: 'flex', gap: '16px' }), list, detail));
  }

  function jobRow(job, isSelected) {
    var on = isOn(job.enabled);
    var last = view().last[job.id];
    var small = on ? (last ? say('last', last) : '') : has('why.' + job.id) ? say('why.' + job.id) : say('off');

    return put(act(el('div', 'jrow' + (on ? '' : ' off') + (isSelected ? ' sel' : '')), 'job', job.id), picture(job.icon),
      put(el('div', 'w'), el('b', '', job.name), el('small', '', small)), toggle(on, 'flip', job.enabled));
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

  function jobDetail(tab, job) {
    var on = isOn(job.enabled);
    var desc = say('desc.' + job.id);
    var tip = job.tip
      ? put(el('div', 'gtip'), el('i', '', say('gameTip')), text(' "' + job.tip + '"'), el('br'), text(desc))
      : el('div', 'gtip', desc);
    var head = put(el('div', 'jhd'), picture(job.icon),
      put(el('div', 'w'), el('b', '', job.name), el('small', '', say('tab.' + tab.id) + ' | ' + (on ? say('on') : say('off')))),
      toggle(on, 'flip', job.enabled, true));
    var rows = job.rows.filter(isShown).map(function (name) { return settingRow(name); });

    return nodes.apply(null, [head, tip].concat(rows, [
      job.id === COOK_JOB ? cookPreview(value('Kitchen.Cooking.BestFor')) : null,
      job.id === FIXES_JOB && view().fixes.length ? fixList() : null,
      section(say('details'), null, { marginTop: '14px' }),
      facts(job),
      has('why.' + job.id) ? el('div', 'why', say('why.' + job.id)) : null
    ]));
  }

  // A row with a showIf is drawn only while that other setting has that value.
  function isShown(name) {
    var showIf = rowOf(name).showIf;

    return !showIf || Object.keys(showIf).every(function (other) { return value(other) === showIf[other]; });
  }

  function facts(job) {
    var grid = el('div', 'facts');
    var add = function (label, content) { put(grid, el('span', '', label), put(el('div'), content)); };

    add(say('fUses'), text(say('uses.' + job.id)));

    if (job.to.length) {
      add(say('fTo'), destList(job.to));
      add(say('fNoRoom'), nodes(text(say('noRoom.' + value('Storage.NoRoom')) + ' '), button('btn ghost sm', say('change'), 'tab', 'settings')));
    }

    if (has('limit.' + job.id)) add(say('fLimit'), text(say('limit.' + job.id)));

    add(say('fLast'), text(view().last[job.id] || say('never')));

    return grid;
  }

  function destList(tags) {
    var list = el('div', 'dest');
    var noStorage = value('Storage.NoRoom') === 'WaitForRoom' ? 'destNoStorageWait' : 'destNoStorage';

    tags.forEach(function (tag) {
      var storages = storagesWithTag(tag);
      var chip = put(styled(el('span', 'chip'), { cursor: 'default' }), tagDot(tag), text(tagOf(tag).name));

      if (!storages.length) {
        list.appendChild(put(el('div', 'd bag'), chip, text(' ' + say(noStorage))));

        return;
      }

      list.appendChild(put(el('div', 'd'), chip));
      storages.forEach(function (storage) {
        var fraction = storage.cap ? storage.used / storage.cap : 1;

        list.appendChild(put(styled(el('div', 'd'), { paddingLeft: '14px' }), picture(storage.icon), text(storage.name),
          bar(fraction, fraction >= FULL_AT ? 'var(--or)' : 'var(--gr)'), text(storage.used + '/' + storage.cap)));
      });
    });

    return list;
  }

  function fixList() {
    return nodes.apply(null, [section(say('eachFix'), null, { marginTop: '12px' })].concat(view().fixes.map(function (fix) {
      return srow(fix.name, pill(fix.done ? 'p-good' : 'p-warn', fix.state));
    })));
  }

  function cookPreview(stat) {
    var option = find(view().cook, function (o) { return o.stat === stat; });

    if (!option || !option.dish) return el('div', 'why', say('cookNone', statWord(stat)));

    var dish = el('b', '', option.dish);
    var gain = text(String(option.gain));
    var sources = sourcesOf(option);
    // A dish with no ingredients listed has no "from" part, so the line never reads "from ."
    var line = sources.length
      ? sayWith('cookNow', dish, gain, text(statWord(stat)), text(joinAnd(sources)), text(duration(option.minutes)), text(option.station))
      : sayWith('cookNowHere', dish, gain, text(statWord(stat)), text(duration(option.minutes)), text(option.station));

    return put(styled(el('div', 'preview'), { marginTop: '10px' }), picture(option.icon), put(el('div'), line));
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

  function settingRow(name, isStacked) {
    var row = rowOf(name);
    var control = row.kind === 'OnOff' ? toggle(isOn(name), 'flip', name)
      : row.kind === 'Number' ? numberControl(name)
      : row.kind === 'Choice' ? choiceButtons(name, row.choices, 'ch.' + name + '.')
      : row.kind === 'Ids' ? idChips(name)
      : null;

    if (row.kind === 'Counts') return stockTable(name);
    if (!control) return null;

    return isStacked ? stackRow(label(name), control) : srow(label(name), control);
  }

  function numberControl(name) {
    var unit = has('unit.' + name) ? el('span', 'u', say('unit.' + name)) : null;

    return nodes(stepper(name, Number(value(name)), rowOf(name), 'step', name), unit);
  }

  function stepper(name, shown, row, action, args) {
    var min = row.min != null ? row.min : 0;
    var max = row.max != null ? row.max : MAX_KEEP;

    return put(el('span', 'stepper'), button('stp', '-', action, args + '|-1', shown > min), el('b', '', String(shown)),
      button('stp', '+', action, args + '|1', shown < max));
  }

  function stepNumber(name, direction) {
    var row = rowOf(name);
    var next = Number(value(name)) + direction * (row.step || 1);

    if (next < row.min || next > row.max) return;

    setValue(name, String(next));
  }

  function choiceButtons(name, choices, wordPrefix) {
    var current = value(name);
    var seg = el('span', 'seg');

    choices.forEach(function (choice) {
      seg.appendChild(button('sg' + (choice === current ? ' on' : ''), say(wordPrefix + choice), 'choose', name + '|' + choice));
    });

    return seg;
  }

  function idChips(name) {
    var chips = el('span', 'chips');
    var picker = rowOf(name).picker;
    var list = ids(name);

    list.forEach(function (id) {
      chips.appendChild(put(el('span', 'chip on'), picture(itemOf(id).icon), text(itemOf(id).name),
        act(el('span', 'x2', '\u00d7'), 'drop', name + '|' + id)));
    });

    if (!list.length) chips.appendChild(el('span', 'muted', say('listEmpty')));

    if (picker) chips.appendChild(button('chip add', say('add.' + picker), 'pick', name));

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
    var table = el('table', 'stock');
    var list = counts(name);
    var head = el('tr', 'muted');

    ['colItem', 'colKeep', 'colNow', 'colGoes'].forEach(function (key) { head.appendChild(el('td', '', say(key))); });
    table.appendChild(head);
    list.forEach(function (pair) { table.appendChild(stockRow(name, pair[0], pair[1])); });

    return nodes(section(label(name), say('keepInStockNote'), { marginTop: '6px' }), table,
      list.length ? null : el('div', 'muted', say('stockEmpty')),
      put(styled(el('div'), { marginTop: '8px' }), button('chip add', say('add.' + (rowOf(name).picker || 'craftable')), 'pick', name)));
  }

  function stockRow(name, id, keep) {
    var place = (view().places || {})[id] || { have: 0, storage: '', missingTag: 0 };
    var goes = place.storage
      ? styled(el('span', 'to', place.storage), { color: 'var(--gr)' })
      : nodes(styled(el('span', '', say('shoppingBag')), { color: 'var(--or)' }), place.missingTag ? el('span', 'muted', ' ' + say('noTagStorage', tagOf(place.missingTag).name)) : null);
    var have = put(el('td', 'have', say('have', place.have)), place.have < keep ? text(' ') : null, place.have < keep ? pill('p-warn', say('makes', keep - place.have)) : null);

    return put(el('tr'), put(el('td'), picture(itemOf(id).icon), text(itemOf(id).name)),
      put(el('td'), stepper(name, keep, { min: 0, max: MAX_KEEP }, 'stock', name + '|' + id)), have, put(el('td'), goes));
  }

  // A keep amount stepped down to 0 takes the row out of the table.
  function stepStock(name, id, direction) {
    var list = counts(name).map(function (pair) {
      return pair[0] === id ? [id, Math.min(MAX_KEEP, pair[1] + direction)] : pair;
    }).filter(function (pair) { return pair[1] > 0; });

    setValue(name, writeCounts(list));
  }

  // ---------- Her ----------

  function herTab() {
    return nodes(put(scrollBox('col', 'her1', { flex: '1' }), modelBox()), put(scrollBox('col', 'her2', { flex: '1.15' }), eatingBox()),
      put(scrollBox('col', 'her3', { flex: '1' }), sleepBox(), pastimeBox(), moveInBox()));
  }

  function modelBox() {
    var models = view().models;
    var tried = put.apply(null, [el('div', 'cards')].concat(models.filter(function (m) { return m.tried; }).map(modelCard)));
    var untried = models.filter(function (m) { return !m.tried; });
    var isDefault = value('Model.Model') === 'Auto';

    return put(box(say('herLook')), tried,
      put(styled(el('div'), { margin: '10px 0 6px' }), button('btn sm' + (isDefault ? ' gold' : ''), say('lookDefault'), 'choose', 'Model.Model|Auto')),
      note(say('lookNote'), { margin: '0 0 6px' }),
      untried.length ? styled(el('div', 'sect more', say('moreLooks')), { fontSize: '12px' }) : null,
      untried.length ? put.apply(null, [el('div', 'cards more')].concat(untried.map(modelCard))) : null,
      untried.length ? note(say('moreNote'), { marginTop: '8px' }) : null);
  }

  function modelCard(model) {
    var pic = face('pic', model.pic);

    if (!model.pic) pic.appendChild(put(styled(el('div'), { padding: '22px 14px', color: 'var(--t4)' }), icon('person')));

    return put(act(el('div', 'mcard' + (value('Model.Model') === model.choice ? ' on' : '')), 'choose', 'Model.Model|' + model.choice), pic,
      put(el('div'), el('b', '', model.name), el('small', '', model.note),
        styled(model.tried ? pill('p-good', say('safe')) : pill('p-dim', say('notTried')), { marginTop: '6px' })));
  }

  function eatingBox() {
    return put(box(say('eating')), settingRow('Eating.Below'), settingRow('Eating.Order', true),
      stackRow(label('Eating.Tags'), foodTagChips()), settingRow('Eating.Never', true), settingRow('Eating.LeaveDishes'),
      settingRow('Eating.HotPot'), settingRow('Eating.CookForHerself'),
      section(say('rightNow'), null, { marginTop: '12px' }), mealPreview(), note(say('eatNote'), { marginTop: '8px' }));
  }

  function foodTagChips() {
    var chosen = ids('Eating.Tags');
    var chips = el('span', 'chips');

    (view().foodTags || []).forEach(function (tag) {
      chips.appendChild(put(button('chip' + (chosen.indexOf(tag) >= 0 ? ' on' : ''), null, 'tagflip', tag), tagDot(tag), text(tagOf(tag).name)));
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
    var preview = el('div', 'preview');

    if (!meal) return put(preview, el('div', '', say('twoSentences', say('mealNone'), isOn('Eating.CookForHerself') ? say('mealCookOwn') : say('mealWait'))));

    return put(preview, picture(meal.icon),
      put(el('div'), sayWith('mealNext', el('b', '', meal.name), text(meal.from)), el('br'), el('span', 'muted', say('mealGain', meal.sat, meal.worth))));
  }

  function sleepBox() {
    return put(box(say('sleep')), settingRow('Sleep.ShareBed'), settingRow('Sleep.NapBelow'), note(say('sleepNote'), { marginTop: '8px' }));
  }

  function pastimeBox() {
    return put(box(say('pastimes'), null, { marginTop: '10px' }), settingRow('Pastimes.Enabled'), settingRow('Pastimes.Chance'),
      settingRow('Pastimes.Walk'), settingRow('Pastimes.Rest'), settingRow('Pastimes.Window'), settingRow('Pastimes.Read'),
      settingRow('Pastimes.Sit'), note(say('pastimesNote'), { marginTop: '8px' }));
  }

  function moveInBox() {
    var when = value('MoveIn.When');
    var rule = styled(el('div', 'rule'), { marginTop: '10px' });
    var saveNote = view().saveNote;

    rule.appendChild(when === 'FromStart' ? text(say('moveInStart'))
      : sayWith(when === 'AfterNeighborQuest' ? 'moveInQuest' : 'moveInAfter', el('b', '', say('endingGirl')), el('b', '', say('endingCompanion'))));

    // Three long names don't fit side by side in this column.
    var choices = choiceButtons('MoveIn.When', rowOf('MoveIn.When').choices || [], 'ch.MoveIn.When.');
    choices.classList.add('rows');

    return put(box(say('moveIn'), null, { marginTop: '10px' }), choices, rule,
      saveNote ? put(styled(el('div', 'preview'), { marginTop: '10px' }), put(el('div'), el('b', '', say('thisSave')), text(' ' + saveNote))) : null,
      view().canAskMoveIn ? styled(button('btn gold', say('askMoveIn'), 'movein'), { marginTop: '10px' }) : null);
  }

  // ---------- Settings ----------

  function settingsTab() {
    return nodes(put(scrollBox('col', 'set1', { flex: '1.5' }), whereBox(), coverageBox()),
      put(scrollBox('col', 'set2', { flex: '1' }), bagsBox(), toastBox()), put(scrollBox('col', 'set3', { flex: '1' }), panelBox(), uninstallBox()));
  }

  function whereBox() {
    var noRoom = value('Storage.NoRoom');
    var bagJob = jobOf(BAGS_JOB);
    var after = noRoom === 'ShoppingBag'
      ? sayWith('noRoomNote.ShoppingBag', el('b', '', bagJob ? bagJob.name : ''))
      : text(say('noRoomNote.' + noRoom));

    return put(box(say('whereTitle')), put(el('div', 'rule'), sayWith('whereRule', el('b', '', say('tagged')))), settingRow('Storage.NoRoom'),
      put(el('div', 'small muted'), after));
  }

  function coverageBox() {
    var table = el('table', 'cov');
    var head = el('tr');

    ['covTag', 'covWho', 'covStorage', 'covRoom', ''].forEach(function (key) { head.appendChild(el('th', '', key ? say(key) : '')); });
    table.appendChild(head);
    (view().coverage || []).forEach(function (use) { table.appendChild(coverageRow(use)); });

    return put(box(say('covTitle'), null, { marginTop: '10px' }), table, note(say('covNote'), { marginTop: '8px' }));
  }

  function coverageRow(use) {
    var storages = storagesWithTag(use.tag);
    var used = storages.reduce(function (sum, s) { return sum + s.used; }, 0);
    var cap = storages.reduce(function (sum, s) { return sum + s.cap; }, 0);
    var fill = !storages.length ? 'none' : cap && used / cap >= FULL_AT ? 'full' : 'ok';
    var where = el('td');

    storages.forEach(function (storage, i) { put(where, i ? el('br') : null, picture(storage.icon), text(storage.name)); });

    if (!storages.length) where.appendChild(el('span', 'muted', say('none')));

    return put(el('tr'), put(el('td'), tagDot(use.tag), text(' ' + tagOf(use.tag).name)), el('td', 'muted', joinAnd(use.who)), where,
      el('td', '', storages.length ? used + '/' + cap : ''), put(el('td'), pill(COVERAGE_PILL[fill], say('cov.' + fill))));
  }

  function bagsBox() {
    var bags = view().bags;
    var node = box(say('bagsTitle'), say('bagsWhere'));

    bags.forEach(function (bag) { node.appendChild(bagRow(bag)); });

    if (!bags.length) node.appendChild(el('div', 'muted', say('bagsNone')));

    return put(node, put(styled(el('div'), { marginTop: '10px' }), put(button('btn gold', null, 'ask', 'bags', bags.length > 0), icon('bag'), text(say('bagsAsk')))));
  }

  function bagRow(bag) {
    var item = itemOf(bag.item);
    var place = (view().places || {})[bag.item];
    // With no tag to name (its storage is full, or where it goes is unknown), the line just says it stays.
    var goes = place && place.storage
      ? styled(el('span', '', say('bagGoes', place.storage)), { color: 'var(--gr)' })
      : styled(el('span', '', place && place.missingTag ? say('bagStays', tagOf(place.missingTag).name) : say('bagStaysHere')), { color: 'var(--or)' });

    return put(el('div', 'bagi'), picture(item.icon), put(el('div', 'w'), el('b', '', say('itemCount', item.name, bag.count)), text(' '),
      el('span', 'muted', say('box', bag.box)), el('br'), text(bag.why), bag.why ? el('br') : null, goes));
  }

  function toastBox() {
    return put(box(say('toastsTitle'), null, { marginTop: '10px' }), settingRow('Toasts.Bag'), settingRow('Toasts.NeedsYou'), settingRow('Toasts.JobDone'));
  }

  function panelBox() {
    var key = value('Panel.Hotkey');
    var isSet = key !== '' && key !== 'None';
    var shown = state.isListening ? keyBox() : el('span', 'kbd', isSet ? key : say('notSet'));

    return put(box(say('panelTitle')),
      srow(label('Panel.Hotkey'), nodes(shown, button('btn sm', say('setKey'), 'keyset'), isSet ? button('btn sm', say('clearKey'), 'choose', 'Panel.Hotkey|None') : null)),
      settingRow('Panel.ShowButton'), settingRow('Panel.ShowBadge'), note(say('panelNote')));
  }

  // While Set listens, the key box is a read-only text box: it takes the keyboard, so the game's keys wait, and the
  // next key pressed in it becomes the hotkey.
  function keyBox() {
    var input = el('input', 'kbd');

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

    if (input && input.focus) input.focus();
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
    var gap = say('twoSentences', '', '');
    var steps = put(el('ol'), el('li', '', say('uninstall1')), el('li', '', say('uninstall2')), el('li', '', say('uninstall3')));
    var rule = put(el('div', 'rule'), isPrepped ? el('b', '', say('uninstallOn')) : null, isPrepped ? text(gap + say('uninstallLeft') + gap) : null,
      text(say('uninstallHow')), steps, text(say('uninstallKeep')));

    return put(box(say('uninstallTitle'), null, { marginTop: '10px' }), settingRow('Uninstall.UninstallPrep'), rule);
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

  // The picker sits over the window, outside the body a redraw empties, so the last one is taken out first.
  function renderPicker() {
    var picker = state.picker;

    if (ui.pick) ui.pick.remove();

    ui.pick = null;
    ui.pickList = null;

    if (!picker) return;

    var search = el('input');
    var list = scrollBox('pick-list', 'pick');

    search.setAttribute('data-field', 'search');
    search.setAttribute('placeholder', say('search'));
    search.value = picker.search;
    ui.pickList = list;
    ui.pick = put(el('div', 'pick'), put(el('div', 'pick-box'),
      put(el('div', 'pick-hd'), el('div', 'ttl', say('pick.' + picker.word)), button('x', '\u00d7', 'pickclose')), search, list));
    ui.win.appendChild(ui.pick);
    fillPickList();
  }

  // Only the list is redrawn as the player types, so the search box keeps the cursor.
  function fillPickList() {
    var picker = state.picker;
    var list = ui && ui.pickList;

    if (!picker || !list) return;

    list.textContent = '';

    if (!picker.list) {
      list.appendChild(el('div', 'muted', say('pickLoading')));

      return;
    }

    var wanted = picker.search.toLowerCase();
    var chosen = pickedIds(picker.setting);
    var shown = picker.list.filter(function (item) { return item.name.toLowerCase().indexOf(wanted) >= 0; });

    shown.forEach(function (item) {
      var isChosen = chosen.indexOf(item.id) >= 0;

      list.appendChild(put(button('pick-it', null, 'pickitem', item.id, !isChosen), picture(item.icon), el('span', '', item.name),
        isChosen ? el('small', '', say('pickHave')) : null));
    });

    if (!shown.length) list.appendChild(el('div', 'muted', say('pickNone')));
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
    var menu = put(el('div', 'cmenu'), put(el('div', 'cm-hd'), face('face', currentModel().pic),
      put(el('div'), el('b', '', her.name), el('small', '', say('herDoingWhere', her.doing, her.where)))));
    var low = (rows.low || []).map(function (entry) { return itemOf(entry.id).name; });

    put(menu, menuRow('cookmenu', null, picture(jobIcon(COOK_JOB)), say('cookMeal'), say('cookMealSub'), true),
      rows.repair ? menuRow('ask', 'repair', picture(jobIcon(REPAIR_JOB)), say('repairNow'), rows.repair) : null,
      rows.harvest ? menuRow('ask', 'harvest', picture(jobIcon(HARVEST_JOB)), say('harvestNow'), rows.harvest) : null,
      low.length ? menuRow('ask', 'craft', picture(jobIcon(CRAFT_JOB)), say('craftLow'), say('craftLowSub', joinAnd(low))) : null,
      bags > 0 ? menuRow('ask', 'bags', picture(jobIcon(BAGS_JOB)), say('bagsAway'), say('bagsCount', bags)) : null,
      el('div', 'cm-sep'),
      isPaused() ? menuRow('resume', null, icon('heart'), say('backToWork'), say('backSub'))
        : menuRow('pause', 'UntilISay', icon('heart'), say('takeBreak'), say('breakSub')),
      menuRow('open', null, icon('sliders'), say('openPanel'), say('openSub')));

    return menu;
  }

  function menuRow(action, args, picture, title, sub, hasArrow) {
    var row = button('cm-it' + (hasArrow && state.menu === 'cook' ? ' on' : ''), null, action, args);

    return put(row, picture, put(el('span', 'w', title), sub ? el('small', '', sub) : null), hasArrow ? el('span', 'arr', '\u203a') : null);
  }

  function cookMenu() {
    var v = view();
    var sub = v.dishesTo ? say('cookSub', v.dishesTo, tagOf(DISHES_TAG).name) : say('cookSubBag');
    var opts = put.apply(null, [el('div', 'opts')].concat(v.cook.map(cookCard)));

    return put(el('div', 'cook'),
      put(el('div', 'cook-hd'), put(el('div', 'ttl', say('cookMeal')), el('small', '', sub)), styled(button('x', '\u00d7', 'menuclose'), { marginLeft: 'auto' })),
      opts,
      put(el('div', 'cook-ft'), el('span', '', say('cookFoot', v.cookLevel)), el('span', 'sp'), el('span', '', say('tiesCheaper'))));
  }

  function cookCard(option) {
    var color = STAT_COLOR[option.stat] || 'var(--ac)';
    var kind = put(styled(el('div', 'kind'), { color: color }), styled(el('i'), { background: color }), text(say('kind.' + option.stat)));

    if (!option.dish) return put(el('div', 'opt none'), kind, el('div', 'muted', say('cookNothing')));

    var others = el('div', 'oth');
    var parts = el('div', 'ing');

    Object.keys(option.others).forEach(function (stat) {
      var gain = option.others[stat];

      put(others, put(el('span', '', statWord(stat) + ' '), styled(el('b', '', (gain > 0 ? '+' : '') + gain), { color: STAT_COLOR[stat] || '' })));
    });

    if (!others.children.length) others.appendChild(el('span', '', say('nothingElse')));

    option.parts.forEach(function (part) {
      put(parts, put(el('span'), picture(part.icon), text(part.count > 1 ? say('itemCount', part.name, part.count) : part.name), text(' '), el('em', '', part.from)));
    });

    return put(button('opt', null, 'cook', option.stat), kind,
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

    if (state.isStale || bodyKey() !== state.bodyKey) render();
    else if (ui && state.isOpen) {
      renderHead();
      fillStats();
    }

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
