/*global angular*/
(function () {
    angular
        .module('simplAdmin.telegramNotifications')
        .controller('TelegramUserLinkListCtrl', ['telegramUserLinkService', TelegramUserLinkListCtrl]);

    function TelegramUserLinkListCtrl(telegramUserLinkService) {
        var vm = this;
        vm.links = [];
        vm.newLink = {};

        vm.add = function () {
            telegramUserLinkService.create(vm.newLink)
                .then(function () {
                    toastr.success('User link has been saved');
                    vm.newLink = {};
                    loadLinks();
                })
                .catch(function () {
                    toastr.error('Could not save user link');
                });
        };

        vm.remove = function (userId) {
            telegramUserLinkService.remove(userId)
                .then(function () {
                    toastr.success('User link has been removed');
                    loadLinks();
                })
                .catch(function () {
                    toastr.error('Could not remove user link');
                });
        };

        function loadLinks() {
            telegramUserLinkService.getAll().then(function (result) {
                vm.links = result.data;
            });
        }

        loadLinks();
    }
})();
