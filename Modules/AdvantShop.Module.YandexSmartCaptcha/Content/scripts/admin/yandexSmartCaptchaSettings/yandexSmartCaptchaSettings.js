; (function (ng) {
    'use strict';

    var yandexSmartCaptchaSettingsCtrl = function ($http, toaster) {
        var ctrl = this;
        ctrl.btnLoading = false;

        ctrl.places = [
            { key: 'checkout', flag: 'InCheckout', title: 'Показывать в оформлении заказа' },
            { key: 'registration', flag: 'InRegistration', title: 'Показывать при регистрации' },
            { key: 'sms', flag: 'InSmsConfirmation', title: 'Показывать при подтверждении телефона по СМС' },
            { key: 'preorder', flag: 'InPreOrder', title: 'Показывать в покупке под заказ' },
            { key: 'gift', flag: 'InGiftCertificate', title: 'Показывать в покупке подарочного сертификата' },
            { key: 'feedback', flag: 'InFeedback', title: 'Показывать на странице "Отправить сообщение"' },
            { key: 'reviews', flag: 'InReviews', title: 'Показывать при создании отзыва о товаре' },
            { key: 'buyinoneclick', flag: 'InBuyInOneClick', title: 'Показывать в покупке в один клик' },
            { key: 'other', flag: 'InOtherPages', title: 'На других страницах' },
        ];

        ctrl.$onInit = function () {
            ctrl.getSettings();
        };

        ctrl.getSettings = function () {
            return $http.get('../module/yandexSmartCaptchaSettings/getSettings').then(function (response) {
                ctrl.settings = response.data || {};
                ctrl.settings.Attempts = ctrl.settings.Attempts || {};

                var allPlaces = ctrl.places.concat([{ key: 'login' }]);
                ng.forEach(allPlaces, function (place) {
                    if (ctrl.settings.Attempts[place.key] == null) {
                        ctrl.settings.Attempts[place.key] = 0;
                    }
                });
            });
        };

        ctrl.saveSettings = function () {
            ctrl.btnLoading = true;
            return $http.post('../module/yandexSmartCaptchaSettings/saveSettings', ctrl.settings).then(function (response) {
                ctrl.btnLoading = false;
                if (response.data && response.data.result === true) {
                    ctrl.getSettings();
                    toaster.pop('success', '', 'Настройки сохранены');
                } else {
                    toaster.pop('error', '', 'Ошибка при сохранении настроек');
                }
            }, function () {
                ctrl.btnLoading = false;
                toaster.pop('error', '', 'Ошибка при сохранении настроек');
            });
        };
    };

    yandexSmartCaptchaSettingsCtrl.$inject = ['$http', 'toaster'];

    ng.module('yandexSmartCaptchaSettings', [])
        .controller('yandexSmartCaptchaSettingsCtrl', yandexSmartCaptchaSettingsCtrl)
        .component('yandexSmartCaptchaSettings', {
            templateUrl: '../modules/yandexsmartcaptcha/content/scripts/admin/yandexSmartCaptchaSettings/yandexSmartCaptchaSettings.html?v=' + (new Date().getTime()),
            controller: 'yandexSmartCaptchaSettingsCtrl'
        });

})(window.angular);
