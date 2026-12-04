; (function (ng) {
    'use strict';

    var dadataSettingsCtrl = function ($interval, toaster, dadataService,isMobileService) {
        var ctrl = this;
        ctrl.isMobile = isMobileService.getValue();

        ctrl.process = {
            IsRun: false
        };

        ctrl.$onInit = function () {
            ctrl.btnLoading = true;
            dadataService.getSettingsFormData().then(function (data) {
                ctrl.customerFieldsSelect = data.customerFieldsSelect;
                ctrl.customerFieldsText = data.customerFieldsText;
                ctrl.countryCodes = data.countryCodes;
                ctrl.getSettings().then(function (){
                    ctrl.btnLoading = false;
                });
            });
        };

        ctrl.getSettings = function () {
            return dadataService.getSettings().then(function (data) {
                ctrl.settings = data;
                ctrl.genderCustomerField = ctrl.customerFieldsSelect.filter(function (x) { return x.Id === data.GenderCustomerFieldId })[0];
                
                if (ctrl.settings.MaleCustomerFieldValue === ''){
                    ctrl.settings.MaleCustomerFieldValue = null;
                }
                if (ctrl.settings.FemaleCustomerFieldValue === ''){
                    ctrl.settings.FemaleCustomerFieldValue = null;
                }
            });
        };

        ctrl.saveSettings = function () {
            ctrl.settings.GenderCustomerFieldId = ctrl.genderCustomerField != null ? ctrl.genderCustomerField.Id : null;

            return dadataService.saveSettings(ctrl.settings).then(function (data) {
                if (data.result === true) {
                    toaster.pop('success', '', 'Настройки сохранены');
                } else {
                    toaster.pop('error', '', 'Ошибка при сохранении настроек');
                }
                ctrl.btnLoading = false;
            });
        };
        

        ctrl.initProgress = function () {

            ctrl.stop = $interval(function () {

                dadataService.getCommonStatistic().then(function (response) {
                    ctrl.process = response;
                    if (!response.IsRun) {
                        $interval.cancel(ctrl.stop);
                        ctrl.processExecuted = true;
                    }
                });

            }, 200);
        };

        ctrl.setCustomersGender = function () {
            ctrl.settings.GenderCustomerFieldId = ctrl.genderCustomerField != null ? ctrl.genderCustomerField.Id : null;
            dadataService.saveSettings(ctrl.settings).then(function (data) {
                if (data.result === true) {
                    dadataService.setCustomersGender().then(function (response) {
                        if (response) {
                            ctrl.process.IsRun = true;
                        }
                    });
                } else {
                    toaster.pop('error', '', 'Ошибка при сохранении настроек');
                }
            });
        };
    };

    dadataSettingsCtrl.$inject = ['$interval', 'toaster', 'dadataService','isMobileService'];

    ng.module('dadataSettings', ['isMobile'])
        .controller('dadataSettingsCtrl', dadataSettingsCtrl)
        .component('dadataSettings', {
            templateUrl: '../modules/dadata/content/scripts/admin/dadataSettings/dadataSettings.html',
            controller: 'dadataSettingsCtrl'
        });


})(window.angular);