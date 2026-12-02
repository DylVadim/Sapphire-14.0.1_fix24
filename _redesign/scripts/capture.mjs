/**
 * Снимает полные скриншоты страниц стенда + извлекает DOM-дерево со стилями
 * для импорта в Figma (плагин _redesign/figma-plugin).
 *
 * Запуск:
 *   node _redesign/scripts/capture.mjs
 *   node _redesign/scripts/capture.mjs --pages product,cart --device desktop
 *   node _redesign/scripts/capture.mjs --device mobile
 */
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import fs from 'node:fs/promises';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const WEB_ROOT = path.resolve(ROOT, '..', 'AdvantShop.Web');
const OUT = path.join(ROOT, 'out');
const require = createRequire(path.join(WEB_ROOT, 'package.json'));
const { chromium, devices } = require('playwright-core');

const BASE = process.env.STAND_URL || 'http://localhost:8848';

// страница карточки (товар с реальными фото на стенде)
const PRODUCT_URL = '/products/shtikhel-sapfir-onglette-5-0-hss';
// товар, который кладём в корзину для /cart и /checkout
const CART_SEED_URL = '/products/molotok-kozhanyi-38kh76-mm-170-gr';

const TARGETS = [
  { key: 'product', label: 'Карточка товара', url: PRODUCT_URL },
  { key: 'cart', label: 'Корзина', url: '/cart', ensureCart: true },
  { key: 'checkout', label: 'Оформление заказа', url: '/checkout', ensureCart: true },
];

function parseArgs() {
  const args = process.argv.slice(2);
  const get = (name, def) => {
    const i = args.indexOf(`--${name}`);
    return i >= 0 && args[i + 1] ? args[i + 1] : def;
  };
  return {
    pages: get('pages', 'product,cart,checkout').split(',').map(s => s.trim()).filter(Boolean),
    device: get('device', 'desktop'),
    dpr: Number(get('dpr', '2')),
    headless: get('headed', '0') !== '1',
    guest: get('guest', '0') === '1',
  };
}

/** Подготовка страницы: шрифты, картинки, прокрутка, отключение анимаций. */
async function prepare(page) {
  await page.addStyleTag({
    content: `*,*::before,*::after{animation-duration:0s!important;animation-delay:0s!important;
      transition-duration:0s!important;transition-delay:0s!important;scroll-behavior:auto!important}`,
  }).catch(() => {});

  // прокрутить весь документ, чтобы дозагрузились lazy-картинки
  await page.evaluate(async () => {
    const step = Math.round(window.innerHeight * 0.8);
    for (let y = 0; y < document.documentElement.scrollHeight; y += step) {
      window.scrollTo(0, y);
      await new Promise(r => setTimeout(r, 120));
    }
    window.scrollTo(0, 0);
  }).catch(() => {});

  await page.waitForTimeout(600);

  // дождаться асинхронных блоков оформления заказа (Angular-компоненты)
  await page.waitForFunction(
    () => !/Загрузка способов (доставки|оплаты)/i.test(document.body.innerText || ''),
    null,
    { timeout: 25000 },
  ).catch(() => console.warn('  блоки доставки/оплаты не догрузились'));

  // дождаться изображений (best effort)
  await page.evaluate(async () => {
    const imgs = Array.from(document.images).filter(i => !i.complete);
    await Promise.race([
      Promise.all(imgs.map(i => new Promise(r => { i.onload = i.onerror = r; }))),
      new Promise(r => setTimeout(r, 6000)),
    ]);
  }).catch(() => {});

  await page.waitForTimeout(400);

  // свернуть раскрытые <details> (мобильный список магазинов): Angular умеет
  // открывать их повторно, поэтому прячем содержимое жёстко, инлайново
  await page.evaluate(() => {
    document.querySelectorAll('details').forEach(d => {
      try {
        d.open = false;
        for (const ch of d.children) {
          if (ch.tagName !== 'SUMMARY') ch.style.setProperty('display', 'none', 'important');
        }
      } catch { /* noop */ }
    });
  }).catch(() => {});

  // убрать служебные оверлеи, не относящиеся к вёрстке страницы
  await page.evaluate(() => {
    document.querySelectorAll('.modal-backdrop, adv-notify, .notify-popup, .toast, .cookies-policy').forEach(el => {
      try { el.remove(); } catch { /* noop */ }
    });
    document.querySelectorAll('div,section,aside').forEach(el => {
      if (el.children.length > 40) return;
      const cs = getComputedStyle(el);
      if (cs.position !== 'fixed' && cs.position !== 'absolute') return;
      if (/Ваш город|Мы используем cookies/i.test(el.innerText || '')) {
        try { el.remove(); } catch { /* noop */ }
      }
    });
  }).catch(() => {});

  // элементы position:fixed, прижатые к низу вьюпорта (мобильный таб-бар, панель заказа),
  // на full-page скриншоте «зависают» в середине. Прибиваем их к низу документа.
  await page.evaluate(() => {
    const docH = Math.max(document.documentElement.scrollHeight, document.body.scrollHeight);
    const vh = window.innerHeight;
    const list = Array.from(document.querySelectorAll('body *'));
    for (const el of list) {
      const cs = getComputedStyle(el);
      if (cs.position !== 'fixed' || cs.display === 'none' || cs.visibility === 'hidden') continue;
      const r = el.getBoundingClientRect();
      if (r.width < 40 || r.height < 24) continue;
      if (r.bottom < vh - 4) continue; // не прижат к низу — не трогаем
      const op = el.offsetParent;
      const opTop = op ? op.getBoundingClientRect().top + window.scrollY : 0;
      el.style.setProperty('position', 'absolute', 'important');
      el.style.setProperty('bottom', 'auto', 'important');
      el.style.setProperty('top', Math.max(0, docH - r.height - opTop) + 'px', 'important');
    }
  }).catch(() => {});
}

