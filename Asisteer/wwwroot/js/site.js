// Asisteer: küçük arayüz yardımcıları.
document.addEventListener("DOMContentLoaded", function () {
    // Liste süzme: <input data-filter-list="#id"> yazdıkça hedef listedeki etiketleri süzer.
    document.querySelectorAll("[data-filter-list]").forEach(function (input) {
        var target = document.querySelector(input.getAttribute("data-filter-list"));
        if (!target) return;
        input.addEventListener("input", function () {
            var q = input.value.toLocaleLowerCase("tr-TR").trim();
            target.querySelectorAll("[data-filter-item]").forEach(function (item) {
                var text = item.textContent.toLocaleLowerCase("tr-TR");
                item.style.display = !q || text.indexOf(q) !== -1 ? "" : "none";
            });
        });
    });

    // Soru türüne göre seçenek alanını göster/gizle.
    function syncOptions(select) {
        var box = select.closest(".question-box");
        if (!box) return;
        var opts = box.querySelector("[data-options]");
        if (!opts) return;
        var needs = select.value === "Dropdown" || select.value === "MultipleChoice";
        opts.style.display = needs ? "" : "none";
    }
    document.querySelectorAll("[data-question-type]").forEach(function (select) {
        syncOptions(select);
        select.addEventListener("change", function () { syncOptions(select); });
    });

    // Ücret türüne göre ücret açıklaması alanını göster/gizle.
    var comp = document.querySelectorAll("input[name='Compensation']");
    var note = document.querySelector("[data-comp-note]");
    function syncComp() {
        if (!note) return;
        var paid = Array.prototype.some.call(comp, function (r) { return r.checked && r.value === "Paid"; });
        note.style.display = paid ? "" : "none";
    }
    comp.forEach(function (r) { r.addEventListener("change", syncComp); });
    syncComp();

    document.querySelectorAll("[data-combo]").forEach(initCombo);

    // Beceri seçicisi: bölüme göre gruplu beceriler, bölüm işareti kaldırılınca tüm beceriler içinde arama.
    document.querySelectorAll("[data-skill-picker]").forEach(initSkillPicker);

    // Çift gönderimi engelle.
    document.querySelectorAll("form[data-once]").forEach(function (form) {
        form.addEventListener("submit", function () {
            form.querySelectorAll("button[type=submit]").forEach(function (b) { b.disabled = true; });
        });
    });

    initVerifiedBadge();
    initAccountMenu();
});

// Profil rozeti: gri ipucu kapanır, düğme doğrulama penceresini açar.
function initVerifiedBadge() {
    var root = document.getElementById("dogrulama");
    if (!root || root.getAttribute("data-ready") === "1") return;
    root.setAttribute("data-ready", "1");

    var pop = root.querySelector("[data-verify-pop]");
    var key = "asisteer.verifyTip";
    if (pop) {
        try {
            if (localStorage.getItem(key) === "1") pop.hidden = true;
        } catch (e) { /* gizli pencerede depo kapalı olabilir */ }
        var closePop = root.querySelector("[data-verify-pop-close]");
        if (closePop) {
            closePop.addEventListener("click", function (ev) {
                ev.preventDefault();
                ev.stopPropagation();
                pop.hidden = true;
                try { localStorage.setItem(key, "1"); } catch (e) { /* yok say */ }
            });
        }
    }

    var dialog = document.querySelector("dialog.verify-dialog");
    var openBtn = root.querySelector("[data-verify-open]");
    if (openBtn && dialog) {
        if (dialog.parentElement !== document.body) document.body.appendChild(dialog);
        openBtn.addEventListener("click", function () {
            if (!dialog.open) dialog.showModal();
        });
        var closeBtn = dialog.querySelector("[data-verify-close]");
        if (closeBtn) closeBtn.addEventListener("click", function () { dialog.close(); });
        var dogrula = new URLSearchParams(location.search).get("dogrula") === "1";
        if ((root.getAttribute("data-open") === "1" || dogrula) && !dialog.open) dialog.showModal();
        if (dogrula) {
            var params = new URLSearchParams(location.search);
            params.delete("dogrula");
            var qs = params.toString();
            history.replaceState(null, "", location.pathname + (qs ? "?" + qs : "") + location.hash);
        }
    }
}

