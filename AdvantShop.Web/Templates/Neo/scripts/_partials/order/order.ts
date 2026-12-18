import './styles/orderHistory.scss'
import itemsTemplate from './templates/items.html';
import detailsTemplate from '../../../../../scripts/_partials/order/templates/details.html';
import mobileDetailsTemplate from './templates/mobileDetails.html';
import { attachOrderListHelpers } from './orderHistoryList';

try {
    angular.module('order')
        .config( /*@ngInject*/ function ($provide) {
            $provide.decorator('orderHistoryItemsDirective', /*@ngInject*/ function ($delegate, $timeout, $window) {
                const directive = $delegate[0];
                const originalLink = directive.link;

                directive.templateUrl = itemsTemplate;
                const wrappedLink = function (scope, element, attrs, ctrl) {
                    attachOrderListHelpers(ctrl, $timeout, $window);
                    if (originalLink) {
                        return originalLink.apply(this, arguments);
                    }
                };
                // AngularJS нормализует директиву в compile до декоратора — обновляем обе точки входа.
                directive.link = wrappedLink;
                directive.compile = function () {
                    return wrappedLink;
                };

                return $delegate;
            });

            $provide.decorator('orderHistoryDetailsDirective', /*@ngInject*/ function ($delegate) {
                const directive = $delegate[0];

                directive.templateUrl = (_element, attrs) => attrs.isMobile ? mobileDetailsTemplate : detailsTemplate;

                return $delegate;
            });
        });
} catch (e) {

}
