import appDependency from '../../../../../scripts/appDependency.js';

import '../styles/variables.scss';

import '../styles/cssFramework.scss';
import '../styles/general.scss';
import '../../../styles/partials/skeleton.scss';

import '../../../styles/common/inputs.scss';
import '../../../styles/common/buttons.scss';
import '../../../styles/common/custom-input.scss';

import '../../../styles/partials/news-block.scss';
import '../../../styles/partials/gallery.scss';
import '../../../styles/partials/product-reviews.scss';

import '../../../styles/views/checkout.scss';
import '../../../styles/views/registration.scss';

import '../../../scripts/_common/spinbox/styles/spinbox.scss';
import '../../../scripts/_common/carousel/styles/carousel.scss';
import '../../../scripts/_partials/product-view/styles/product-view.common.scss';
import '../../../scripts/_partials/product-view/styles/product-view.tile.scss';
import '../../../scripts/_common/breadCrumbs/breadCrumbs.module.js';
import '../../../scripts/_partials/colors-viewer/colorsViewer.module.js';
import '../../../scripts/_partials/sizes-viewer/sizesViewer.module.js';
import '../../../scripts/_partials/price-amount-list/priceAmountList.module.js';
import '../../../scripts/_partials/subscribe/styles/subscribe.scss';

import '../../../scripts/_partials/shipping/styles/shipping.scss';
import '../../../scripts/_partials/payment/styles/payment.scss';

import '../styles/_partials/mainpage-products.scss';
import '../styles/_partials/product-view.scss';
import '../styles/_partials/product-view.tile.scss';
import '../styles/_partials/product-view.single.scss';
import '../styles/_partials/product-view.list.scss';
import '../styles/_partials/bottom-panel.scss';
import '../styles/_partials/view-mode.scss';
import '../styles/_partials/catalog-root.scss';
import '../styles/_partials/catalog-sort.scss';
import '../styles/_partials/cookies-policy.scss';
import '../styles/_partials/catalog-filter.scss';
import '../styles/_partials/footer.scss';
import '../styles/_partials/menu.scss';
import '../styles/_partials/sidebar.scss';

import '../styles/views/home.scss';
import '../../../styles/views/compareproducts.scss';
import '../styles/views/compareproducts.scss';
import '../../../styles/views/wishlist.scss';
import '../scripts/_partials/cart/styles/cart.scss';
import '../styles/views/product.scss';
import '../styles/views/cart.scss';
import '../styles/views/catalog.scss';
import '../styles/views/staticpage.scss';

import '../../../../../scripts/_partials/cart/styles/cart-full-product.scss';
import '../../../scripts/_partials/cart/styles/cart-full-product.scss';
import '../../../scripts/_partials/cart/styles/cart-full-controls.scss';
import '../../../scripts/_common/rating/rating.module.js';
import '../../../scripts/_partials/order/order';
import '../../../scripts/_partials/order-product/orderProduct.module.js';

import '../scripts/_partials/cart/cart.module.js';
import advRegistrationModule from '../../../scripts/_common/advRegistration/advRegistration.module.js';
appDependency.addItem(advRegistrationModule);
import yandexCaptchaModule from '../../../scripts/_common/yandexCaptcha/yandexCaptcha.module.js';
appDependency.addItem(yandexCaptchaModule);
import advMyAccountModule from '../../../scripts/_common/advMyAccount/advMyAccount.module.js';
appDependency.addItem(advMyAccountModule);
// Vadim_Dyl_39309162: невидимая Яндекс SmartCaptcha на странице обратной связи
import feedbackCaptchaModule from '../../../scripts/_common/feedbackCaptcha/feedbackCaptcha.module.js';
appDependency.addItem(feedbackCaptchaModule);
import '../scripts/_partials/order/styles/orderHistory.scss';
import '../scripts/_partials/order/styles/orderDetails.scss';

import "../../../features/sticky-buy-button"

import compareModule from '../../../../../scripts/_partials/compare/compare.module.js'
appDependency.addItem(compareModule);

import '../scripts/_partials/bonus/bonus.module.js';
import '../styles/views/myaccount.scss';
import '../styles/views/checkout.scss';
import '../styles/views/wishlistPage.scss';
import '../../../styles/custom/index.scss';
import '../styles/_common/forms.scss';
import '../styles/_partials/product-reviews.scss';
import '../scripts/_partials/address/styles/address.scss';
import '../scripts/_partials/shipping/shipping.module.js';
import '../scripts/_partials/payment/payment.module.js';
import '../../../scripts/_partials/cart/cart.module.js'

import '../scripts/_common/modal/modal.module.ts';

window.advantshopComparePageOptions = {
  align: false,
  dragEnable: false
};
