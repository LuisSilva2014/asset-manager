"use strict";

(function (assetsApp, undefined) {
    function toQueryString(query) {
        var parts = [];
        var keys = Object.keys(query);

        for (var index = 0; index < keys.length; index++) {
            var key = keys[index];
            var value = query[key];
            if (value !== null && value !== undefined && String(value).trim() !== "") {
                parts.push(encodeURIComponent(key) + "=" + encodeURIComponent(value));
            }
        }

        return parts.join("&");
    }

    // Relative paths. The host that served index.html also answers /assets.
    async function send(url, options) {
        var response = await fetch(url, options);
        var text = await response.text();
        var body = null;

        if (text) {
            try {
                body = JSON.parse(text);
            } catch (parseError) {
                body = { message: text };
            }
        }

        if (!response.ok) {
            var message = "Request failed.";
            if (body && body.message) {
                message = body.message;
            } else if (body && body.title) {
                message = body.title;
            }

            var requestError = new Error(message);
            requestError.status = response.status;
            requestError.body = body;
            // debugger; // API returned an error. Inspect response.status and body.
            throw requestError;
        }

        return body;
    }

    // Attached as assetsApp.api. list.load and form.showHistory call these.
    (function (api, undefined) {
        api.getAll = async function (query) {
            var url = "/assets?" + toQueryString(query);

            /*
            $.ajax({
                url: url,
                type: "GET",
                dataType: "json",
                success: function (data) {
                },
                error: function (xhr, ajaxOptions, thrownError) {
                }
            });
            */

            var data = await send(url, { method: "GET" });
            var preview = data && data.items ? data.items.slice(0, 5) : [];
            console.log("api.getAll", url, data);
            console.table(preview);
            // debugger; // List response. data.items is the page. preview is the first 5 rows.
            return data;
        };

        api.post = async function (asset) {
            /*
            $.ajax({
                url: "/assets",
                type: "POST",
                contentType: "application/json; charset=utf-8",
                dataType: "json",
                data: JSON.stringify(asset),
                success: function (data) {
                },
                error: function (xhr, ajaxOptions, thrownError) {
                }
            });
            */

            var data = await send("/assets", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(asset)
            });
            console.log("api.post", data);
            return data;
        };

        api.update = async function (id, asset) {
            var url = "/assets/" + id;

            /*
            $.ajax({
                url: url,
                type: "PUT",
                contentType: "application/json; charset=utf-8",
                dataType: "json",
                data: JSON.stringify(asset),
                success: function (data) {
                },
                error: function (xhr, ajaxOptions, thrownError) {
                }
            });
            */

            var data = await send(url, {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(asset)
            });
            console.log("api.update", id, data);
            return data;
        };

        api.getAudit = async function (id) {
            var url = "/assets/" + id + "/audit";

            /*
            $.ajax({
                url: url,
                type: "GET",
                dataType: "json",
                success: function (data) {
                },
                error: function (xhr, ajaxOptions, thrownError) {
                }
            });
            */

            var data = await send(url, { method: "GET" });
            console.log("api.getAudit", url);
            console.table(data || []);
            return data;
        };
    })(assetsApp.api = assetsApp.api || {});
})(window.assetsApp = window.assetsApp || {});
