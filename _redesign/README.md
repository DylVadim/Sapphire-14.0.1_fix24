# Редизайн: скриншоты и импорт вёрстки в Figma

Локальные артефакты для редизайна карточки товара, корзины и оформления заказа
(стенд `http://localhost:8848`, шаблон Neo 14.0.1).

## Что внутри

```
_redesign/
  out/
    shots/   product--desktop.png, cart--desktop.png, checkout--desktop.png,
             product--mobile.png,  cart--mobile.png,  checkout--mobile.png
    trees/   те же имена .json — дерево DOM со стилями для Figma
    manifest--desktop.json, manifest--mobile.json
  scripts/capture.mjs    — съёмка скриншотов + извлечение дерева (Playwright)
  figma-plugin/          — плагин Figma: строит вёрстку из JSON
  state.json             — авторизованное состояние (cookie) для съёмки; не коммитить
  preview.html           — галерея скриншотов
```

Скриншоты: полная страница, ширина 1440 (desktop) / 390 (mobile), DPR 2.
В шапке снят авторизованный пользователь, в корзине один товар (молоток 18220),
чтобы оформление заказа было заполнено.

## Переснять

```powershell
cd D:\PROJECTS\GiT_Sapphire_new\Sapphire-14.0.1_fix24

# все три страницы desktop + mobile
node _redesign/scripts/capture.mjs --device desktop
node _redesign/scripts/capture.mjs --device mobile

# только отдельные страницы / другой DPR
node _redesign/scripts/capture.mjs --pages product,cart --device desktop --dpr 2

# как гость (без state.json) — оформление на стенде упадёт, см. ниже
node _redesign/scripts/capture.mjs --device desktop --guest
```

Скрипт сам:
- прокручивает страницу, догружает lazy-картинки и ждёт блоки доставки/оплаты;
- убирает cookie-баннер и попап «Ваш город», сворачивает раскрытые `<details>`;
- прижимает фиксированные нижние панели (мобильный таб-бар, кнопку заказа) к низу документа,
  иначе на full-page скриншоте они «зависают» посреди страницы;
- встраивает картинки в JSON как data URI (обход CORS в Figma);
- сохраняет PNG и JSON-дерево.

Проверить дерево без Figma можно контрольным рендером:

```powershell
node _redesign/scripts/render-tree.mjs            # все деревья
node _redesign/scripts/render-tree.mjs --file cart--desktop
# результат — _redesign/out/render/*.png
```

Товары для съёмки задаются в начале `capture.mjs`:
`PRODUCT_URL` — карточка, `CART_SEED_URL` — что кладём в корзину.

## Импорт в Figma

1. Figma Desktop → меню **Plugins → Development → Import plugin from manifest…**
2. Выбрать `_redesign/figma-plugin/manifest.json`.
3. Запустить плагин **Plugins → Development → Sapphire 14 — импорт вёрстки**.
4. Перетащить в окно плагина JSON из `_redesign/out/trees` (можно все 6 сразу).
5. При желании — кнопка «+ скриншоты (png)»: положить `_redesign/out/shots/*.png`,
   тогда под вёрсткой появится скрытый слой-подложка для сверки (имена файлов совпадают).
6. **Импортировать в Figma** — каждый JSON станет отдельной страницей с фреймом
   шириной реальной страницы (1440 / 390) и слоями в абсолютных координатах.

Слои: фреймы с фоном, скруглениями, обводкой и тенями; текстовые слои с размером,
насыщенностью, межстрочным и цветом; изображения товаров и иконки (в т.ч. inline SVG).

### Ограничения импорта

- Шрифты сайта в Figma могут отсутствовать — плагин подбирает ближайший стиль
  (Inter/Roboto/Arial) с сохранением размера, веса и цвета. Для точного совпадения
  поставьте шрифты сайта в систему или в Figma.
- Иконки-шрифты (Font Awesome) и CSS-маски не переносятся как глифы: такие элементы
  пропускаются, чтобы не появлялись чёрные квадраты. Inline SVG (шапка, способы доставки)
  переносятся нормально.
- Изображения встроены в JSON как data URI (плагин не может качать `localhost` из-за CORS),
  поэтому стенд при импорте не нужен — достаточно JSON.
- Фото товаров на стенде лежат в одном размере (250 px), поэтому в макете они мыльные —
  это данные стенда, не вёрстка.
- Абсолютное позиционирование выбрано осознанно: макет 1:1 повторяет страницу.
  Авто-лейаут можно включить позже вручную для нужных групп.

## Почему нужен `state.json`

На стенде гостевое `/checkout` падает с `ArgumentException: маршрут с именем "Registration"`,
поэтому съёмка идёт под авторизованным покупателем. `state.json` — cookie этого покупателя,
в git не попадает.
