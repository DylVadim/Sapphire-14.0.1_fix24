// Vadim_Dyl_390015091: T-28 — переопределяем платформенный asset "newsItem" для шаблона Neo,
// чтобы на странице новости вместе со штатным JS подключать общие стили контента
// (.help-article) из styles/views/staticpage.scss — новости верстаются теми же классами,
// что и статические статьи, без инлайн-стилей в HTML.
import newsModule from '../../../scripts/news/news.module.js';
import appDependency from '../../../scripts/appDependency.js';

appDependency.addItem(newsModule);

import '../styles/views/staticpage.scss';