function initAccountMenu() {
    var root = document.querySelector("[data-account-menu]");
    if (!root) return;
    var btn = root.querySelector("[data-account-open]");
    var pop = root.querySelector("[data-account-pop]");
    if (!btn || !pop) return;
    var timer = 0;

    function open() {
        clearTimeout(timer);
        pop.hidden = false;
        root.classList.add("is-open");
        btn.setAttribute("aria-expanded", "true");
    }
    function close() {
        clearTimeout(timer);
        pop.hidden = true;
        root.classList.remove("is-open");
        btn.setAttribute("aria-expanded", "false");
    }
    root.addEventListener("mouseenter", open);
    root.addEventListener("mouseleave", function () {
        timer = setTimeout(close, 160);
    });
    document.addEventListener("click", function (ev) {
        if (!root.contains(ev.target)) close();
    });
    document.addEventListener("keydown", function (ev) {
        if (ev.key === "Escape" && !pop.hidden) close();
    });

    var verifyGo = root.querySelector("[data-verify-go]");
    if (verifyGo) {
        verifyGo.addEventListener("click", function (ev) {
            var dialog = document.querySelector("dialog.verify-dialog");
            if (!dialog) return;
            ev.preventDefault();
            close();
            if (!dialog.open) dialog.showModal();
        });
    }

    var logout = document.querySelector("dialog.logout-dialog");
    var openLogout = root.querySelector("[data-logout-open]");
    if (logout && openLogout) {
        if (logout.parentElement !== document.body) document.body.appendChild(logout);
        openLogout.addEventListener("click", function () {
            close();
            if (!logout.open) logout.showModal();
        });
        logout.querySelectorAll("[data-logout-cancel]").forEach(function (b) {
            b.addEventListener("click", function () { logout.close(); });
        });
        logout.addEventListener("click", function (ev) {
            if (ev.target === logout) logout.close();
        });
    }
}

