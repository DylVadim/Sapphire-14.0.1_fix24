// Vadim_Dyl_390015091: T-28 — переопределяем платформенный asset "staticPage" для шаблона Neo,
// чтобы вместе со штатным JS подключать стили статических страниц из шаблона
// (styles/views/staticpage.scss). Грузится только на статических страницах.
import staticPageModule from '../../../scripts/staticPage/staticPage.module.js';
import appDependency from '../../../scripts/appDependency.js';

appDependency.addItem(staticPageModule);

import '../styles/views/staticpage.scss';
