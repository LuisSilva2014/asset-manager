"use strict";

(function (assetsApp, undefined) {
    assetsApp.PAGE_SIZE = 10;

    // False: AST- plus digits. True: AST- and exactly four digits, as in AST-1001.
    assetsApp.FORCE_4_DIGITS = false;

    // False: search after a short pause on each change. True: search only on Enter.
    assetsApp.WAIT_FOR_PRESS_ENTER = false;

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
        console.log("assetsApp.init");
        assetsApp.list.init();
        assetsApp.form.init();
        // debugger; // Page is wired. Step into list.load for the first GET /assets.
        assetsApp.list.load(); // HERE_LUIS Intial pull of records from the API
    }; // HERE_LUIS
})(window.assetsApp = window.assetsApp || {});