function initSkillPicker(root) {
    var catalogEl = root.querySelector("[data-skill-catalog]");
    var valueInput = root.querySelector("[data-skill-value]");
    var deptSelect = document.querySelector(root.getAttribute("data-dept-select"));
    if (!catalogEl || !valueInput) return;

    var data = JSON.parse(catalogEl.textContent);
    var max = parseInt(root.getAttribute("data-max"), 10) || 20;
    var lower = function (s) { return s.toLocaleLowerCase("tr-TR").trim(); };
    var el = function (sel) { return root.querySelector(sel); };

    var groupsByKey = {};
    var labelOf = {};
    var allSkills = [];
    data.groups.forEach(function (g) {
        groupsByKey[g.k] = g;
        g.s.forEach(function (s) {
            var k = lower(s);
            if (!labelOf[k]) { labelOf[k] = s; allSkills.push({ label: s, key: k, group: g.n }); }
        });
    });

    var selected = valueInput.value.split(",")
        .map(function (s) { return s.trim(); })
        .filter(function (s) { return s.length >= 2; })
        .map(function (s) { return labelOf[lower(s)] || s; });
    var deptOn = true;
    var openKey = "";
    var warn = "";

    function isSelected(label) {
        var k = lower(label);
        return selected.some(function (s) { return lower(s) === k; });
    }

    function toggle(label) {
        var k = lower(label);
        if (isSelected(label)) {
            selected = selected.filter(function (s) { return lower(s) !== k; });
            warn = "";
        } else if (selected.length >= max) {
            warn = "En fazla " + max + " beceri seçebilirsin.";
        } else {
            selected.push(label);
            warn = "";
        }
        render();
    }

    function chip(label, on, title) {
        var b = document.createElement("button");
        b.type = "button";
        b.className = "skill-chip" + (on ? " on" : "");
        b.textContent = label;
        b.setAttribute("aria-pressed", on ? "true" : "false");
        if (title) b.title = title;
        b.addEventListener("click", function () { toggle(label); });
        return b;
    }

    function renderSelected() {
        var box = el("[data-skill-selected]");
        box.innerHTML = "";
        if (selected.length === 0) {
            var empty = document.createElement("span");
            empty.className = "skill-empty";
            empty.textContent = root.hasAttribute("data-skill-pop")
                ? "Tıkla: ara, listeden seç veya yazıp Enter'a bas"
                : "Henüz beceri seçmedin.";
            box.appendChild(empty);
        }
        selected.forEach(function (s) {
            var b = document.createElement("button");
            b.type = "button";
            b.className = "skill-chip on removable";
            b.textContent = s;
            b.title = "Kaldır";
            b.setAttribute("aria-label", s + " becerisini kaldır");
            b.addEventListener("click", function () { toggle(s); });
            box.appendChild(b);
        });
        var count = el("[data-skill-count]");
        count.textContent = warn || (selected.length + " / " + max);
        count.classList.toggle("warn", !!warn);
        valueInput.value = selected.join(", ");
    }

    function visibleKeys() {
        var deptId = deptSelect ? deptSelect.value : "";
        var own = deptId && data.depts[deptId] ? data.depts[deptId] : null;
        if (!own || !deptOn) return [];
        return own;
    }

    function renderGroups(keys) {
        var box = el("[data-skill-groups]");
        box.innerHTML = "";
        if (keys.indexOf(openKey) === -1) openKey = "";
        if (!keys.length) return;

        var pills = document.createElement("div");
        pills.className = "skill-pills";
        keys.forEach(function (key) {
            var g = groupsByKey[key];
            if (!g) return;
            var b = document.createElement("button");
            b.type = "button";
            var open = openKey === key;
            b.className = "skill-pill" + (open ? " on" : "");
            b.textContent = g.n;
            b.setAttribute("aria-expanded", open ? "true" : "false");
            var picked = g.s.filter(isSelected).length;
            if (picked) {
                var n = document.createElement("span");
                n.className = "skill-pill-n";
                n.textContent = picked;
                b.appendChild(n);
            }
            b.addEventListener("click", function () {
                openKey = openKey === key ? "" : key;
                render();
            });
            pills.appendChild(b);
        });
        box.appendChild(pills);

        if (!openKey) return;
        var panel = document.createElement("div");
        panel.className = "skill-panel";
        groupsByKey[openKey].s.forEach(function (s) { panel.appendChild(chip(s, isSelected(s))); });
        box.appendChild(panel);
    }

    function renderResults() {
        var box = el("[data-skill-results]");
        var q = lower(el("[data-skill-search]").value);
        box.innerHTML = "";
        if (!q) { box.hidden = true; return; }
        box.hidden = false;
        var hits = allSkills.filter(function (s) { return s.key.indexOf(q) !== -1; });
        hits.sort(function (a, b) { return (a.key.indexOf(q) === 0 ? 0 : 1) - (b.key.indexOf(q) === 0 ? 0 : 1); });
        hits.slice(0, 30).forEach(function (s) { box.appendChild(chip(s.label, isSelected(s.label), s.group)); });

        var raw = el("[data-skill-search]").value.trim().replace(/\s+/g, " ").replace(/,/g, "");
        var exact = hits.some(function (s) { return s.key === lower(raw); }) || isSelected(raw);
        if (!exact && raw.length >= 2 && raw.length <= 40) {
            var add = document.createElement("button");
            add.type = "button";
            add.className = "skill-chip add";
            add.textContent = "+ “" + raw + "” ekle";
            add.addEventListener("click", function () { toggle(raw); el("[data-skill-search]").value = ""; render(); });
            box.appendChild(add);
        } else if (hits.length === 0) {
            var none = document.createElement("span");
            none.className = "skill-empty";
            none.textContent = "Sonuç yok.";
            box.appendChild(none);
        }
    }

    function render() {
        renderSelected();
        var deptId = deptSelect ? deptSelect.value : "";
        var hasDept = !!(deptId && data.depts[deptId]);

        el("[data-skill-dept]").hidden = !hasDept;
        el("[data-skill-nodept]").hidden = hasDept;
        if (hasDept) {
            var opt = deptSelect.options[deptSelect.selectedIndex];
            el("[data-dept-name]").textContent = opt ? opt.text : "";
            var toggleBtn = el("[data-dept-toggle]");
            toggleBtn.classList.toggle("on", deptOn);
            toggleBtn.setAttribute("aria-pressed", deptOn ? "true" : "false");
        }

        renderGroups(visibleKeys());
        renderResults();
    }

    el("[data-dept-toggle]").addEventListener("click", function () {
        deptOn = !deptOn;
        openKey = "";
        render();
    });
    el("[data-skill-search]").addEventListener("input", renderResults);
    el("[data-skill-search]").addEventListener("keydown", function (e) {
        if (e.key !== "Enter") return;
        e.preventDefault();
        var search = el("[data-skill-search]");
        var raw = search.value.trim().replace(/\s+/g, " ").replace(/,/g, "");
        if (raw.length < 2 || raw.length > 40) return;
        var known = allSkills.filter(function (s) { return s.key === lower(raw); })[0];
        var label = known ? known.label : raw;
        search.value = "";
        if (!isSelected(label)) toggle(label);
        else render();
    });
    if (deptSelect) deptSelect.addEventListener("change", function () { deptOn = true; openKey = ""; render(); });

    var pop = el("[data-skill-pop-panel]");
    var launch = el("[data-skill-pop-open]");
    if (pop && launch) {
        function openPop() {
            pop.hidden = false;
            launch.setAttribute("aria-expanded", "true");
            el("[data-skill-search]").focus();
        }
        function closePop() {
            pop.hidden = true;
            launch.setAttribute("aria-expanded", "false");
        }
        launch.addEventListener("click", function (e) {
            if (e.target.closest(".skill-chip")) return;
            if (pop.hidden) openPop();
        });
        launch.addEventListener("keydown", function (e) {
            if (e.target.closest(".skill-chip")) return;
            if (e.key !== "Enter" && e.key !== " ") return;
            e.preventDefault();
            if (pop.hidden) openPop();
        });
        var pointerInside = false;
        document.addEventListener("mousedown", function (e) {
            pointerInside = root.contains(e.target);
        });
        document.addEventListener("click", function () {
            if (!pointerInside) closePop();
        });
        root.addEventListener("keydown", function (e) {
            if (e.key === "Escape") closePop();
        });
    }

    render();
}

