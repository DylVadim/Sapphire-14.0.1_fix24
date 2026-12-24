import fs from 'node:fs';
import path from 'node:path';

/**
 * Проверка, что критический CSS реально собран для Neo (desktop + mobile).
 * Используется в `npm run styles` и вручную перед приёмкой/деплоем.
 * Vadim_Dyl_381073705
 */
const templateRoot = path.resolve(process.cwd(), 'Templates/Neo');
const required = [
    'home.critical.css',
    'catalog.critical.css',
    'product.critical.css',
    // Vadim_Dyl_394482551: плитка на /productlist/* берёт asset productList —
    // без файла страница до загрузки commonTemplate показывала плитку по центру, затем выравнивала.
    'productList.critical.css',
    'cart.critical.css',
    'checkout.critical.css',
    'login.critical.css',
    'staticpage.critical.css',
    'newsItem.critical.css',
];
const targets = [
    path.join(templateRoot, '_criticalcss'),
    path.join(templateRoot, 'Areas', 'Mobile', '_criticalcss'),
];

let failed = false;

for (const dir of targets) {
    for (const file of required) {
        const filePath = path.join(dir, file);
        if (!fs.existsSync(filePath)) {
            // eslint-disable-next-line no-console
            console.error(`[criticalcss] нет файла: ${filePath}`);
            failed = true;
            continue;
        }

        const size = fs.statSync(filePath).size;
        if (size < 2048) {
            // eslint-disable-next-line no-console
            console.error(`[criticalcss] подозрительно маленький файл: ${filePath} (${size} Б)`);
            failed = true;
        }
    }
}

// Городской popover создаётся JS-ом уже после первого рендера; без его
// layout-правил в критическом CSS контент сдвигается на ~78 px.
const desktopDir = targets[0];
for (const file of fs.readdirSync(desktopDir)) {
    if (!file.endsWith('.critical.css')) continue;
    const css = fs.readFileSync(path.join(desktopDir, file), 'utf8');
    if (!css.includes('adv-popover')) {
        // eslint-disable-next-line no-console
        console.error(`[criticalcss] нет layout-правил adv-popover: ${file}`);
        failed = true;
    }
}

// T-28 (390015091): на статических страницах и страницах новостей первый экран — контент
// .help-article; его базовые правила должны быть в критическом CSS (desktop + mobile).
for (const dir of targets) {
    for (const name of ['staticpage.critical.css', 'newsItem.critical.css']) {
        const file = path.join(dir, name);
        if (!fs.existsSync(file)) continue;
        const css = fs.readFileSync(file, 'utf8');
        if (!css.includes('.help-article')) {
            // eslint-disable-next-line no-console
            console.error(`[criticalcss] нет правил .help-article: ${file}`);
            failed = true;
        }
    }
}

if (failed) {
    // eslint-disable-next-line no-console
    console.error('[criticalcss] критический CSS не собран — выполните `npm run criticalcss:local`');
    process.exit(1);
}

// eslint-disable-next-line no-console
console.log('[criticalcss] OK: критические стили Neo (desktop + mobile) на месте');
