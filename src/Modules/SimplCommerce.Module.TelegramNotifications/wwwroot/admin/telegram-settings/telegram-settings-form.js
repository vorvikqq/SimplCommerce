/*global angular*/
(function () {
    angular
        .module('simplAdmin.telegramNotifications')
        .controller('TelegramSettingsFormCtrl', ['telegramSettingsService', TelegramSettingsFormCtrl]);

    function TelegramSettingsFormCtrl(telegramSettingsService) {
        var vm = this;
        vm.settings = {};
        vm.validationErrors = [];

        vm.save = function () {
            vm.validationErrors = [];
            telegramSettingsService.updateSettings(vm.settings)
                .then(function () {
                    toastr.success('Telegram settings have been saved');
                })
                .catch(function (response) {
                    var error = response.data;
                    if (error && angular.isObject(error)) {
                        for (var key in error) {
                            vm.validationErrors.push(error[key][0]);
                        }
                    } else {
                        vm.validationErrors.push('Could not save settings.');
                    }
                });
        };

        function init() {
            telegramSettingsService.getSettings().then(function (result) {
                vm.settings = result.data;
            });
        }

        init();
    }
})();
