/* eslint-disable */
/**
 * Sapphire 14 — импорт вёрстки страниц в Figma.
 * Принимает JSON из _redesign/out/trees, строит фреймы и слои (absolute layout),
 * подтягивает изображения по URL и подбирает шрифты.
 */

figma.showUI(__html__, { width: 470, height: 700, themeColors: true });

const state = {
  imageCache: new Map(),
  fontCache: new Map(),
  stats: { nodes: 0, images: 0, errors: 0 },
};

function post(type, payload) {
  figma.ui.postMessage(Object.assign({ type }, payload || {}));
}

function log(text) {
  post('log', { text });
}

/* ---------- цвета / заливки ---------- */

function solid(c) {
  if (!c) return null;
  return {
    type: 'SOLID',
    color: { r: clamp(c.r), g: clamp(c.g), b: clamp(c.b) },
    opacity: c.a === undefined ? 1 : clamp(c.a),
  };
}

function clamp(v) {
  return Math.min(1, Math.max(0, Number(v) || 0));
}

function gradientPaint(g) {
  if (!g || !g.stops || g.stops.length < 2) return null;
  const rad = ((Number(g.angle) || 0) * Math.PI) / 180;
  const cos = Math.cos(rad);
  const sin = Math.sin(rad);
  return {
    type: 'GRADIENT_LINEAR',
    gradientTransform: [
      [cos, sin, 0.5 - cos / 2 - sin / 2],
      [-sin, cos, 0.5 + sin / 2 - cos / 2],
    ],
    gradientStops: g.stops.map((s, i) => ({
      color: {
        r: clamp(s.color.r),
        g: clamp(s.color.g),
        b: clamp(s.color.b),
        a: s.color.a === undefined ? 1 : clamp(s.color.a),
      },
      position: s.position === null || s.position === undefined ? i / (g.stops.length - 1) : clamp(s.position),
    })),
  };
}

function dropShadow(sh) {
  if (!sh) return null;
  return {
    type: 'DROP_SHADOW',
    color: {
      r: clamp(sh.color.r),
      g: clamp(sh.color.g),
      b: clamp(sh.color.b),
      a: clamp(sh.color.a === undefined ? 0.25 : sh.color.a),
    },
    offset: { x: sh.x || 0, y: sh.y || 0 },
    radius: Math.max(0, sh.blur || 0),
    spread: sh.spread || 0,
    visible: true,
    blendMode: 'NORMAL',
  };
}

/* ---------- шрифты ---------- */

function styleCandidates(weight, italic) {
  const w = Number(weight) || 400;
  let base;
  if (w >= 800) base = ['Black', 'Extra Bold', 'Bold', 'Regular'];
  else if (w >= 700) base = ['Bold', 'Semi Bold', 'Regular'];
  else if (w >= 600) base = ['Semi Bold', 'SemiBold', 'Demi Bold', 'Medium', 'Regular'];
  else if (w >= 500) base = ['Medium', 'Regular'];
  else if (w <= 300) base = ['Light', 'Regular'];
  else base = ['Regular'];
  return base.map(s => (italic ? s + ' Italic' : s));
}

async function resolveFont(family, weight, italic) {
  const key = `${family}|${weight}|${italic ? 1 : 0}`;
  if (state.fontCache.has(key)) return state.fontCache.get(key);

  const families = [];
  if (family) families.push(family);
  ['Inter', 'Roboto', 'Arial'].forEach(f => { if (!families.includes(f)) families.push(f); });

  const styles = styleCandidates(weight, italic);
  for (const fam of families) {
    for (const style of styles) {
      try {
        await figma.loadFontAsync({ family: fam, style });
        const found = { family: fam, style };
        state.fontCache.set(key, found);
        return found;
      } catch (e) { /* следующий вариант */ }
    }
  }
  await figma.loadFontAsync({ family: 'Inter', style: 'Regular' }).catch(() => {});
  const fallback = { family: 'Inter', style: 'Regular' };
  state.fontCache.set(key, fallback);
  return fallback;
}

/* ---------- изображения ---------- */

function base64ToBytes(b64) {
  const bin = atob(b64);
  const bytes = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
  return bytes;
}