/** Скачивает картинки и вставляет их в дерево как data URI: Figma-плагин
 *  не может тянуть localhost из-за CORS, поэтому забираем их здесь. */
async function inlineImages(tree) {
  const srcs = new Set();
  const collect = n => {
    if (n.image && n.image.src && /^https?:/i.test(n.image.src)) srcs.add(n.image.src);
    (n.children || []).forEach(collect);
  };
  collect(tree.root);

  const map = new Map();
  for (const src of srcs) {
    try {
      const res = await fetch(src);
      if (!res.ok) { console.warn('  img 404:', src); continue; }
      const buf = Buffer.from(await res.arrayBuffer());
      if (buf.length > 3 * 1024 * 1024) continue;
      const type = res.headers.get('content-type') || 'image/png';
      map.set(src, `data:${type.split(';')[0]};base64,${buf.toString('base64')}`);
    } catch (e) {
      console.warn('  img error:', src, e.message);
    }
  }

  const apply = n => {
    if (n.image && n.image.src && map.has(n.image.src)) n.image.src = map.get(n.image.src);
    (n.children || []).forEach(apply);
  };
  apply(tree.root);
  return map.size;
}

async function ensureCart(page) {
  await page.goto(BASE + CART_SEED_URL, { waitUntil: 'domcontentloaded', timeout: 60000 });
  await page.waitForTimeout(1500);

  const already = await page.evaluate(() => {
    const a = document.querySelector('a[href="/cart"], a[href$="/cart"]');
    return /[1-9]\d*/.test((a && a.textContent) || '');
  }).catch(() => false);
  if (already) {
    console.log('  товар уже в корзине');
    return;
  }

  const btn = page.locator('button.cart-add__button-add.btn-middle:visible').first();
  if (await btn.count()) {
    await btn.click({ timeout: 10000 }).catch(e => console.warn('  cart click:', e.message));
    await page.waitForTimeout(2000);
    const inCart = await page.evaluate(() => {
      const a = document.querySelector('a[href="/cart"], a[href$="/cart"]');
      return /[1-9]\d*/.test((a && a.textContent) || '');
    }).catch(() => false);
    console.log(`  товар в корзине: ${inCart ? 'да' : 'НЕ УДАЛОСЬ'}`);
  } else {
    console.warn('  кнопка «В корзину» не найдена');
  }
}

