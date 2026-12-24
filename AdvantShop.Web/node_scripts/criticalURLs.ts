export type CriticalURLEntry =
    | string
    | string[]
    | {
          url: string | string[];
          admin?: boolean;
          ignoreStatusCodeError?: boolean;
      };

const list = new Map<string, CriticalURLEntry>();
/**
 * ключ - название бандла
 * значение - строка или массив строк url (в случае вовзрата статус кода 404 берется следующий url)
 */
list.set('home', ['?mainPageMode=Default', '?mainPageMode=TwoColumns']);
list.set('brand', 'brand');
list.set('brandItem', 'manufacturers/brand1');
list.set('bonusPage', 'getbonuscard');
list.set('cart', 'cart');
list.set('catalog', [
    'catalog',
    'categories/molotki?viewmode=Tile',
    'categories/molotki?viewmode=List',
    'categories/molotki?viewmode=Table',
    'categories/poroshki?viewmode=Tile',
]);
list.set('catalogsearch', 'search?q=%D0%BF%D0%BB%D0%B0%D1%82%D1%8C%D0%B5');
list.set('checkout', 'checkout');
list.set('checkoutModern', 'checkout?checkoutType=Modern');
list.set('checkoutSuccess', 'checkout/success/00000000-0000-0000-0000-000000000000');
list.set('compare', 'compare');
list.set('error', { url: '404', ignoreStatusCodeError: true });
list.set('feedback', 'feedback');
list.set('giftcertificate', 'giftcertificate');
list.set('recoveryPassword', 'recoveryPassword');
list.set('login', 'login');
list.set('myaccount', { url: 'myaccount', admin: true });
list.set('news', 'news');
// Vadim_Dyl_390015091: T-28 — к новости добавляем страницу-статью с .help-article,
// иначе правила контента новостей не попадают в newsItem.critical.css (старые новости
// в БД верстались инлайн-стилями без .help-article).
list.set('newsItem', ['news/postuplenie-novykh-tovarov', 'pages/payment']);
list.set('product', ['products/rubashka', 'products/chasy']);
// Vadim_Dyl_394482551: ключ = имя asset «productList» (как в CriticalCssService),
// иначе файл productlist.critical.css не находился на Linux-проде (регистр).
list.set('productList', ['productlist/best', 'productlist/new', 'productlist/sale', 'productlist/newarrivals']);
// Vadim_Dyl_390015091: T-28 — помимо контактов снимаем статью .help-article,
// иначе правила статических статей не попадают в staticpage.critical.css.
list.set('staticpage', ['pages/payment', 'pages/izmenenie-lichnykh-dannykh-v-kabinete-pokupatelya', 'pages/contacts']);
list.set('wishlist', 'wishlist');

export { list };