async function imageHashFromUrl(url) {
  if (!url) return null;
  if (state.imageCache.has(url)) return state.imageCache.get(url);
  const promise = (async () => {
    try {
      if (url.startsWith('data:')) {
        const b64 = url.slice(url.indexOf(',') + 1);
        return figma.createImage(base64ToBytes(b64)).hash;
      }
      const res = await fetch(url);
      if (!res.ok) return null;
      const buf = await res.arrayBuffer();
      if (!buf.byteLength) return null;
      return figma.createImage(new Uint8Array(buf)).hash;
    } catch (e) {
      return null;
    }
  })();
  state.imageCache.set(url, promise);
  return promise;
}

async function prefetchImages(spec, acc) {
  if (!spec) return;
  if (spec.image && spec.image.src) acc.add(spec.image.src);
  const kids = spec.children || [];
  for (const c of kids) await prefetchImages(c, acc);
}

/* ---------- построение ---------- */

const SKIP_TEXT = /^\s*$/;

async function createTextNode(spec, parent) {
  const text = String(spec.text || '');
  if (SKIP_TEXT.test(text)) return null;

  const f = spec.font || {};
  const font = await resolveFont(f.family, f.weight, !!f.italic);

  const node = figma.createText();
  parent.appendChild(node);
  node.name = spec.name || 'text';

  node.fontName = font;
  try {
    node.characters = String(f.transform === 'uppercase' ? text.toUpperCase() : text);
  } catch (e) {
    node.characters = text;
  }
  node.fontSize = Math.max(1, f.size || 14);
  if (spec.singleLine) {
    // однострочный фрагмент не должен переноситься из-за другого шрифта
    node.textAutoResize = 'WIDTH_AND_HEIGHT';
  } else {
    node.textAutoResize = 'NONE';
    node.resize(Math.max(1, spec.w), Math.max(1, spec.h));
  }
  node.lineHeight = { unit: 'PIXELS', value: Math.max(1, f.lineHeight || Math.round((f.size || 14) * 1.3)) };
  if (f.letterSpacing) node.letterSpacing = { unit: 'PIXELS', value: f.letterSpacing };
  node.textAlignHorizontal = mapAlign(f.align);
  node.textAlignVertical = 'TOP';
  const fill = solid(f.color);
  if (fill) node.fills = [fill];
  if (f.decoration && /underline/i.test(f.decoration)) {
    try { node.textDecoration = 'UNDERLINE'; } catch (e) { /* noop */ }
  }

  node.x = spec.x;
  node.y = spec.y;
  state.stats.nodes++;
  return node;
}

function mapAlign(a) {
  if (a === 'center') return 'CENTER';
  if (a === 'right' || a === 'end') return 'RIGHT';
  if (a === 'justify') return 'JUSTIFIED';
  return 'LEFT';
}

async function createFrameNode(spec, parent) {
  const frame = figma.createFrame();
  parent.appendChild(frame);
  frame.name = spec.name || 'layer';
  frame.layoutMode = 'NONE';
  frame.resize(Math.max(1, spec.w), Math.max(1, spec.h));
  frame.x = spec.x;
  frame.y = spec.y;
  frame.clipsContent = !!spec.clip;

  const fills = [];
  if (spec.fill) {
    const s = solid(spec.fill.color);
    if (s) fills.push(s);
  }
  if (spec.gradient) {
    const g = gradientPaint(spec.gradient);
    if (g) fills.unshift(g);
  }
  if (spec.image) {
    const hash = await imageHashFromUrl(spec.image.src);
    if (hash) {
      fills.unshift({
        type: 'IMAGE',
        imageHash: hash,
        scaleMode: spec.image.fit === 'contain' ? 'FIT' : 'FILL',
        opacity: 1,
      });
      state.stats.images++;
    }
  }
  frame.fills = fills;

  if (spec.stroke && spec.stroke.weight > 0) {
    const s = solid(spec.stroke.color);
    if (s) {
      frame.strokes = [s];
      frame.strokeWeight = Math.max(0.5, spec.stroke.weight);
      frame.strokeAlign = 'INSIDE';
    }
  }

  if (spec.radius) {
    try { frame.cornerRadius = Math.max(0, spec.radius); } catch (e) { /* noop */ }
  }
  if (spec.opacity !== undefined && spec.opacity < 1) frame.opacity = Math.max(0.01, spec.opacity);
  if (spec.shadow) {
    const fx = dropShadow(spec.shadow);
    if (fx) frame.effects = [fx];
  }

  state.stats.nodes++;

  // инлайн SVG — отдельной нодой поверх фрейма
  if (spec.svg) {
    try {
      const svgNode = figma.createNodeFromSvg(spec.svg);
      parent.appendChild(svgNode);
      svgNode.name = 'svg: ' + (spec.name || '');
      svgNode.resize(Math.max(1, spec.w), Math.max(1, spec.h));
      svgNode.x = spec.x;
      svgNode.y = spec.y;
    } catch (e) {
      state.stats.errors++;
    }
  }

  const children = spec.children || [];
  for (const child of children) {
    await createNode(child, frame);
  }
  return frame;
}