function initCombo(root) {
    var mode = root.getAttribute("data-combo-mode");
    var search = root.querySelector("[data-combo-search]");
    var menu = root.querySelector("[data-combo-menu]");
    var list = root.querySelector("[data-combo-list]");
    var custom = root.querySelector("[data-combo-custom]");
    var otherBtn = root.querySelector("[data-combo-other]");
    var lower = function (s) { return (s || "").toLocaleLowerCase("tr-TR").trim(); };
    var items = [];
    var valueInput = null;
    var select = null;

    if (mode === "text") {
        valueInput = root.querySelector("[data-combo-value]");
        var catalogsEl = root.querySelector("[data-combo-catalogs]");
        if (catalogsEl) {
            var catalogs = JSON.parse(catalogsEl.textContent);
            var typeSelect = document.querySelector(root.getAttribute("data-combo-depends"));
            var applyCatalog = function (key) {
                var names = (key && catalogs[key]) || [];
                items = names.map(function (t) { return { value: t, text: t }; });
                search.disabled = !key;
                search.placeholder = key ? "Kurum ara" : "Önce kurum tipini seç";
            };
            applyCatalog(typeSelect ? typeSelect.value : "");
            if (typeSelect) {
                typeSelect.addEventListener("change", function () {
                    other = false;
                    if (custom) { custom.hidden = true; custom.value = ""; }
                    valueInput.value = "";
                    search.value = "";
                    applyCatalog(typeSelect.value);
                    close();
                });
            }
        } else {
            var catalogEl = root.querySelector("[data-combo-items]");
            if (!catalogEl) return;
            items = JSON.parse(catalogEl.textContent).map(function (t) {
                return { value: t, text: t };
            });
        }
    } else {
        select = root.querySelector("select");
        items = Array.prototype.filter.call(select.options, function (o) { return o.value; }).map(function (o) {
            return { value: o.value, text: o.text };
        });
    }

    var other = false;

    function selectedText() {
        if (mode === "text") return valueInput.value;
        var found = items.filter(function (i) { return i.value === select.value; })[0];
        return found ? found.text : "";
    }

    function renderList() {
        var q = lower(search.value);
        if (q === "diğer" || q === lower(selectedText())) q = "";
        list.innerHTML = "";
        var shown = 0;
        items.forEach(function (item) {
            if (q && lower(item.text).indexOf(q) === -1) return;
            shown++;
            var b = document.createElement("button");
            b.type = "button";
            b.className = "combo-item";
            if ((mode === "text" && valueInput.value === item.value) || (mode !== "text" && select.value === item.value)) b.className += " on";
            b.textContent = item.text;
            b.addEventListener("mousedown", function (e) { e.preventDefault(); });
            b.addEventListener("click", function () { pick(item); });
            list.appendChild(b);
        });
        if (!shown) {
            var empty = document.createElement("span");
            empty.className = "combo-empty";
            empty.textContent = otherBtn ? "Listede yok. Diğer ile yazabilirsin." : "Listede yok.";
            list.appendChild(empty);
        }
    }

    function open() { if (search.disabled) return; menu.hidden = false; renderList(); }
    function close() { menu.hidden = true; }

    function pick(item) {
        other = false;
        if (custom) { custom.hidden = true; custom.value = ""; }
        search.value = item.text;
        if (mode === "text") valueInput.value = item.text;
        else { select.value = item.value; select.dispatchEvent(new Event("change")); }
        close();
    }

    function pickOther() {
        if (!custom) return;
        other = true;
        custom.hidden = false;
        search.value = "Diğer";
        if (mode === "text") valueInput.value = custom.value.trim();
        else if (select.value) { select.value = ""; select.dispatchEvent(new Event("change")); }
        close();
        custom.focus();
    }

    search.addEventListener("focus", function () { search.select(); open(); });
    search.addEventListener("input", function () {
        if (other && custom) { other = false; custom.hidden = true; custom.value = ""; }
        if (mode === "text") valueInput.value = "";
        else if (select.value) { select.value = ""; select.dispatchEvent(new Event("change")); }
        open();
    });
    search.addEventListener("keydown", function (e) {
        if (e.key === "Escape") { close(); return; }
        if (e.key !== "Enter") return;
        e.preventDefault();
        var first = list.querySelector(".combo-item");
        if (first) first.click();
    });
    if (otherBtn) {
        otherBtn.addEventListener("mousedown", function (e) { e.preventDefault(); });
        otherBtn.addEventListener("click", pickOther);
    }
    if (custom) {
        custom.addEventListener("input", function () {
            if (mode === "text") valueInput.value = custom.value.trim();
        });
    }
    document.addEventListener("click", function (e) {
        if (!root.contains(e.target)) close();
    });

    var initial = mode === "text" ? valueInput.value : select.value;
    var known = items.filter(function (i) { return i.value === initial || lower(i.text) === lower(initial); })[0];
    if (initial && known) {
        search.value = known.text;
        if (mode === "text") valueInput.value = known.text;
        if (mode === "id") select.value = known.value;
    } else if (custom && ((mode === "text" && initial) || (custom.value || "").trim())) {
        other = true;
        custom.hidden = false;
        search.value = "Diğer";
        if (mode === "text") custom.value = initial;
    }
}
