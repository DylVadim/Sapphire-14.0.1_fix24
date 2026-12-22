import './styles/orderHistory.scss';
import './styles/orderDetails.scss';
import itemsTemplate from './templates/items.html';
import detailsTemplate from './templates/details.html';
import reviewLinkTemplate from './templates/reviewLink.html';
import { attachOrderListHelpers } from './orderHistoryList';
import { attachOrderDetailsHelpers } from './orderDetails';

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

            // Vadim_Dyl_398328878: T-27 — «Заказ подробно» по макету «Модерн» (desktop + mobile, один адаптивный шаблон).
            $provide.decorator('orderHistoryDetailsDirective', /*@ngInject*/ function ($delegate, $timeout, $window) {
                const directive = $delegate[0];
                const originalLink = directive.link;
                const originalCompile = directive.compile;
                let baseLink = originalLink;
                if (!baseLink && typeof originalCompile === 'function') {
                    try {
                        baseLink = originalCompile();
                    } catch (e) {
                        baseLink = null;
                    }
                }
                const wrappedLink = function (scope, element, attrs, ctrl) {
                    attachOrderDetailsHelpers(ctrl, $timeout, $window);
                    if (baseLink) {
                        return baseLink.apply(this, arguments);
                    }
                };

                directive.templateUrl = detailsTemplate;
                directive.link = wrappedLink;
                directive.compile = function () {
                    return wrappedLink;
                };

                return $delegate;
            });

            // Vadim_Dyl_398328878: T-26/T-27 — ссылка «Оставить отзыв» / «Посмотреть отзыв» с иконкой звезды
            // (в списке истории заказов и в шапке «Заказа подробно»); модалка/логика остаются платформенными.
            $provide.decorator('orderReviewDirective', /*@ngInject*/ function ($delegate) {
                const directive = $delegate[0];
                // бандлер отдаёт URL html-ассета — используем templateUrl вместо строкового template
                directive.template = undefined;
                directive.templateUrl = reviewLinkTemplate;

                return $delegate;
            });
        });
} catch (e) {

}