async function createNode(spec, parent) {
  if (!spec) return null;
  try {
    if (spec.type === 'text') return await createTextNode(spec, parent);
    return await createFrameNode(spec, parent);
  } catch (e) {
    state.stats.errors++;
    console.warn('node failed', spec && spec.name, e && e.message);
    return null;
  }
}

/* ---------- страницы ---------- */

function uniquePageName(base) {
  let name = base;
  let i = 2;
  while (figma.root.children.some(p => p.type === 'PAGE' && p.name === name)) {
    name = `${base} (${i++})`;
  }
  return name;
}

async function importOne(entry) {
  const data = JSON.parse(entry.json);
  const baseName = (data.label || data.key || 'Страница') + (data.device === 'mobile' ? ' — Mobile' : ' — Desktop');
  const page = figma.createPage();
  page.name = uniquePageName(baseName);

  const wide = data.device === 'mobile' ? 520 : 1720;
  const root = figma.createFrame();
  root.name = `${data.label || data.key} — ${data.width}px`;
  root.resize(Math.max(1, data.width), Math.max(1, data.height));
  root.x = 80;
  root.y = 80;
  root.fills = [{ type: 'SOLID', color: { r: 1, g: 1, b: 1 } }];
  root.clipsContent = true;
  page.appendChild(root);

  post('progress', { text: `Страница «${page.name}»: подготовка изображений…` });
  const urls = new Set();
  await prefetchImages(data.root, urls);
  const list = Array.from(urls);
  for (let i = 0; i < list.length; i += 6) {
    await Promise.all(list.slice(i, i + 6).map(u => imageHashFromUrl(u)));
    post('progress', { text: `Изображения: ${Math.min(i + 6, list.length)} / ${list.length}` });
  }

  // растровая подложка (необязательно)
  if (entry.screenshotB64) {
    try {
      const hash = figma.createImage(base64ToBytes(entry.screenshotB64)).hash;
      const shot = figma.createRectangle();
      shot.name = 'screenshot (подложка)';
      shot.resize(Math.max(1, data.width), Math.max(1, data.height));
      shot.fills = [{ type: 'IMAGE', imageHash: hash, scaleMode: 'FILL' }];
      shot.x = 0;
      shot.y = 0;
      root.appendChild(shot);
      shot.visible = false;
    } catch (e) {
      state.stats.errors++;
    }
  }

  // слои вёрстки
  const children = (data.root && data.root.children) || [];
  const total = children.length;
  for (let i = 0; i < children.length; i++) {
    const child = children[i];
    await createNode(child, root);
    if (i % 20 === 0) {
      post('progress', { text: `«${page.name}»: ${i} / ${total}` });
      await new Promise(r => setTimeout(r, 0));
    }
  }

  return { page, root, width: wide };
}

/* ---------- сообщения UI ---------- */

figma.ui.onmessage = async msg => {
  if (msg.type === 'cancel') {
    figma.closePlugin();
    return;
  }
  if (msg.type !== 'import') return;

  state.stats = { nodes: 0, images: 0, errors: 0 };
  const created = [];
  post('start', { total: msg.pages.length });

  for (let i = 0; i < msg.pages.length; i++) {
    const entry = msg.pages[i];
    post('progress', { text: `[${i + 1}/${msg.pages.length}] ${entry.name}` });
    try {
      const page = await importOne(entry);
      created.push(page);
      post('progress', { text: `Готово: ${page.page.name} (${state.stats.nodes} слоёв)` });
    } catch (e) {
      state.stats.errors++;
      post('log', { text: `Ошибка «${entry.name}»: ${e.message}` });
    }
  }

  if (created.length) {
    figma.currentPage = created[0].page;
    figma.viewport.scrollAndZoomIntoView([created[0].root]);
  }
  post('done', {
    pages: created.length,
    nodes: state.stats.nodes,
    images: state.stats.images,
    errors: state.stats.errors,
  });
};
