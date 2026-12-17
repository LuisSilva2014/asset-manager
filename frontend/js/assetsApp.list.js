"use strict";

(function (assetsApp, undefined) {
    // Attached as assetsApp.list. assetsApp.init calls list.init, then list.load.
    (function (list, undefined) {
        list.currentItems = [];
        list.requestId = 0;
        list.searchTimer = null;
        list.state = {
            page: 1,
            pageSize: assetsApp.PAGE_SIZE,
            category: "",
            location: "",
            status: "",
            search: ""
        };

        list.init = function () {
            document.getElementById("categoryFilter").addEventListener("change", list.onFilterChange);
            document.getElementById("locationFilter").addEventListener("change", list.onFilterChange);
            document.getElementById("statusFilter").addEventListener("change", list.onFilterChange);
            var searchInput = document.getElementById("searchInput");
            searchInput.addEventListener("input", list.onSearchInput);
            searchInput.addEventListener("keydown", list.onSearchKeyDown);
            if (assetsApp.WAIT_FOR_PRESS_ENTER) {
                searchInput.placeholder = "Name or asset code, then Enter";
            }
            document.getElementById("pageSize").addEventListener("change", list.onPageSizeChange);
            document.getElementById("prevPage").addEventListener("click", list.onPrevious);
            document.getElementById("nextPage").addEventListener("click", list.onNext);
            document.getElementById("assetTableBody").addEventListener("click", list.onTableClick);
            document.getElementById("addAssetButton").addEventListener("click", function () {
                assetsApp.form.open(null);
            });
        };

        list.onFilterChange = function () {
            list.state.category = document.getElementById("categoryFilter").value;
            list.state.location = document.getElementById("locationFilter").value;
            list.state.status = document.getElementById("statusFilter").value;
            list.state.page = 1;
            list.load();
        };

        list.onSearchInput = function () {
            if (assetsApp.WAIT_FOR_PRESS_ENTER) {
                return;
            }

            window.clearTimeout(list.searchTimer);
            list.searchTimer = window.setTimeout(function () {
                list.applySearch();
            }, 300);
        };

        list.onSearchKeyDown = function (event) {
            if (!assetsApp.WAIT_FOR_PRESS_ENTER || event.key !== "Enter") {
                return;
            }

            event.preventDefault();
            window.clearTimeout(list.searchTimer);
            list.applySearch();
        };

        list.applySearch = function () {
            list.state.search = document.getElementById("searchInput").value.trim();
            list.state.page = 1;
            list.load();
        };

        list.onPageSizeChange = function () {
            var size = parseInt(document.getElementById("pageSize").value, 10);
            list.state.pageSize = size === 15 ? 15 : 10;
            list.state.page = 1;
            list.load();
        };

        list.onPrevious = function () {
            if (list.state.page <= 1) {
                return;
            }

            list.state.page = list.state.page - 1;
            list.load();
        };

        list.onNext = function () {
            if (document.getElementById("nextPage").disabled) {
                return;
            }

            list.state.page = list.state.page + 1;
            list.load();
        };

        list.onTableClick = function (event) {
            var historyButton = event.target.closest("[data-history-id]");
            if (historyButton) {
                var historyAsset = list.find(parseInt(historyButton.getAttribute("data-history-id"), 10));
                if (historyAsset) {
                    assetsApp.form.showHistory(historyAsset);
                }
                return;
            }

            var editButton = event.target.closest("[data-edit-id]");
            if (editButton) {
                var editAsset = list.find(parseInt(editButton.getAttribute("data-edit-id"), 10));
                if (editAsset) {
                    assetsApp.form.open(editAsset);
                }
            }
        };

        list.find = function (id) {
            for (var index = 0; index < list.currentItems.length; index++) {
                if (list.currentItems[index].id === id) {
                    return list.currentItems[index];
                }
            }

            return null;
        };

        list.load = async function () {
            var requestId = ++list.requestId;

            try {
                // assetsApp.api.getAll is the call into AssetsController.Get.
                var data = await assetsApp.api.getAll(list.state);
                if (requestId !== list.requestId) {
                    return;
                }

                list.render(data);
            } catch (error) {
                if (requestId !== list.requestId) {
                    return;
                }

                // debugger; // The list request failed. Inspect error.status and error.message.
                assetsApp.notify(error.message || "Could not load assets.", "danger");
            }
        };

        list.render = function (data) {
            var items = data && data.items ? data.items : [];
            list.currentItems = items;

            var body = document.getElementById("assetTableBody");
            body.textContent = "";

            if (items.length === 0) {
                var emptyRow = document.createElement("tr");
                var emptyCell = document.createElement("td");
                emptyCell.colSpan = 7;
                emptyCell.className = "text-center text-muted py-4";
                emptyCell.textContent = "No assets found.";
                emptyRow.appendChild(emptyCell);
                body.appendChild(emptyRow);
            } else {
                for (var index = 0; index < items.length; index++) {
                    body.appendChild(list.buildRow(items[index]));
                }
            }

            var totalCount = data && data.totalCount ? data.totalCount : 0;
            var page = data && data.page ? data.page : 1;
            var totalPages = data && data.totalPages ? data.totalPages : 0;
            var label = totalCount === 0
                ? "No results"
                : "Page " + page + " of " + totalPages + " (" + totalCount + " assets)";

            document.getElementById("pageLabel").textContent = label;
            document.getElementById("prevPage").disabled = page <= 1;
            document.getElementById("nextPage").disabled = totalPages === 0 || page >= totalPages;

            if (data && data.page) {
                list.state.page = data.page;
            }

            if (data && (data.pageSize === 10 || data.pageSize === 15)) {
                list.state.pageSize = data.pageSize;
                document.getElementById("pageSize").value = String(data.pageSize);
            }
        };

        list.buildRow = function (item) {
            var row = document.createElement("tr");
            row.appendChild(list.textCell(item.assetCode));
            row.appendChild(list.textCell(item.name));
            row.appendChild(list.textCell(item.category));
            row.appendChild(list.textCell(item.location));
            row.appendChild(list.statusCell(item.status));
            row.appendChild(list.textCell(assetsApp.formatWhen(item.updatedAt)));

            var actions = document.createElement("td");
            actions.appendChild(list.actionButton("Edit", "btn btn-sm btn-outline-primary me-2", "data-edit-id", item.id));
            actions.appendChild(list.actionButton("History", "btn btn-sm btn-outline-secondary", "data-history-id", item.id));
            row.appendChild(actions);
            return row;
        };

        list.textCell = function (value) {
            var cell = document.createElement("td");
            cell.textContent = value || "";
            return cell;
        };

        list.statusCell = function (status) {
            var cell = document.createElement("td");
            var badge = document.createElement("span");
            var badgeClass = "text-bg-secondary";

            if (status === "Active") {
                badgeClass = "text-bg-success";
            } else if (status === "Maintenance") {
                badgeClass = "text-bg-warning";
            }

            badge.className = "badge " + badgeClass;
            badge.textContent = status || "";
            cell.appendChild(badge);
            return cell;
        };

        list.actionButton = function (label, className, attributeName, id) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = className;
            button.textContent = label;
            button.setAttribute(attributeName, id);
            return button;
        };
    })(assetsApp.list = assetsApp.list || {});
})(window.assetsApp = window.assetsApp || {});
