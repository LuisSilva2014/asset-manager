"use strict";

(function (assetsApp, undefined) {
    assetsApp.pageSize = 10;

    assetsApp.formatWhen = function (value) {
        if (!value) {
            return "";
        }

        var date = new Date(value);
        if (isNaN(date.getTime())) {
            return value;
        }

        return date.toLocaleString();
    };

    assetsApp.notify = function (message, type) {
        var host = document.getElementById("alertHost");
        host.textContent = "";

        var alert = document.createElement("div");
        alert.className = "alert alert-" + (type || "success") + " alert-dismissible fade show";
        alert.setAttribute("role", "alert");
        alert.textContent = message;

        var closeButton = document.createElement("button");
        closeButton.type = "button";
        closeButton.className = "btn-close";
        closeButton.setAttribute("data-bs-dismiss", "alert");
        closeButton.setAttribute("aria-label", "Close");
        alert.appendChild(closeButton);

        host.appendChild(alert);
    };

    assetsApp.clearNotify = function () {
        document.getElementById("alertHost").textContent = "";
    };

    // index.html calls this last. list and form are already on assetsApp.
    assetsApp.init = function () {
        assetsApp.list.init();
        assetsApp.form.init();
        assetsApp.list.load();
    };
})(window.assetsApp = window.assetsApp || {});
