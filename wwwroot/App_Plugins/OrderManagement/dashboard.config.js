angular.module("umbraco").config(function ($routeProvider) {
    $routeProvider.when("/settings/orders/list", {
        templateUrl: "/umbraco/views/orders/list.html",
        controller: "OrderManagement.ListController"
    });
    $routeProvider.when("/settings/orders/edit/:id", {
        templateUrl: "/umbraco/views/orders/edit.html",
        controller: "OrderManagement.EditController"
    });
});
