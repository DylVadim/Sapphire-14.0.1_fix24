; (function (ng) {
    'use strict';

    var dadataService = function ($http) {
        var service = this;

        service.getSettingsFormData = function () {
            return $http.get('../module/dadataSettings/getSettingsFormData').then(function (response) {
                return response.data;
            });
        }

        service.getSettings = function () {
            return $http.get('../module/dadataSettings/getSettings').then(function (response) {
                return response.data;
            });
        }

        service.saveSettings = function (params) {
            return $http.post('../module/dadataSettings/saveSettings', params).then(function (response) {
                return response.data;
            });
        }

        service.setCustomersGender = function (params) {
            return $http.post('../module/dadataSettings/setCustomersGender', params).then(function (response) {
                return response.data;
            });
        }

        service.getCommonStatistic = function () {
            return $http.post('ExportImportCommon/GetCommonStatistic').then(function (response) {
                return response.data;
            });
        };
    };

    dadataService.$inject = ['$http'];

    ng.module('module')
        .service('dadataService', dadataService);

})(window.angular);