(() => {
    "use strict";
    const root = document.getElementById("management");
    const api = root.dataset.api;
    const $ = id => document.getElementById(id);
    const configs = {
        movies: { label: "Movies", singular: "movie", columns: ["name", "price", "cinemaId", "categoryId", "startDate"], fields: [
            ["name","Name","text",true], ["description","Description","textarea"], ["price","Price","number",true],
            ["imageUrl","Image URL","text"], ["startDate","Start date","datetime-local",true],
            ["endDate","End date","datetime-local",true], ["cinemaId","Cinema","cinemas",true],
            ["categoryId","Category","categories",true], ["actorIds","Actors","actors"]
        ] },
        cinemas: { label: "Cinemas", singular: "cinema", columns: ["name","address","description"], fields: [
            ["name","Name","text",true], ["description","Description","textarea"], ["logo","Logo URL","text"], ["address","Address","text"]
        ] },
        categories: { label: "Categories", singular: "category", columns: ["name","description"], fields: [
            ["name","Name","text",true], ["description","Description","textarea"]
        ] },
        actors: { label: "Actors", singular: "actor", columns: ["fullName","bio"], fields: [
            ["fullName","Full name","text",true], ["bio","Biography","textarea"], ["profilePictureUrl","Profile picture URL","text"]
        ] }
    };
    let token = sessionStorage.getItem("cinemaManagementToken") || "";
    const requestedTable = new URLSearchParams(window.location.search).get("table");
    let current = requestedTable && Object.hasOwn(configs, requestedTable) ? requestedTable : "movies";
    let editing = null, records = [], lookups = {}, generation = 0, busy = false;
    function element(tag, text, cls) {
        const el = document.createElement(tag);
        if (text !== undefined) el.textContent = text;
        if (cls) el.className = cls;
        return el;
    }
    function notice(message, error = false) {
        $("notice").textContent = message;
        $("notice").className = "alert " + (error ? "alert-danger" : "alert-success");
    }
    async function request(path, options = {}) {
        const isAuth = path.startsWith("auth/");
        const response = await fetch(api + path, { ...options, headers: { "Content-Type": "application/json", ...(!isAuth && token ? { Authorization: "Bearer " + token } : {}), ...options.headers } });
        if (!response.ok) {
            if (response.status === 401 && !isAuth) {
                token = ""; sessionStorage.removeItem("cinemaManagementToken");
                closeEditor(); updateAuth();
                throw new Error("Your session expired. Sign in again to continue.");
            }
            if (response.status === 403) throw new Error("A Manager or Admin role is required.");
            let detail = "";
            try {
                const body = await response.json();
                detail = body.detail || body.message || (body.errors && Object.values(body.errors).flat().join(" ")) || body.title;
            } catch { }
            throw new Error(detail || (response.status === 401 ? "Invalid email or password." : "Request failed (" + response.status + ")."));
        }
        return response.status === 204 ? null : await response.json();
    }
    function labelFor(key) {
        return configs[current].fields.find(f => f[0] === key)?.[1] || key;
    }
    function display(key, value) {
        const collection = { cinemaId: "cinemas", categoryId: "categories" }[key];
        if (collection) return lookups[collection]?.find(x => x.id === value)?.name || String(value);
        if (key.endsWith("Date") && value) return value.replace("T", " ").slice(0, 16);
        return value ?? "";
    }
    function closeEditor() {
        editing = null;
        $("editor").hidden = true;
        $("record-form").reset();
    }
    function renderTabs() {
        $("tabs").replaceChildren();
        for (const [key, config] of Object.entries(configs)) {
            const button = element("button", config.label, "btn " + (key === current ? "btn-primary" : "btn-outline-secondary"));
            button.type = "button";
            button.setAttribute("aria-current", key === current ? "page" : "false");
            button.onclick = () => { if (!busy) { current = key; closeEditor(); renderTabs(); load(); } };
            $("tabs").append(button);
        }
    }
    function renderTable() {
        const columns = configs[current].columns;
        const header = element("tr");
        for (const key of columns) header.append(element("th", labelFor(key)));
        header.append(element("th", "Actions"));
        $("head").replaceChildren(header);
        $("rows").replaceChildren();
        if (!records.length) {
            const row = element("tr"), cell = element("td", "No records yet.");
            cell.colSpan = columns.length + 1; row.append(cell); $("rows").append(row);
        }
        for (const record of records) {
            const row = element("tr");
            for (const key of columns) row.append(element("td", display(key, record[key])));
            const cell = element("td"), actions = element("div", undefined, "actions");
            const edit = element("button", "Edit", "btn btn-sm btn-outline-primary");
            const remove = element("button", "Delete", "btn btn-sm btn-outline-danger");
            edit.type = remove.type = "button";
            edit.disabled = remove.disabled = !token;
            edit.onclick = () => { if (!busy) openEditor(record); };
            remove.onclick = async () => {
                if (busy || !confirm("Delete this " + configs[current].singular + "? Related actor links will also be removed if applicable.")) return;
                busy = true;
                try { await request(current + "/" + record.id, { method: "DELETE" }); closeEditor(); await load(); notice("Record deleted."); }
                catch (e) { notice(e.message, true); }
                finally { busy = false; }
            };
            actions.append(edit, remove); cell.append(actions); row.append(cell); $("rows").append(row);
        }
    }
    async function load() {
        const token = ++generation, kind = current;
        $("list-title").textContent = configs[kind].label;
        $("add").disabled = true;
        $("rows").replaceChildren(); $("head").replaceChildren();
        notice("");
        try {
            const data = await request(kind);
            const refs = kind === "movies" ? await Promise.all(["cinemas","categories","actors"].map(k => request(k))) : [];
            if (token !== generation) return;
            records = data;
            if (kind === "movies") ["cinemas","categories","actors"].forEach((k,i) => lookups[k] = refs[i]);
            renderTable(); $("add").disabled = !token;
        } catch (e) { if (token === generation) notice(e.message, true); }
    }
    function openEditor(record = null) {
        editing = record?.id ?? null;
        $("editor-title").textContent = (record ? "Edit " : "Add ") + configs[current].singular;
        $("fields").replaceChildren();
        for (const [key, label, type, required] of configs[current].fields) {
            const wrap = element("div", undefined, "field"), caption = element("label", label);
            caption.htmlFor = "field-" + key;
            let input;
            if (["cinemas","categories","actors"].includes(type)) {
                input = element("select", undefined, "form-select");
                input.multiple = type === "actors";
                if (!input.multiple) { const opt = element("option", "Select " + label.toLowerCase()); opt.value = ""; input.append(opt); }
                for (const item of lookups[type] || []) {
                    const opt = element("option", item.name || item.fullName);
                    opt.value = item.id;
                    opt.selected = input.multiple ? (record?.[key] || []).includes(item.id) : record?.[key] === item.id;
                    input.append(opt);
                }
            } else {
                input = element(type === "textarea" ? "textarea" : "input", undefined, "form-control");
                if (type !== "textarea") input.type = type;
                if (type === "number") { input.min = "0"; input.step = "0.01"; }
                let value = record?.[key] ?? "";
                if (type === "datetime-local" && value) value = value.slice(0,16);
                input.value = value;
            }
            input.id = "field-" + key; input.name = key; input.required = !!required;
            wrap.append(caption, input); $("fields").append(wrap);
        }
        $("editor").hidden = false;
        $("fields").querySelector("input,select,textarea")?.focus();
    }
    $("record-form").onsubmit = async event => {
        event.preventDefault(); if (busy) return;
        const data = {};
        for (const [key,, type] of configs[current].fields) {
            const input = $("field-" + key);
            data[key] = type === "actors" ? Array.from(input.selectedOptions, o => Number(o.value))
                : ["number","cinemas","categories"].includes(type) ? Number(input.value) : input.value;
        }
        busy = true; $("save").disabled = true;
        try {
            await request(current + (editing === null ? "" : "/" + editing), {
                method: editing === null ? "POST" : "PUT", body: JSON.stringify(data)
            });
            closeEditor(); await load(); notice("Record saved.");
        } catch (e) { notice(e.message, true); }
        finally { busy = false; $("save").disabled = false; }
    };
    $("add").onclick = () => { if (!busy) openEditor(); };
    $("cancel").onclick = closeEditor;
    $("refresh").onclick = () => { if (!busy) { closeEditor(); load(); } };
    function updateAuth() {
        $("login-form").hidden = !!token;
        $("show-register").hidden = !!token;
        $("register-form").hidden = true;
        $("signed-in").hidden = !token;
        $("add").disabled = !token;
        renderTable();
    }
    $("show-register").onclick = () => {
        $("login-form").hidden = true; $("show-register").hidden = true; $("register-form").hidden = false;
    };
    $("back-login").onclick = () => { $("register-form").reset(); updateAuth(); };
    $("register-form").onsubmit = async event => {
        event.preventDefault();
        const password = $("register-password").value, confirmPassword = $("register-confirm").value;
        if (password !== confirmPassword) { notice("Passwords do not match.", true); return; }
        try {
            await request("auth/register", { method: "POST", body: JSON.stringify({
                firstName: $("register-first").value, lastName: $("register-last").value,
                email: $("register-email").value, password, confirmPassword
            }) });
            $("login-email").value = $("register-email").value;
            $("register-form").reset(); updateAuth();
            notice("Account created. An administrator must assign the Manager or Admin role before you can edit.");
        } catch (e) { notice(e.message, true); }
    };
    $("login-form").onsubmit = async event => {
        event.preventDefault();
        try {
            const result = await request("auth/login", { method: "POST", body: JSON.stringify({
                email: $("login-email").value, password: $("login-password").value
            }) });
            if (!result.user?.roles?.some(role => ["Admin", "Manager"].includes(role))) {
                notice("A Manager or Admin account is required.", true); return;
            }
            token = result.token;
            sessionStorage.setItem("cinemaManagementToken", token);
            $("login-form").reset(); updateAuth(); notice("Signed in.");
        } catch (e) { notice(e.message, true); }
    };
    $("sign-out").onclick = () => {
        token = ""; sessionStorage.removeItem("cinemaManagementToken"); closeEditor(); updateAuth(); notice("Signed out.");
    };
    updateAuth(); renderTabs(); load();
})();
