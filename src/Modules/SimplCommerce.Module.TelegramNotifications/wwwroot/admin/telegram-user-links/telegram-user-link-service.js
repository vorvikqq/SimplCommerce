/*global angular*/
(function () {
    angular
        .module('simplAdmin.telegramNotifications')
        .factory('telegramUserLinkService', ['$http', telegramUserLinkService]);

    function telegramUserLinkService($http) {
        var service = {
            getAll: getAll,
            create: create,
            remove: remove
        };
        return service;

        function getAll() {
            return $http.get('api/telegram/user-links');
        }

        function create(link) {
            return $http.post('api/telegram/user-links', link);
        }

        function remove(userId) {
            return $http.delete('api/telegram/user-links/' + userId);
        }
    }
})();
