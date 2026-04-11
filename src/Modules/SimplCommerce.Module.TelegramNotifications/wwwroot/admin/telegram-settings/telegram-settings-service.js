/*global angular*/
(function () {
    angular
        .module('simplAdmin.telegramNotifications')
        .factory('telegramSettingsService', ['$http', telegramSettingsService]);

    function telegramSettingsService($http) {
        var service = {
            getSettings: getSettings,
            updateSettings: updateSettings
        };
        return service;

        function getSettings() {
            return $http.get('api/telegram/settings');
        }

        function updateSettings(settings) {
            return $http.put('api/telegram/settings', settings);
        }
    }
})();
