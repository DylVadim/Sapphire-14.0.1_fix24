// Vadim_Dyl_390015091: T-28 — переопределяем платформенный mobile asset "staticPage" для Neo,
// чтобы вместе со штатным JS подключать стили статических страниц из шаблона
// (styles/views/staticpage.scss). Базовые мобильные стили платформы сохраняются.
import staticPageModule from '../../../../../scripts/staticPage/staticPage.module.js';
import photoViewerModule from '../../../../../scripts/_common/photoViewer/photoViewer.module.js';
import appDependency from '../../../../../scripts/appDependency.js';

appDependency.addItem(staticPageModule);
appDependency.addItem(photoViewerModule);

// Штатные мобильные стили статических страниц из платформы.
import '../../../../../Areas/Mobile/styles/views/staticpage.scss';
// Стили статей раздела «Помощь» (общие для desktop и mobile).
import '../../../styles/views/staticpage.scss';
