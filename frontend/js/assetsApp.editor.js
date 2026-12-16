"use strict";

(function (assetsApp, undefined) {
    (function (editor, undefined) {
        var fields = ["assetCode", "name", "category", "location", "status"];

        editor.assetId = null;
        editor.saving = false;

        editor.init = function () {
            document.getElementById("assetForm").addEventListener("submit", editor.onSubmit);
        };

        editor.open = function (asset) {
            editor.assetId = asset ? asset.id : null;
            editor.clearErrors();
            document.getElementById("assetModalTitle").textContent = asset ? "Edit asset" : "Add asset";
            document.getElementById("assetCode").value = asset ? asset.assetCode : "";
            document.getElementById("name").value = asset ? asset.name : "";
            document.getElementById("category").value = asset ? asset.category : "";
            document.getElementById("location").value = asset ? asset.location : "";
            document.getElementById("status").value = asset ? asset.status : "";
            bootstrap.Modal.getOrCreateInstance(document.getElementById("assetModal")).show();
        };

        editor.hide = function () {
            bootstrap.Modal.getOrCreateInstance(document.getElementById("assetModal")).hide();
        };

        editor.onSubmit = async function (event) {
            event.preventDefault();
            if (editor.saving) {
                return;
            }

            var asset = editor.readForm();
            var errors = editor.validate(asset);
            editor.showErrors(errors);
            if (Object.keys(errors).length > 0) {
                return;
            }

            editor.saving = true;
            document.getElementById("saveAssetButton").disabled = true;

            try {
                if (editor.assetId) {
                    await assetsApp.api.updateAsset(editor.assetId, asset);
                    assetsApp.notify("Asset updated.", "success");
                } else {
                    await assetsApp.api.createAsset(asset);
                    assetsApp.notify("Asset created.", "success");
                    document.getElementById("categoryFilter").value = "";
                    document.getElementById("locationFilter").value = "";
                    document.getElementById("statusFilter").value = "";
                    document.getElementById("searchInput").value = asset.assetCode;
                    assetsApp.list.state.category = "";
                    assetsApp.list.state.location = "";
                    assetsApp.list.state.status = "";
                    assetsApp.list.state.search = asset.assetCode;
                    assetsApp.list.state.page = 1;
                }

                editor.hide();
                assetsApp.list.load();
            } catch (error) {
                if (error.body && error.body.errors) {
                    editor.showErrors(error.body.errors);
                }

                assetsApp.notify(error.message || "Save failed.", "danger");
            } finally {
                editor.saving = false;
                document.getElementById("saveAssetButton").disabled = false;
            }
        };

        editor.readForm = function () {
            return {
                assetCode: document.getElementById("assetCode").value.trim(),
                name: document.getElementById("name").value.trim(),
                category: document.getElementById("category").value,
                location: document.getElementById("location").value,
                status: document.getElementById("status").value
            };
        };

        editor.validate = function (asset) {
            var errors = {};

            if (!asset.assetCode) {
                errors.assetCode = ["Asset code is required."];
            } else if (!/^AST-\d{4}$/.test(asset.assetCode)) {
                errors.assetCode = ["Asset code must look like AST-1001."];
            }

            if (!asset.name) {
                errors.name = ["Name is required."];
            } else if (asset.name.length > 100) {
                errors.name = ["Name must be 100 characters or fewer."];
            }

            if (!asset.category) {
                errors.category = ["Select a valid category."];
            }

            if (!asset.location) {
                errors.location = ["Select a valid location."];
            }

            if (!asset.status) {
                errors.status = ["Select a valid status."];
            }

            return errors;
        };

        editor.clearErrors = function () {
            for (var index = 0; index < fields.length; index++) {
                var input = document.getElementById(fields[index]);
                var feedback = document.getElementById(fields[index] + "Error");
                input.classList.remove("is-invalid");
                feedback.textContent = "";
            }
        };

        editor.showErrors = function (errors) {
            editor.clearErrors();
            if (!errors) {
                return;
            }

            var keys = Object.keys(errors);
            for (var index = 0; index < keys.length; index++) {
                var key = keys[index];
                var input = document.getElementById(key);
                var feedback = document.getElementById(key + "Error");
                var messages = errors[key];
                var text = "";

                if (Array.isArray(messages)) {
                    text = messages.join(" ");
                } else if (messages) {
                    text = String(messages);
                }

                if (input) {
                    input.classList.add("is-invalid");
                }

                if (feedback) {
                    feedback.textContent = text;
                }
            }
        };

        editor.showHistory = async function (asset) {
            try {
                var entries = await assetsApp.api.getAudit(asset.id);
                editor.renderHistory(asset, entries || []);
                bootstrap.Modal.getOrCreateInstance(document.getElementById("auditModal")).show();
            } catch (error) {
                assetsApp.notify(error.message || "Could not load history.", "danger");
            }
        };

        editor.renderHistory = function (asset, entries) {
            document.getElementById("auditModalTitle").textContent = "History for " + asset.assetCode;
            var body = document.getElementById("auditBody");
            body.textContent = "";

            if (entries.length === 0) {
                var empty = document.createElement("p");
                empty.className = "text-muted mb-0";
                empty.textContent = "No history yet.";
                body.appendChild(empty);
                return;
            }

            for (var index = 0; index < entries.length; index++) {
                body.appendChild(editor.buildEntry(entries[index]));
            }
        };

        editor.buildEntry = function (entry) {
            var block = document.createElement("div");
            block.className = "border rounded p-3 mb-3";

            var heading = document.createElement("div");
            heading.className = "d-flex justify-content-between";

            var action = document.createElement("strong");
            action.textContent = entry.action || "";
            heading.appendChild(action);

            var when = document.createElement("span");
            when.className = "text-muted";
            when.textContent = assetsApp.formatWhen(entry.createdAt);
            heading.appendChild(when);
            block.appendChild(heading);

            var who = document.createElement("div");
            who.className = "text-muted mb-2";
            who.textContent = entry.changedBy || "";
            block.appendChild(who);

            var parsed = editor.parseChanges(entry.changes);
            if (Array.isArray(parsed)) {
                var list = document.createElement("ul");
                list.className = "mb-0";
                for (var index = 0; index < parsed.length; index++) {
                    var item = document.createElement("li");
                    var change = parsed[index];
                    item.textContent = (change.field || "field") + ": " + (change.oldValue || "") + " → " + (change.newValue || "");
                    list.appendChild(item);
                }
                block.appendChild(list);
            } else if (parsed && typeof parsed === "object") {
                var snapshot = document.createElement("ul");
                snapshot.className = "mb-0";
                var keys = Object.keys(parsed);
                for (var keyIndex = 0; keyIndex < keys.length; keyIndex++) {
                    var row = document.createElement("li");
                    row.textContent = keys[keyIndex] + ": " + parsed[keys[keyIndex]];
                    snapshot.appendChild(row);
                }
                block.appendChild(snapshot);
            } else {
                var raw = document.createElement("pre");
                raw.className = "mb-0";
                raw.textContent = entry.changes || "";
                block.appendChild(raw);
            }

            return block;
        };

        editor.parseChanges = function (value) {
            if (!value) {
                return null;
            }

            try {
                return JSON.parse(value);
            } catch (error) {
                return null;
            }
        };
    })(assetsApp.editor = assetsApp.editor || {});
})(window.assetsApp = window.assetsApp || {});
