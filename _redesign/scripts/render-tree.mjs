/**
 * Контрольный рендер JSON-дерева в HTML — быстрый способ увидеть,
 * что координаты и стили извлечены правильно, не открывая Figma.
 *
 *   node _redesign/scripts/render-tree.mjs --file product--desktop
 *   node _redesign/scripts/render-tree.mjs            # все деревья
 */
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import fs from 'node:fs/promises';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const TREES = path.join(ROOT, 'out', 'trees');
const RENDER = path.join(ROOT, 'out', 'render');
const WEB_ROOT = path.resolve(ROOT, '..', 'AdvantShop.Web');
const require = createRequire(path.join(WEB_ROOT, 'package.json'));
const { chromium } = require('playwright-core');

const esc = s => String(s || '')
  .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
  .replace(/"/g, '&quot;');

const rgba = c => (c ? `rgba(${Math.round(c.r * 255)},${Math.round(c.g * 255)},${Math.round(c.b * 255)},${c.a === undefined ? 1 : c.a})` : 'transparent');

function styleFor(spec) {
  const st = [
    'position:absolute',
    `left:${spec.x}px`, `top:${spec.y}px`,
    `width:${spec.w}px`, `height:${spec.h}px`,
    'box-sizing:border-box',
  ];
  if (spec.type === 'text') {
    const f = spec.font || {};
    st.push(
      `font-family:'${(f.family || 'Arial').replace(/'/g, '')}',Arial,sans-serif`,
      `font-size:${f.size || 14}px`,
      `font-weight:${f.weight || 400}`,
      `line-height:${f.lineHeight || Math.round((f.size || 14) * 1.3)}px`,
      `letter-spacing:${f.letterSpacing || 0}px`,
      `color:${rgba(f.color)}`,
      `text-align:${f.align || 'left'}`,
      `white-space:${spec.singleLine ? 'nowrap' : 'pre-wrap'}`,
      'overflow:visible',
    );
    if (f.italic) st.push('font-style:italic');
    if (f.transform === 'uppercase') st.push('text-transform:uppercase');
    return st.join(';');
  }
  if (spec.fill) st.push(`background:${rgba(spec.fill.color)}`);
  if (spec.gradient) {
    const stops = spec.gradient.stops.map(x => `${rgba(x.color)} ${Math.round(x.position * 100)}%`).join(',');
    st.push(`background-image:linear-gradient(${spec.gradient.angle || 0}deg,${stops})`);
  }
  if (spec.stroke && spec.stroke.weight) {
    st.push(`border:${spec.stroke.weight}px solid ${rgba(spec.stroke.color)}`);
    st.push(`border-radius:${spec.radius || 0}px`);
  } else if (spec.radius) {
    st.push(`border-radius:${spec.radius}px`);
  }
  if (spec.clip) st.push('overflow:hidden');
  if (spec.opacity !== undefined && spec.opacity < 1) st.push(`opacity:${spec.opacity}`);
  if (spec.shadow) {
    const sh = spec.shadow;
    st.push(`box-shadow:${sh.x}px ${sh.y}px ${sh.blur}px ${sh.spread}px ${rgba(sh.color)}`);
  }
  return st.join(';');
}

function renderNode(spec) {
  if (!spec) return '';
  if (spec.type === 'text') {
    return `<div style="${styleFor(spec)}">${esc(spec.text)}</div>`;
  }
  const kids = (spec.children || []).map(renderNode).join('');
  const img = spec.image
    ? `<img src="${esc(spec.image.src)}" style="position:absolute;inset:0;width:100%;height:100%;object-fit:${spec.image.fit || 'fill'}" />`
    : '';
  const svg = spec.svg || '';
  return `<div style="${styleFor(spec)}">${img}${kids}${svg}</div>`;
}

async function renderFile(file) {
  const data = JSON.parse(await fs.readFile(path.join(TREES, file), 'utf8'));
  const html = `<!doctype html><html><head><meta charset="utf-8"><style>
    body{margin:0;background:#fff}
    #page{position:relative;width:${data.width}px;height:${data.height}px;background:#fff;overflow:hidden}
  </style></head><body><div id="page">${(data.root.children || []).map(renderNode).join('')}</div></body></html>`;
  const out = file.replace('.json', '.html');
  await fs.writeFile(path.join(RENDER, out), html, 'utf8');
  return { data, out: path.join(RENDER, out) };
}

async function main() {
  const args = process.argv.slice(2);
  const i = args.indexOf('--file');
  await fs.mkdir(RENDER, { recursive: true });
  const files = i >= 0 ? [args[i + 1] + '.json']
    : (await fs.readdir(TREES)).filter(f => f.endsWith('.json'));

  const browser = await chromium.launch();
  for (const file of files) {
    const { data, out } = await renderFile(file);
    const png = out.replace('.html', '.png');
    const p = await browser.newPage({ viewport: { width: data.width, height: 900 }, deviceScaleFactor: 2 });
    await p.goto('file:///' + out.replace(/\\/g, '/'), { waitUntil: 'load' });
    await p.waitForTimeout(600);
    await p.screenshot({ path: png, fullPage: true });
    await p.close();
    console.log('rendered', path.basename(png));
  }
  await browser.close();
}

main().catch(e => { console.error(e); process.exit(1); });
