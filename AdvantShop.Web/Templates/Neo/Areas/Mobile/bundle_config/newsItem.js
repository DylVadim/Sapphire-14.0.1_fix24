// Vadim_Dyl_390015091: T-28 — переопределяем платформенный mobile asset "newsItem" для Neo,
// чтобы на странице новости вместе со штатным JS подключать общие стили контента
// (.help-article) из styles/views/staticpage.scss. Штатные мобильные стили новостей сохраняются.
import newsModule from '../../../../../scripts/news/news.module.js';
import appDependency from '../../../../../scripts/appDependency.js';

appDependency.addItem(newsModule);

// Штатные мобильные стили новостей из платформы.
import '../../../../../Areas/Mobile/styles/views/news.scss';
// Стили статей/новостей (.help-article) — общие для desktop и mobile.
import '../../../styles/views/staticpage.scss';
