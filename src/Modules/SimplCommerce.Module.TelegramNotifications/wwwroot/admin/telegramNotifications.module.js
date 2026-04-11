/*global angular*/
(function () {
    'use strict';

    angular
        .module('simplAdmin.telegramNotifications', [])
        .config(['$stateProvider', function ($stateProvider) {
            $stateProvider
                .state('telegram-settings', {
                    url: '/telegram/settings',
                    templateUrl: '_content/SimplCommerce.Module.TelegramNotifications/admin/telegram-settings/telegram-settings-form.html',
                    controller: 'TelegramSettingsFormCtrl as vm'
                })
                .state('telegram-user-links', {
                    url: '/telegram/user-links',
                    templateUrl: '_content/SimplCommerce.Module.TelegramNotifications/admin/telegram-user-links/telegram-user-link-list.html',
                    controller: 'TelegramUserLinkListCtrl as vm'
                });
        }]);
})();