/** Извлекает дерево отрисовки для Figma. Выполняется в браузере. */
function extractTree() {
  const SKIP = new Set(['SCRIPT', 'STYLE', 'LINK', 'META', 'NOSCRIPT', 'TEMPLATE', 'IFRAME', 'CANVAS', 'VIDEO', 'AUDIO', 'OBJECT', 'EMBED']);
  const SEMANTIC = new Set(['HEADER', 'NAV', 'MAIN', 'SECTION', 'ARTICLE', 'ASIDE', 'FOOTER', 'FORM', 'TABLE', 'UL', 'OL', 'DETAILS']);
  const MAX_NODES = 4500;
  let count = 0;

  const px = v => {
    const n = parseFloat(v);
    return Number.isFinite(n) ? n : 0;
  };

  function parseColor(c) {
    if (!c) return null;
    const m = String(c).match(/rgba?\(([^)]+)\)/);
    if (!m) return null;
    const p = m[1].split(/[,\s/]+/).filter(Boolean).map(Number);
    if (p.length < 3 || p.some(Number.isNaN)) return null;
    return { r: p[0] / 255, g: p[1] / 255, b: p[2] / 255, a: p.length > 3 ? p[3] : 1 };
  }

  function parseGradient(bgImage) {
    const m = String(bgImage).match(/linear-gradient\(([^]*)\)/);
    if (!m) return null;
    const body = m[1];
    const parts = [];
    let depth = 0, cur = '';
    for (const ch of body) {
      if (ch === '(') depth++;
      if (ch === ')') depth--;
      if (ch === ',' && depth === 0) { parts.push(cur.trim()); cur = ''; } else cur += ch;
    }
    if (cur.trim()) parts.push(cur.trim());

    let angle = 180;
    const first = parts[0];
    if (/^-?[\d.]+deg$/.test(first)) { angle = parseFloat(first); parts.shift(); }
    else if (first === 'to top') { angle = 0; parts.shift(); }
    else if (first === 'to right') { angle = 90; parts.shift(); }
    else if (first === 'to bottom') { angle = 180; parts.shift(); }
    else if (first === 'to left') { angle = 270; parts.shift(); }

    const stops = [];
    for (const p of parts.slice(0, 6)) {
      const cm = p.match(/rgba?\([^)]*\)|#[0-9a-f]{3,8}/i);
      if (!cm) continue;
      let col = cm[0];
      if (col[0] === '#') {
        let h = col.slice(1);
        if (h.length === 3) h = h.split('').map(c => c + c).join('');
        col = `rgb(${parseInt(h.slice(0, 2), 16)},${parseInt(h.slice(2, 4), 16)},${parseInt(h.slice(4, 6), 16)})`;
      }
      const c = parseColor(col);
      if (!c) continue;
      const posM = p.replace(cm[0], '').match(/(-?[\d.]+)%/);
      stops.push({ color: c, position: posM ? parseFloat(posM[1]) / 100 : null });
    }
    if (stops.length < 2) return null;
    stops.forEach((s, i) => { if (s.position == null) s.position = i / (stops.length - 1); });
    // CSS: 0deg = вверх. Figma: 0 = слева-направо, против часовой.
    const figmaAngle = ((90 - angle) % 360 + 360) % 360;
    return { stops, angle: figmaAngle };
  }

  function parseShadow(v) {
    if (!v || v === 'none') return null;
    const first = v.split(/,(?![^(]*\))/)[0];
    const c = parseColor(first);
    if (!c) return null;
    const nums = (first.match(/-?[\d.]+px/g) || []).map(px);
    if (nums.length < 2) return null;
    return { color: c, x: nums[0] || 0, y: nums[1] || 0, blur: nums[2] || 0, spread: nums[3] || 0 };
  }

  const hasPua = s => /[\uE000-\uF8FF]/.test(s);

  function layerName(el) {
    const cls = (el.getAttribute('class') || '').split(/\s+/).filter(Boolean).slice(0, 2).join('.');
    return el.tagName.toLowerCase() + (el.id ? '#' + el.id : '') + (cls ? '.' + cls : '');
  }

  function nodeFromRect(rect, origin, base) {
    return {
      ...base,
      x: Math.round((rect.left + window.scrollX - origin.x) * 100) / 100,
      y: Math.round((rect.top + window.scrollY - origin.y) * 100) / 100,
      w: Math.round(rect.width * 100) / 100,
      h: Math.round(rect.height * 100) / 100,
    };
  }

  function isBlockDisplay(d) {
    if (!d || d === 'contents') return false;
    return !(d.startsWith('inline') && !['inline-block', 'inline-flex', 'inline-grid', 'inline-table'].includes(d));
  }

  // inline-элемент, который сам рисует фон/рамку/тень, становится отдельным слоем,
  // и его текст не должен попадать в родителя
  function hasVisualStyle(cs) {
    const bg = parseColor(cs.backgroundColor);
    return (bg && bg.a > 0.02) ||
      (cs.backgroundImage && cs.backgroundImage !== 'none') ||
      (cs.boxShadow && cs.boxShadow !== 'none') ||
      (parseFloat(cs.borderTopWidth) > 0 && cs.borderTopStyle !== 'none') ||
      (parseFloat(cs.borderLeftWidth) > 0 && cs.borderLeftStyle !== 'none');
  }

  const r2 = v => Math.round(v * 100) / 100;

  // Разбивает текстовый узел на строки по фактическому расположению символов.
  function splitTextNodeLines(textNode) {
    const raw = textNode.nodeValue || '';
    const range = document.createRange();
    const lines = [];
    let cur = null;
    for (let i = 0; i < raw.length; i++) {
      range.setStart(textNode, i);
      range.setEnd(textNode, i + 1);
      const r = range.getBoundingClientRect();
      if (!r.width && !r.height) continue;
      if (!cur || Math.abs(r.top - cur.top) > 1) {
        cur = { top: r.top, left: r.left, right: r.right, bottom: r.bottom, text: raw[i] };
        lines.push(cur);
      } else {
        cur.right = Math.max(cur.right, r.right);
        cur.bottom = Math.max(cur.bottom, r.bottom);
        cur.text += raw[i];
      }
    }
    return lines
      .map(l => ({ ...l, text: l.text.replace(/\s+/g, ' ').trim() }))
      .filter(l => l.text.length > 0);
  }

  // Текстовые слои создаются по текстовым узлам, а не по элементам:
  // так фрагменты внутри inline-элементов (strong, a, span) встают на свои места
  // и не дублируются в контейнерах.
  function addTextLayers(el, origin, out) {
    if (count >= MAX_NODES) return;
    const walk = node => {
      for (const n of node.childNodes) {
        if (n.nodeType === 3) {
          const raw = n.nodeValue || '';
          if (!raw.trim() || hasPua(raw)) continue;
          const text = raw.replace(/\s+/g, ' ').trim();
          if (!text) continue;

          const range = document.createRange();
          range.selectNodeContents(n);
          const rects = Array.from(range.getClientRects()).filter(r => r.width > 0.5 && r.height > 0.5);
          if (!rects.length) continue;

          const left = Math.min(...rects.map(r => r.left));
          const top = Math.min(...rects.map(r => r.top));
          const right = Math.max(...rects.map(r => r.right));
          const bottom = Math.max(...rects.map(r => r.bottom));
          const maxLine = Math.max(...rects.map(r => r.width));
          const parentEl = n.parentElement;
          const pcs = getComputedStyle(parentEl);

          // многострочный фрагмент, начинающийся не с левого края (хвост абзаца
          // после ссылки/жирного) — раскладываем построчно, иначе строки наложатся
          if (rects.length > 1 && rects[0].left > left + 2) {
            for (const line of splitTextNodeLines(n)) {
              if (!line.text) continue;
              out.push({
                type: 'text',
                name: 'text: ' + line.text.slice(0, 32),
                x: r2(line.left + window.scrollX - origin.x),
                y: r2(line.top + window.scrollY - origin.y),
                w: r2(line.right - line.left + 2),
                h: r2(Math.max(line.bottom - line.top, px(pcs.fontSize) || 12)),
                singleLine: true,
                text: line.text,
                font: fontOf(pcs),
                opacity: 1,
                children: [],
              });
              count++;
            }
            continue;
          }

          out.push({
            type: 'text',
            name: 'text: ' + text.slice(0, 32),
            x: r2(left + window.scrollX - origin.x),
            y: r2(top + window.scrollY - origin.y),
            w: r2(Math.max(maxLine + 2, right - left)),
            h: r2(Math.max(bottom - top, px(pcs.fontSize) || 12)),
            singleLine: rects.length === 1,
            text,
            font: fontOf(pcs),
            opacity: 1,
            children: [],
          });
          count++;
          continue;
        }
        if (n.nodeType !== 1) continue;
        const tag = n.tagName;
        if (SKIP.has(tag) || tag === 'BR') continue;
        if (tag === 'IMG' || tag === 'SVG' || ['INPUT', 'SELECT', 'TEXTAREA'].includes(tag)) continue;
        const ccs = getComputedStyle(n);
        if (ccs.display === 'none' || ccs.visibility === 'hidden') continue;
        if (isBlockDisplay(ccs.display)) continue; // block-потомки идут отдельными слоями
        if (hasVisualStyle(ccs)) continue;          // у него будет свой фрейм и свой текст
        walk(n);
      }
    };
    walk(el);
  }

  function processElement(el, origin, out, depth) {
    if (count >= MAX_NODES || depth > 30) return;
    if (SKIP.has(el.tagName)) return;

    const cs = getComputedStyle(el);
    if (cs.display === 'none' || cs.visibility === 'hidden') return;
    const rect = el.getBoundingClientRect();
    if (parseFloat(cs.opacity) < 0.02) return;

    // display:contents / нулевой бокс — сам ничего не рисует, но дети видны
    if (rect.width < 0.5 || rect.height < 0.5) {
      for (const child of el.children) processElement(child, origin, out, depth + 1);
      return;
    }

    const isImg = el.tagName === 'IMG';    const isSvg = el.tagName.toLowerCase() === 'svg';
    const isField = ['INPUT', 'TEXTAREA', 'SELECT'].includes(el.tagName);
    const bgColor = parseColor(cs.backgroundColor);
    const bgImage = cs.backgroundImage && cs.backgroundImage !== 'none' ? cs.backgroundImage : '';
    const gradient = bgImage ? parseGradient(bgImage) : null;
    const bgUrl = bgImage ? (bgImage.match(/url\(["']?(.*?)["']?\)/) || [])[1] : null;
    const bw = {
      t: px(cs.borderTopWidth), r: px(cs.borderRightWidth),
      b: px(cs.borderBottomWidth), l: px(cs.borderLeftWidth),
    };
    const hasBorder = (bw.t + bw.r + bw.b + bw.l) > 0 && cs.borderTopStyle !== 'none';
    const shadow = parseShadow(cs.boxShadow);

    // иконки-шрифты (Font Awesome) и CSS-маски в Figma не переносятся:
    // маленький элемент с PUA-глифом/псевдоэлементом рисуем пропуском,
    // иначе на его месте получается чёрный квадрат
    if (rect.width <= 48 && rect.height <= 48) {
      const after = getComputedStyle(el, '::after');
      const before = getComputedStyle(el, '::before');
      const pseudo = `${after.content || ''} ${before.content || ''}`;
      const pua = hasPua(el.textContent || '') || hasPua(pseudo);
      const noKids = el.children.length === 0;
      const masked = cs.maskImage && cs.maskImage !== 'none';
      const webkitMasked = cs.webkitMaskImage && cs.webkitMaskImage !== 'none';
      if ((noKids && pua) || masked || webkitMasked) return;
    }

    const semantic = SEMANTIC.has(el.tagName) && el.children.length > 0;
    const significant = isImg || isSvg || isField ||
      (bgColor && bgColor.a > 0.02) || gradient || bgUrl || hasBorder || shadow || semantic;

    const inline = !isBlockDisplay(cs.display);

    if (!significant) {
      if (!inline) addTextLayers(el, origin, out);
      for (const child of el.children) processElement(child, origin, out, depth + 1);
      return;
    }

    // поля ввода рисуем как прямоугольник с текстом
    if (isField) {
      const value = el.tagName === 'SELECT'
        ? (el.selectedOptions && el.selectedOptions[0] ? el.selectedOptions[0].textContent : '')
        : (el.value || el.getAttribute('placeholder') || '');
      if (!value) {
        const frame = nodeFromRect(rect, origin, {
          type: 'frame', name: layerName(el), radius: parseRadius(cs),
          fill: bgColor && bgColor.a > 0.02 ? { type: 'solid', color: bgColor } : null,
          stroke: hasBorder ? { color: parseColor(cs.borderTopColor) || { r: 0, g: 0, b: 0, a: 1 }, weight: bw.t || bw.l || 1 } : null,
          opacity: 1, clip: true, children: [],
        });
        out.push(frame); count++;
        return;
      }
      const frame = nodeFromRect(rect, origin, {
        type: 'frame', name: layerName(el), radius: parseRadius(cs),
        fill: bgColor && bgColor.a > 0.02 ? { type: 'solid', color: bgColor } : null,
        stroke: hasBorder ? { color: parseColor(cs.borderTopColor) || { r: 0, g: 0, b: 0, a: 1 }, weight: bw.t || bw.l || 1 } : null,
        opacity: 1, clip: true, children: [],
      });
      count++;
      frame.children.push({
        type: 'text', name: 'value',
        x: px(cs.paddingLeft), y: px(cs.paddingTop),
        w: Math.max(1, rect.width - px(cs.paddingLeft) - px(cs.paddingRight)),
        h: Math.max(1, rect.height - px(cs.paddingTop) - px(cs.paddingBottom)),
        text: value, font: fontOf(cs), opacity: 1, children: [],
      });
      out.push(frame);
      return;
    }

    const frame = nodeFromRect(rect, origin, {
      type: 'frame',
      name: layerName(el),
      fill: bgColor && bgColor.a > 0.02 ? { type: 'solid', color: bgColor } : null,
      gradient,
      stroke: hasBorder ? { color: parseColor(cs.borderTopColor) || { r: 0, g: 0, b: 0, a: 1 }, weight: bw.t || bw.l || 1 } : null,
      radius: parseRadius(cs),
      opacity: parseFloat(cs.opacity),
      shadow,
      clip: cs.overflow !== 'visible' && !['BODY', 'HTML'].includes(el.tagName) && !el.classList.contains('wrapper'),
      image: null,
      children: [],
    });

    if (!hasBorder && cs.borderTopWidth !== '0px' && bw.t === 0) frame.stroke = null;

    const frameOrigin = { x: rect.left + window.scrollX, y: rect.top + window.scrollY };

    if (isImg) {
      frame.image = {
        src: el.currentSrc || el.src,
        fit: cs.objectFit || 'fill',
        radius: parseRadius(cs),
      };
    } else if (bgUrl) {
      frame.image = { src: new URL(bgUrl, location.href).href, fit: bgSizeToFit(cs.backgroundSize), radius: parseRadius(cs) };
    } else if (isSvg) {
      const svg = el.outerHTML;
      if (svg.length < 120000) frame.svg = svg;
    }

    addTextLayers(el, frameOrigin, frame.children);

    // дети
    const childOrigin = { x: frameOrigin.x, y: frameOrigin.y };
    for (const child of el.children) {
      if (SKIP.has(child.tagName)) continue;
      processElement(child, childOrigin, frame.children, depth + 1);
    }

    out.push(frame);
    count++;
  }

  function bgSizeToFit(v) {
    if (!v) return 'cover';
    if (v.includes('contain')) return 'contain';
    if (v.includes('cover')) return 'cover';
    return 'fill';
  }

  function parseRadius(cs) {
    const v = cs.borderTopLeftRadius;
    if (!v) return 0;
    if (v.includes('%')) return 999;
    return px(v);
  }

  function fontOf(cs) {
    const lh = cs.lineHeight === 'normal' ? Math.round(parseFloat(cs.fontSize) * 1.35) : px(cs.lineHeight);
    return {
      family: (cs.fontFamily || '').split(',')[0].replace(/["']/g, '').trim(),
      size: px(cs.fontSize),
      weight: Number(cs.fontWeight) || 400,
      lineHeight: lh,
      letterSpacing: cs.letterSpacing === 'normal' ? 0 : px(cs.letterSpacing),
      color: parseColor(cs.color) || { r: 0, g: 0, b: 0, a: 1 },
      align: cs.textAlign || 'left',
      italic: cs.fontStyle === 'italic',
      transform: cs.textTransform,
      decoration: cs.textDecorationLine,
    };
  }

  const body = document.body;
  const root = {
    type: 'frame', name: 'page',
    x: 0, y: 0,
    w: Math.max(document.documentElement.scrollWidth, body.scrollWidth),
    h: Math.max(document.documentElement.scrollHeight, body.scrollHeight),
    fill: null, opacity: 1, clip: false, children: [],
  };
  processElement(body, { x: 0, y: 0 }, root.children, 0);

  let total = 0;
  const walk = n => { total++; (n.children || []).forEach(walk); };
  root.children.forEach(walk);

  return {
    url: location.href,
    title: document.title,
    scrollHeight: Math.max(document.documentElement.scrollHeight, body.scrollHeight),
    scrollWidth: Math.max(document.documentElement.scrollWidth, body.scrollWidth),
    total,
    root,
  };
}

async function main() {
  const opts = parseArgs();
  const targets = TARGETS.filter(t => opts.pages.includes(t.key));
  if (!targets.length) throw new Error('Нет страниц для съёмки');

  const isMobile = opts.device === 'mobile';
  const desktopUA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36';
  const iphone = devices['iPhone 13'];

  // авторизованное состояние (иначе гостевое оформление падает на стенде)
  let storageState;
  if (!opts.guest) {
    try {
      storageState = JSON.parse(await fs.readFile(path.join(ROOT, 'state.json'), 'utf8'));
    } catch {
      console.warn('state.json не найден — снимаю как гость');
    }
  }

  const browser = await chromium.launch({ headless: opts.headless });
  const context = await browser.newContext({
    viewport: isMobile ? { width: 390, height: 844 } : { width: 1440, height: 900 },
    deviceScaleFactor: opts.dpr,
    isMobile,
    hasTouch: isMobile,
    userAgent: isMobile ? iphone.userAgent : desktopUA,
    locale: 'ru-RU',
    timezoneId: 'Europe/Moscow',
    colorScheme: 'light',
    storageState,
  });

  const page = await context.newPage();
  page.setDefaultTimeout(30000);

  await fs.mkdir(path.join(OUT, 'shots'), { recursive: true });
  await fs.mkdir(path.join(OUT, 'trees'), { recursive: true });

  const manifest = [];

  for (const t of targets) {
    const suffix = opts.device;
    process.stdout.write(`\n=== ${t.label} (${opts.device}) ===\n`);
    if (t.ensureCart) {
      await ensureCart(page).catch(e => console.warn('cart seed:', e.message));
    }

    await page.goto(BASE + t.url, { waitUntil: 'domcontentloaded', timeout: 60000 });
    await page.waitForTimeout(1200);
    await prepare(page);

    const finalUrl = page.url();
    const metrics = await page.evaluate(() => ({
      h: Math.max(document.documentElement.scrollHeight, document.body.scrollHeight),
      w: Math.max(document.documentElement.scrollWidth, document.body.scrollWidth),
      title: document.title,
    }));
    console.log(`  ${finalUrl} | ${metrics.w}x${metrics.h}`);

    const baseName = `${t.key}--${suffix}`;
    const shotPath = path.join(OUT, 'shots', `${baseName}.png`);

    // снять в 2x (dpr), но не более 32000 px по стороне
    const maxH = 32000 / opts.dpr;
    if (metrics.h > maxH) {
      console.warn(`  высота ${metrics.h}px > лимита, скриншот будет обрезан`);
    }

    await page.screenshot({
      path: shotPath,
      fullPage: true,
      animations: 'disabled',
      caret: 'hide',
      scale: 'device',
      timeout: 120000,
    }).catch(async e => {
      console.warn('  fullPage не удался, снимаю по частям:', e.message);
      await page.screenshot({ path: shotPath, fullPage: false, scale: 'device' });
    });

    const tree = await page.evaluate(extractTree);
    const inlined = await inlineImages(tree);
    console.log(`  изображений встроено: ${inlined}`);
    const treePath = path.join(OUT, 'trees', `${baseName}.json`);
    await fs.writeFile(treePath, JSON.stringify({
      key: t.key,
      label: t.label,
      device: opts.device,
      width: metrics.w,
      height: metrics.h,
      url: finalUrl,
      screenshot: path.basename(shotPath),
      ...tree,
    }), 'utf8');

    manifest.push({
      key: t.key,
      label: t.label,
      device: opts.device,
      url: finalUrl,
      width: metrics.w,
      height: metrics.h,
      screenshot: path.basename(shotPath),
      tree: path.basename(treePath),
      nodes: tree.total,
    });
    console.log(`  nodes: ${tree.total}`);
  }

  await browser.close();

  const manifestPath = path.join(OUT, `manifest--${opts.device}.json`);
  await fs.writeFile(manifestPath, JSON.stringify(manifest, null, 2), 'utf8');
  console.log('\nГотово:', manifestPath);
}

main().catch(e => { console.error(e); process.exit(1); });
