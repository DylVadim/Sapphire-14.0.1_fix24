import PagesStorage from '../../../../../node_scripts/pagesStorage.js';

import { getDirname} from "../../../../../node_scripts/shopPath.js";

 const __dirname = getDirname(import.meta.url);

let pages = new PagesStorage();

pages.addItem('commonTemplate', __dirname + '/commonTemplate.js');
pages.addItem('checkOrder', __dirname + '/checkOrder.js');
pages.addItem('compareExtend', __dirname + '/compareExtend.js')
// Vadim_Dyl_390015091: T-28 — mobile asset статических страниц со стилями статей .help-article.
pages.addItem('staticPage', __dirname + '/staticPage.js')
// Vadim_Dyl_390015091: T-28 — mobile asset новости: те же стили .help-article для контента новостей.
pages.addItem('newsItem', __dirname + '/newsItem.js')

export default pages;
