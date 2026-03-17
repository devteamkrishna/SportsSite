angular.module("umbraco").controller("OrderManagement.ListController", function ($scope, $http, $routeParams, $location, $window, notificationsService) {
    $scope.orders = [];
    $scope.loading = true;
    $scope.pagination = {
        page: 1,
        pageSize: 20,
        totalCount: 0,
        totalPages: 0
    };
    $scope.filters = {
        status: "",
        paymentStatus: "",
        search: ""
    };
    $scope.sortBy = "CreatedAt";
    $scope.sortOrder = "desc";

    $scope.loadOrders = function () {
        $scope.loading = true;
        var params = {
            page: $scope.pagination.page,
            pageSize: $scope.pagination.pageSize,
            sortBy: $scope.sortBy,
            sortOrder: $scope.sortOrder
        };

        if ($scope.filters.status) {
            params.status = $scope.filters.status;
        }
        if ($scope.filters.paymentStatus) {
            params.paymentStatus = $scope.filters.paymentStatus;
        }
        if ($scope.filters.search) {
            params.search = $scope.filters.search;
        }

        $http.get("/umbraco/backoffice/SportsSite/OrderApi/GetOrders", { params: params })
            .then(function (response) {
                $scope.orders = response.data.orders;
                $scope.pagination = response.data.pagination;
                $scope.loading = false;
            })
            .catch(function (error) {
                notificationsService.error("Error", "Failed to load orders: " + (error.data?.message || error.message));
                $scope.loading = false;
            });
    };

    $scope.viewOrder = function (orderId) {
        $location.path("/settings/orders/edit/" + orderId);
    };

    $scope.updateOrderStatus = function (orderId, status) {
        $http.put("/umbraco/backoffice/SportsSite/OrderApi/UpdateOrderStatus/" + orderId, { status: status })
            .then(function () {
                notificationsService.success("Success", "Order status updated");
                $scope.loadOrders();
            })
            .catch(function (error) {
                notificationsService.error("Error", "Failed to update order status: " + (error.data?.message || error.message));
            });
    };

    $scope.updatePaymentStatus = function (orderId, paymentStatus) {
        $http.put("/umbraco/backoffice/SportsSite/OrderApi/UpdatePaymentStatus/" + orderId, { paymentStatus: paymentStatus })
            .then(function () {
                notificationsService.success("Success", "Payment status updated");
                $scope.loadOrders();
            })
            .catch(function (error) {
                notificationsService.error("Error", "Failed to update payment status: " + (error.data?.message || error.message));
            });
    };

    $scope.applyFilters = function () {
        $scope.pagination.page = 1;
        $scope.loadOrders();
    };

    $scope.clearFilters = function () {
        $scope.filters = {
            status: "",
            paymentStatus: "",
            search: ""
        };
        $scope.applyFilters();
    };

    $scope.changePage = function (page) {
        $scope.pagination.page = page;
        $scope.loadOrders();
    };

    $scope.sort = function (field) {
        if ($scope.sortBy === field) {
            $scope.sortOrder = $scope.sortOrder === "asc" ? "desc" : "asc";
        } else {
            $scope.sortBy = field;
            $scope.sortOrder = "desc";
        }
        $scope.loadOrders();
    };

    // Load orders on init
    $scope.loadOrders();
});

angular.module("umbraco").controller("OrderManagement.EditController", function ($scope, $http, $routeParams, $location, $window, notificationsService) {
    $scope.order = null;
    $scope.loading = true;
    $scope.editing = {
        trackingNumber: "",
        courierName: "",
        orderStatus: "",
        paymentStatus: ""
    };

    // Get order ID from route params or URL
    var orderId = $routeParams.id;
    if (!orderId) {
        // Try to get from URL query string
        var urlParams = new URLSearchParams($window.location.search);
        orderId = urlParams.get('id');
    }

    $scope.loadOrder = function () {
        $scope.loading = true;
        $http.get("/umbraco/backoffice/SportsSite/OrderApi/GetOrder/" + orderId)
            .then(function (response) {
                $scope.order = response.data;
                $scope.editing.trackingNumber = response.data.trackingNumber || "";
                $scope.editing.courierName = response.data.courierName || "";
                $scope.editing.orderStatus = response.data.orderStatus;
                $scope.editing.paymentStatus = response.data.paymentStatus;
                $scope.loading = false;
            })
            .catch(function (error) {
                notificationsService.error("Error", "Failed to load order: " + (error.data?.message || error.message));
                $scope.loading = false;
            });
    };

    $scope.updateOrderStatus = function () {
        var data = {
            status: $scope.editing.orderStatus,
            trackingNumber: $scope.editing.trackingNumber,
            courierName: $scope.editing.courierName
        };

        $http.put("/umbraco/backoffice/SportsSite/OrderApi/UpdateOrderStatus/" + orderId, data)
            .then(function () {
                notificationsService.success("Success", "Order status updated");
                $scope.loadOrder();
            })
            .catch(function (error) {
                notificationsService.error("Error", "Failed to update order status: " + (error.data?.message || error.message));
            });
    };

    $scope.updatePaymentStatus = function () {
        $http.put("/umbraco/backoffice/SportsSite/OrderApi/UpdatePaymentStatus/" + orderId, { paymentStatus: $scope.editing.paymentStatus })
            .then(function () {
                notificationsService.success("Success", "Payment status updated");
                $scope.loadOrder();
            })
            .catch(function (error) {
                notificationsService.error("Error", "Failed to update payment status: " + (error.data?.message || error.message));
            });
    };

    $scope.updateShippingInfo = function () {
        var data = {
            trackingNumber: $scope.editing.trackingNumber,
            courierName: $scope.editing.courierName
        };

        $http.put("/umbraco/backoffice/SportsSite/OrderApi/UpdateShippingInfo/" + orderId, data)
            .then(function () {
                notificationsService.success("Success", "Shipping information updated");
                $scope.loadOrder();
            })
            .catch(function (error) {
                notificationsService.error("Error", "Failed to update shipping information: " + (error.data?.message || error.message));
            });
    };

    $scope.goBack = function () {
        $location.path("/settings/orders/list");
    };

    // Load order on init
    $scope.loadOrder();
});

