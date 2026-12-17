"use strict";

(function (assetsApp, undefined) {
    var fields = ["assetCode", "name", "category", "location", "status"];

    function node(tag, className, text) {
        var element = document.createElement(tag);
        if (className) {
            element.className = className;
        }
        if (text !== undefined && text !== null) {
            element.textContent = text;
        }
        return element;
    }

    // Attached as assetsApp.form. The History and Edit buttons in list.js call it.
    (function (form, undefined) {
        form.assetId = null;
        form.saving = false;

        form.init = function () {
            document.getElementById("assetForm").addEventListener("submit", form.onSubmit);
            document.getElementById("assetForm").addEventListener("input", form.onFieldInput);
            document.getElementById("assetModal").addEventListener("shown.bs.modal", function () {
                var code = document.getElementById("assetCode");
                if (code.disabled) {
                    document.getElementById("name").focus();
                    return;
                }

                code.focus();
            });
        };

        form.modal = function (id) {
            return bootstrap.Modal.getOrCreateInstance(document.getElementById(id), { focus: false });
        };

        form.open = function (asset) {
            form.assetId = asset ? asset.id : null;
            form.clearErrors();
            document.getElementById("assetModalTitle").textContent = asset ? "Edit asset" : "Add asset";
            var code = document.getElementById("assetCode");
            code.value = asset ? asset.assetCode : "";
            // The code is the unique id. On edit it stays visible and disabled.
            code.disabled = !!asset;
            document.getElementById("name").value = asset ? asset.name : "";
            document.getElementById("category").value = asset ? asset.category : "";
            document.getElementById("location").value = asset ? asset.location : "";
            document.getElementById("status").value = asset ? asset.status : "";
            form.modal("assetModal").show();
        };

        form.hide = function () {
            form.modal("assetModal").hide();
        };

        form.onFieldInput = function (event) {
            var field = event.target;
            if (!field || !field.id) {
                return;
            }

            field.classList.remove("is-invalid");
            var feedback = document.getElementById(field.id + "Error");
            if (feedback) {
                feedback.textContent = "";
            }
        };

        form.onSubmit = async function (event) {
            // HERE_LUIS
            console.log("form.onSubmit");
            event.preventDefault();
            if (form.saving) {
                return;
            }
            debugger;
            var asset = form.readForm();
            console.log("form.onSubmit asset", asset);
            var errors = form.validate(asset);
            form.showErrors(errors);
            if (Object.keys(errors).length > 0) {
                // debugger; // Local validation failed. Inspect errors before the API is called.
                return;
            }

            form.saving = true;
            document.getElementById("saveAssetButton").disabled = true;

            try {
                if (form.assetId) {
                    await assetsApp.api.update(form.assetId, asset);
                    // debugger; // Update returned. Inspect the asset and any status the API sent back.
                    assetsApp.notify("Asset updated.", "success");
                } else {
                    await assetsApp.api.post(asset); // HERE_LUIS
                    // debugger; //Captuere whether was okey or was a valdiation error or differete response code from the API
                    assetsApp.notify("Asset created.", "success");
                    form.showCreated(asset.assetCode);
                }
                debugger;
                form.hide();
                assetsApp.list.load();
            } catch (error) {
                debugger;

                if (error.body && error.body.errors) {
                    form.showErrors(error.body.errors);
                }
                // debugger; // Save failed. Inspect error.status and error.body for the API response.
                assetsApp.notify(error.message || "Save failed.", "danger");
            } finally {
                form.saving = false;
                document.getElementById("saveAssetButton").disabled = false;
            }
        };

        form.showCreated = function (assetCode) {
            document.getElementById("categoryFilter").value = "";
            document.getElementById("locationFilter").value = "";
            document.getElementById("statusFilter").value = "";
            document.getElementById("searchInput").value = assetCode;
            assetsApp.list.state.category = "";
            assetsApp.list.state.location = "";
            assetsApp.list.state.status = "";
            assetsApp.list.state.search = assetCode;
            assetsApp.list.state.page = 1;
        };

        form.readForm = function () {
            return {
                assetCode: document.getElementById("assetCode").value.trim(),
                name: document.getElementById("name").value.trim(),
                category: document.getElementById("category").value,
                location: document.getElementById("location").value,
                status: document.getElementById("status").value
            };
        };

        form.validate = function (asset) {
            var errors = {};

            if (!asset.assetCode) {
                errors.assetCode = ["Asset code is required."];
            } else if (!form.assetCodeOk(asset.assetCode)) {
                errors.assetCode = [form.assetCodeMessage()];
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

        form.assetCodeOk = function (code) {
            if (assetsApp.FORCE_4_DIGITS) {
                return /^AST-\d{4}$/.test(code);
            }

            return /^AST-\d+$/.test(code);
        };

        form.assetCodeMessage = function () {
            if (assetsApp.FORCE_4_DIGITS) {
                return "Asset code must look like AST-1001.";
            }

            return "Asset code must start with AST- followed by digits.";
        };

        form.clearErrors = function () {
            for (var index = 0; index < fields.length; index++) {
                var input = document.getElementById(fields[index]);
                var feedback = document.getElementById(fields[index] + "Error");
                input.classList.remove("is-invalid");
                feedback.textContent = "";
            }
        };

    form.showErrors = function (errors) {
            form.clearErrors();
            if (!errors) {
                return;
            }

            var keys = Object.keys(errors);
            for (var index = 0; index < keys.length; index++) {
                var key = keys[index];
                var input = document.getElementById(key);
                var feedback = document.getElementById(key + "Error");
                var messages = errors[key];
                var text = Array.isArray(messages) ? messages.join(" ") : String(messages || "");

                if (input) {
                    input.classList.add("is-invalid");
                }
                if (feedback) {
                    feedback.textContent = text;
                }
            }
        };

        // list.js calls this. getAudit hits AssetsController.GetAudit.
        form.showHistory = async function (asset) {
            try {
                var entries = await assetsApp.api.getAudit(asset.id);
                console.log("form.showHistory", asset.assetCode);
                // debugger; // History rows are in entries. Inspect the CREATED and UPDATED JSON.
                form.renderHistory(asset, entries || []);
                form.modal("auditModal").show();
            } catch (error) {
                assetsApp.notify(error.message || "Could not load history.", "danger");
            }
        };

        // Draws the entries showHistory already loaded. No second request here.
        form.renderHistory = function (asset, entries) {
            var body = document.getElementById("auditBody");
            document.getElementById("auditModalTitle").textContent = "History for " + asset.assetCode;
            body.textContent = "";

            if (entries.length === 0) {
                body.appendChild(node("p", "text-muted mb-0", "No history yet."));
                return;
            }

            for (var index = 0; index < entries.length; index++) {
                body.appendChild(form.buildEntry(entries[index]));
            }
        };

        form.buildEntry = function (entry) {
            var block = node("div", "border rounded p-3 mb-3");
            var heading = node("div", "d-flex justify-content-between");
            heading.appendChild(node("strong", "", entry.action || ""));
            heading.appendChild(node("span", "text-muted", assetsApp.formatWhen(entry.createdAt)));
            block.appendChild(heading);
            block.appendChild(node("div", "text-muted mb-2", entry.changedBy || ""));
            block.appendChild(form.changeList(entry.changes));
            return block;
        };

        form.changeList = function (changes) {
            var parsed = form.parseChanges(changes);
            var list = node("ul", "mb-0");

            if (Array.isArray(parsed)) {
                for (var index = 0; index < parsed.length; index++) {
                    var change = parsed[index];
                    list.appendChild(node("li", "", (change.field || "field") + ": " + (change.oldValue || "") + " → " + (change.newValue || "")));
                }
                return list;
            }

            if (parsed && typeof parsed === "object") {
                var keys = Object.keys(parsed);
                for (var keyIndex = 0; keyIndex < keys.length; keyIndex++) {
                    list.appendChild(node("li", "", keys[keyIndex] + ": " + parsed[keys[keyIndex]]));
                }
                return list;
            }

            return node("pre", "mb-0", changes || "");
        };

        form.parseChanges = function (value) {
            if (!value) {
                return null;
            }

            try {
                return JSON.parse(value);
            } catch (error) {
                return null;
            }
        };
    })(assetsApp.form = assetsApp.form || {});
})(window.assetsApp = window.assetsApp || {});
