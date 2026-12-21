// Asisteer: küçük arayüz yardımcıları.

// Küçük harf: Türkçeye özgü harf içeren sözcük Türkçe kuralıyla (I → ı), diğerleri dilden bağımsız (I → i).
// "Image Analysis" → "image analysis", "IŞIK" → "ışık". Sunucudaki TextUtil.Lower ile aynı kural.
function asisteerLower(s) {
    return (s || "").replace(/\p{L}+/gu, function (w) {
        return /[çğışöüÇĞİŞÖÜ]/.test(w) ? w.toLocaleLowerCase("tr-TR") : w.toLowerCase();
    });
}
document.addEventListener("DOMContentLoaded", function () {
    // Liste süzme: <input data-filter-list="#id"> yazdıkça hedef listedeki etiketleri süzer.
    document.querySelectorAll("[data-filter-list]").forEach(function (input) {
        var target = document.querySelector(input.getAttribute("data-filter-list"));
        if (!target) return;
        input.addEventListener("input", function () {
            var q = asisteerLower(input.value).trim();
            target.querySelectorAll("[data-filter-item]").forEach(function (item) {
                var text = asisteerLower(item.textContent);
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

    // Çift gönderimi engelle ve varsa yükleniyor göstergesi ekle.
    document.querySelectorAll("form[data-once]").forEach(function (form) {
        form.addEventListener("submit", function (ev) {
            var submitter = ev.submitter;
            // Düğme bu olayda kapanırsa tarayıcı onun adını ve değerini isteğe koymaz.
            // "Evet" gibi seçimler gizli alana yazılır; ad düğmeden alınır.
            if (submitter && submitter.name) {
                var keep = document.createElement("input");
                keep.type = "hidden";
                keep.name = submitter.name;
                keep.value = submitter.value;
                form.appendChild(keep);
                submitter.removeAttribute("name");
            }
            if (submitter && submitter.hasAttribute("data-loading-text")) {
                var label = submitter.getAttribute("data-loading-text") || "İşleniyor...";
                submitter.innerHTML = '<span class="btn-spinner" aria-hidden="true"></span>' + label;
            }
            form.querySelectorAll("button[type=submit]").forEach(function (b) { b.disabled = true; });
        });
    });

    initVerifiedBadge();
    initAccountMenu();
    initThemeToggle();
    initCvDropzone();
    initRoleHeading();
    initPasswordToggles();
    initLiveAuthValidation();
    initCharCounters();
    initConfirmDialogs();
    initAccountPanel();
    initInlineGuards();
    initBell();
    initHeroShowcase();
    initCvReadProgress();
});

if (document.readyState !== "loading") initHeroShowcase();

function initCvReadProgress() {
    // Öğrenci ve akademisyen CV'si için id="cv"; ilan belgesi gibi diğer okuma formları için data-doc-progress.
    var form = document.querySelector("form[data-doc-progress]") || document.getElementById("cv");
    var box = form && form.querySelector("[data-cv-progress]");
    if (!form || !box || form.getAttribute("data-cv-progress-ready") === "1") return;
    form.setAttribute("data-cv-progress-ready", "1");
    var note = box.querySelector("[data-cv-progress-note]");
    var order = ["send", "sent", "work", "fill"];
    var doc = form.getAttribute("data-doc-label") || "CV";
    var notes = {
        send: doc + " gönderiliyor.",
        work: doc + " gönderildi. Bilgiler işleniyor. Her şey yolunda; model yanıtı yazarken bekle, sayfayı kapatma.",
        fill: "Yanıt geldi. Form dolduruluyor."
    };

    function paint(active) {
        var before = true;
        order.forEach(function (name) {
            var li = box.querySelector('[data-cv-step="' + name + '"]');
            if (!li) return;
            li.classList.remove("is-now", "is-done");
            if (name === active) {
                li.classList.add("is-now");
                before = false;
            } else if (before) {
                li.classList.add("is-done");
            }
        });
        if (note) note.textContent = notes[active] || "";
    }

    form.addEventListener("submit", function (ev) {
        var submitter = ev.submitter;
        if (!submitter || submitter.hasAttribute("formaction")) return;
        ev.preventDefault();
        var label = submitter.innerHTML;
        box.hidden = false;
        paint("send");

        function fail(message) {
            box.querySelectorAll("li").forEach(function (li) { li.classList.remove("is-now"); });
            if (note) note.textContent = message;
            form.querySelectorAll("button[type=submit]").forEach(function (b) { b.disabled = false; });
            submitter.innerHTML = label;
        }

        var xhr = new XMLHttpRequest();
        xhr.open("POST", form.action);
        xhr.timeout = 150000;
        xhr.upload.addEventListener("load", function () { paint("work"); });
        xhr.addEventListener("load", function () {
            if (xhr.status < 200 || xhr.status >= 300 || !xhr.responseText) {
                fail(doc + " okunamadı. Tekrar dene.");
                return;
            }
            paint("fill");
            document.open();
            document.write(xhr.responseText);
            document.close();
        });
        xhr.addEventListener("error", function () { fail(doc + " gönderilemedi. Bağlantını kontrol edip tekrar dene."); });
        xhr.addEventListener("timeout", function () { fail("Yanıt gelmedi. Tekrar dene."); });
        xhr.send(new FormData(form));
    }, true);
}

function initHeroShowcase() {
    var deck = document.querySelector("[data-hero-deck]");
    if (!deck || deck.children.length < 2 || deck.getAttribute("data-hero-ready") === "1") return;
    deck.setAttribute("data-hero-ready", "1");
    var cards = Array.prototype.slice.call(deck.children);
    var count = cards.length;
    var index = 0;
    var timer = null;
    var reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    function slot(i, active) {
        var d = (i - active + count) % count;
        if (d === 0) return 0;
        if (d === 1) return 1;
        if (d === count - 1) return -1;
        return 2;
    }

    function park(card) {
        card.classList.add("is-teleport");
        card.setAttribute("data-pos", "2");
        window.requestAnimationFrame(function () {
            window.requestAnimationFrame(function () { card.classList.remove("is-teleport"); });
        });
    }

    function place(active, instant) {
        cards.forEach(function (card, i) {
            var next = String(slot(i, active));
            var prev = card.getAttribute("data-pos");
            card.setAttribute("aria-hidden", next === "0" ? "false" : "true");
            if (instant) {
                card.classList.add("is-teleport");
                card.setAttribute("data-pos", next);
                return;
            }
            if (prev === "-1" && next === "2") {
                card.setAttribute("data-pos", "-2");
                function done(ev) {
                    if (ev.propertyName !== "transform") return;
                    card.removeEventListener("transitionend", done);
                    park(card);
                }
                card.addEventListener("transitionend", done);
                return;
            }
            card.setAttribute("data-pos", next);
        });
        if (instant) {
            window.requestAnimationFrame(function () {
                cards.forEach(function (card) { card.classList.remove("is-teleport"); });
            });
        }
    }

    function fit() {
        var tallest = 0;
        cards.forEach(function (slot) {
            var inner = slot.querySelector(".listing-card") || slot;
            var prev = inner.style.height;
            inner.style.height = "auto";
            var h = inner.offsetHeight;
            inner.style.height = prev;
            if (h > tallest) tallest = h;
        });
        if (tallest > 0) deck.style.height = tallest + "px";
    }

    function go(next) {
        index = (next + count) % count;
        place(index, false);
    }
    function start() {
        if (timer || reduce) return;
        timer = window.setInterval(function () { go(index + 1); }, 4200);
    }
    function stop() {
        window.clearInterval(timer);
        timer = null;
    }

    place(0, true);
    fit();
    window.addEventListener("resize", fit);
    var stage = deck.closest("[data-hero-stage]");
    if (stage && !reduce) {
        stage.addEventListener("mouseenter", stop);
        stage.addEventListener("mouseleave", start);
    }
    document.addEventListener("visibilitychange", function () {
        if (document.hidden) stop();
        else start();
    });
    start();
}

function initPasswordToggles() {
    document.querySelectorAll("[data-pw-toggle]").forEach(function (btn) {
        var wrap = btn.closest(".pw-wrap");
        var input = wrap ? wrap.querySelector("input") : null;
        if (!input) return;
        btn.addEventListener("click", function () {
            var show = input.type === "password";
            input.type = show ? "text" : "password";
            btn.setAttribute("aria-pressed", show ? "true" : "false");
            btn.setAttribute("aria-label", show ? "Şifreyi gizle" : "Şifreyi göster");
        });
    });
}

function initLiveAuthValidation() {
    var form = document.querySelector("[data-register-form]");
    if (!form) return;
    var user = form.querySelector("input[name='Username']");
    var pw = form.querySelector("input[name='Password']");
    var pw2 = form.querySelector("input[name='PasswordAgain']");
    var userHint = form.querySelector("[data-username-check]");
    var pwHint = form.querySelector("[data-pw-check]");
    var pw2Hint = form.querySelector("[data-pw-match]");

    if (user && userHint) {
        user.addEventListener("input", function () {
            var v = user.value.trim();
            if (!v) { userHint.textContent = "Küçük harf, rakam ve alt çizgi. Girişte bunu kullanırsın."; userHint.className = "live-hint"; return; }
            var ok = /^[a-z0-9_]{3,24}$/.test(v);
            userHint.textContent = ok ? "✓ Kullanıcı adı uygun." : "3-24 karakter; yalnızca küçük İngilizce harf, rakam ve _ kullan.";
            userHint.className = "live-hint " + (ok ? "is-ok" : "is-bad");
        });
    }
    function syncPw() {
        if (pw && pwHint) {
            // Kurallar Services/HesapDogrulama/PasswordRules.cs ile aynı; sunucu yine de kendisi denetler.
            var v = pw.value, low = v.toLowerCase();
            var min = +pwHint.dataset.pwMin || 8, max = +pwHint.dataset.pwMax || 72, distinct = +pwHint.dataset.pwDistinct || 4;
            var common = (pwHint.dataset.pwCommon || "").split(",");
            var uname = (user ? user.value : form.dataset.pwUser || "").trim().toLowerCase();
            var mail = form.querySelector("input[name='Email']");
            var local = mail ? mail.value.split("@")[0].trim().toLowerCase() : "";
            var hasLetter = /\p{L}/u.test(v), allLetters = /^\p{L}+$/u.test(v);
            var res = {
                len: v.length >= min && v.length <= max,
                mix: hasLetter && !allLetters,
                plain: new Set(v).size >= distinct && common.indexOf(low) < 0
                    && !(uname.length >= 3 && low.indexOf(uname) >= 0) && !(local.length >= 3 && low.indexOf(local) >= 0)
            };
            pwHint.querySelectorAll("[data-rule]").forEach(function (li) {
                var ok = res[li.dataset.rule];
                li.className = !v ? "" : (ok ? "is-ok" : "is-bad");
            });
        }
        if (pw && pw2 && pw2Hint) {
            var a = pw.value, b = pw2.value;
            if (!b) { pw2Hint.textContent = ""; pw2Hint.className = "live-hint"; }
            else if (a === b) { pw2Hint.textContent = "✓ Şifreler eşleşiyor."; pw2Hint.className = "live-hint is-ok"; }
            else { pw2Hint.textContent = "Şifreler henüz eşleşmiyor."; pw2Hint.className = "live-hint is-bad"; }
        }
    }
    if (pw) pw.addEventListener("input", syncPw);
    if (pw2) pw2.addEventListener("input", syncPw);
    if (user) user.addEventListener("input", syncPw);
    var mailInput = form.querySelector("input[name='Email']");
    if (mailInput) mailInput.addEventListener("input", syncPw);
}

function initCharCounters() {
    document.querySelectorAll("[data-char-counter]").forEach(function (ta) {
        var parts = (ta.getAttribute("data-char-counter") || "0:1000").split(":");
        var min = parseInt(parts[0], 10) || 0;
        var max = parseInt(parts[1], 10) || 1000;
        var out = document.querySelector(ta.getAttribute("data-counter-target"));
        if (!out) return;
        function update() {
            var len = ta.value.trim().length;
            if (min > 0 && len < min) {
                out.textContent = len + " / " + max + " (en az " + min + " karakter)";
                out.className = "char-counter " + (len > 0 ? "is-warn" : "");
            } else {
                out.textContent = "✓ Hazır · " + len + " / " + max;
                out.className = "char-counter is-ok";
            }
        }
        ta.addEventListener("input", update);
        update();
    });
}

function initBell() {
    var root = document.querySelector("[data-bell]");
    if (!root) return;
    var btn = root.querySelector("[data-bell-open]");
    var pop = root.querySelector("[data-bell-pop]");
    function close() { pop.hidden = true; btn.setAttribute("aria-expanded", "false"); }
    btn.addEventListener("click", function (ev) {
        ev.stopPropagation();
        var open = pop.hidden;
        pop.hidden = !open;
        btn.setAttribute("aria-expanded", open ? "true" : "false");
        if (open) { var first = pop.querySelector("button, a"); if (first) first.focus(); }
    });
    document.addEventListener("click", function (ev) { if (!root.contains(ev.target)) close(); });
    document.addEventListener("keydown", function (ev) { if (ev.key === "Escape" && !pop.hidden) { close(); btn.focus(); } });
}

/* Satır içi olay işleyicileri yerine: içerik güvenlik politikası satır içi betiğe izin vermez. */
function initInlineGuards() {
    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (ev) {
            if (!window.confirm(form.getAttribute("data-confirm"))) {
                ev.preventDefault();
                ev.stopImmediatePropagation();
            }
        }, true);
    });
    document.querySelectorAll("[data-require-check]").forEach(function (btn) {
        btn.addEventListener("click", function (ev) {
            var box = document.querySelector(btn.getAttribute("data-require-check"));
            if (box && !box.checked) {
                ev.preventDefault();
                ev.stopImmediatePropagation();
                window.alert(btn.getAttribute("data-require-msg") || "Devam etmek için kutuyu işaretle.");
            }
        }, true);
    });
}

function initAccountPanel() {
    var form = document.getElementById("hesap-degistir");
    document.querySelectorAll("[data-account-change]").forEach(function (a) {
        a.addEventListener("click", function (ev) {
            if (!form) return;
            ev.preventDefault();
            form.hidden = false;
            var first = form.querySelector("input[type='email']");
            if (first) first.focus();
        });
    });
    document.querySelectorAll("[data-account-change-cancel]").forEach(function (a) {
        a.addEventListener("click", function (ev) {
            if (!form) return;
            ev.preventDefault();
            form.hidden = true;
        });
    });
    document.querySelectorAll("[data-autosubmit]").forEach(function (input) {
        input.addEventListener("change", function () {
            if (input.form) input.form.requestSubmit();
        });
    });
}

function initConfirmDialogs() {
    document.querySelectorAll("[data-confirm-open]").forEach(function (btn) {
        var sel = btn.getAttribute("data-confirm-open");
        var dialog = sel ? document.querySelector(sel) : null;
        if (!dialog) return;
        if (dialog.parentElement !== document.body) document.body.appendChild(dialog);
        btn.addEventListener("click", function () {
            if (!dialog.open) dialog.showModal();
        });
        dialog.querySelectorAll("[data-confirm-cancel]").forEach(function (c) {
            c.addEventListener("click", function () { dialog.close(); });
        });
        dialog.addEventListener("click", function (ev) {
            if (ev.target === dialog) dialog.close();
        });
    });
}

function initRoleHeading() {
    var heading = document.querySelector("[data-role-heading]");
    if (!heading) return;
    document.querySelectorAll("input[name='Role']").forEach(function (radio) {
        radio.addEventListener("change", function () {
            if (!radio.checked) return;
            heading.textContent = radio.value === "Mentor" ? "Akademisyen olarak kayıt" : "Öğrenci olarak kayıt";
        });
    });
}

function initThemeToggle() {
    var buttons = document.querySelectorAll("[data-theme-toggle]");
    if (!buttons.length) return;
    function sync() {
        var current = document.documentElement.getAttribute("data-theme") === "dark" ? "dark" : "light";
        buttons.forEach(function (btn) {
            btn.setAttribute("aria-pressed", current === "dark" ? "true" : "false");
            btn.setAttribute("title", current === "dark" ? "Açık temaya geç" : "Koyu temaya geç");
        });
    }
    sync();
    buttons.forEach(function (btn) {
        btn.addEventListener("click", function () {
            var next = document.documentElement.getAttribute("data-theme") === "dark" ? "light" : "dark";
            document.documentElement.setAttribute("data-theme", next);
            try { localStorage.setItem("asisteer.theme", next); } catch (e) { /* yok say */ }
            sync();
        });
    });
}

function initCvDropzone() {
    document.querySelectorAll("[data-cv-dropzone]").forEach(function (zone) {
        var input = zone.querySelector("input[type='file']");
        var pill = zone.querySelector("[data-cv-file-pill]");
        if (!input || !pill) return;

        function showFile(file) {
            if (!file) { pill.hidden = true; pill.textContent = ""; return; }
            var kb = Math.max(1, Math.round(file.size / 1024));
            var sizeLabel = kb >= 1024 ? (kb / 1024).toFixed(1) + " MB" : kb + " KB";
            pill.textContent = file.name + " (" + sizeLabel + ")";
            pill.hidden = false;
        }

        input.addEventListener("change", function () {
            showFile(input.files && input.files[0]);
        });

        ["dragenter", "dragover"].forEach(function (evName) {
            zone.addEventListener(evName, function (ev) {
                ev.preventDefault();
                zone.classList.add("is-dragover");
            });
        });
        ["dragleave", "drop"].forEach(function (evName) {
            zone.addEventListener(evName, function (ev) {
                ev.preventDefault();
                zone.classList.remove("is-dragover");
            });
        });
        zone.addEventListener("drop", function (ev) {
            var files = ev.dataTransfer && ev.dataTransfer.files;
            if (!files || !files.length) return;
            try {
                var dt = new DataTransfer();
                dt.items.add(files[0]);
                input.files = dt.files;
            } catch (e) { /* eski tarayıcı */ }
            showFile(files[0]);
        });
    });
}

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

    var logout = document.getElementById("cikis-dialog");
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
    var catalogEl = root.querySelector("[data-skill-catalog]") || document.querySelector("[data-skill-catalog]");
    var valueInput = root.querySelector("[data-skill-value]");
    var deptSelect = document.querySelector(root.getAttribute("data-dept-select"));
    if (!catalogEl || !valueInput) return;

    var data = JSON.parse(catalogEl.textContent);
    var max = parseInt(root.getAttribute("data-max"), 10) || 20;
    // Akademisyenin çalışma alanları gibi başka listeler için sözcük: "beceri" yerine "alan".
    var noun = root.getAttribute("data-skill-noun") || "beceri";
    var lower = function (s) { return asisteerLower(s).trim(); };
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
            warn = "En fazla " + max + " " + noun + " seçebilirsin.";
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
                : "Henüz " + noun + " seçmedin.";
            box.appendChild(empty);
        }
        selected.forEach(function (s) {
            var b = document.createElement("button");
            b.type = "button";
            b.className = "skill-chip on removable";
            b.textContent = s;
            b.title = "Kaldır";
            b.setAttribute("aria-label", s + " " + noun + " etiketini kaldır");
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
    var lower = function (s) { return asisteerLower(s).trim(); };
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

// Akademisyen profilinde eğitim ve deneyim satırları: ekle, kaldır, "halen" işaretliyken bitiş alanlarını kapat.
document.addEventListener("DOMContentLoaded", function () {
    var seq = 1000;
    function syncNow(row) {
        var now = row.querySelector("[data-career-now]");
        if (!now) return;
        row.querySelectorAll("[data-career-end]").forEach(function (el) {
            var fields = el.matches("input, select") ? [el] : Array.prototype.slice.call(el.querySelectorAll("input, select"));
            fields.forEach(function (f) {
                f.disabled = now.checked;
                if (now.checked) f.value = "";
            });
        });
    }
    document.querySelectorAll("[data-career]").forEach(function (block) {
        var list = block.querySelector("[data-career-list]");
        var tpl = block.querySelector("template[data-career-template]");
        var add = block.querySelector("[data-career-add]");
        if (!list || !tpl || !add) return;
        list.querySelectorAll("[data-career-row]").forEach(syncNow);
        add.addEventListener("click", function () {
            var key = String(seq++);
            var holder = document.createElement("div");
            holder.innerHTML = tpl.innerHTML.replace(/__i__/g, key);
            var row = holder.firstElementChild;
            list.appendChild(row);
            syncNow(row);
            var first = row.querySelector("input:not([type=hidden]), select");
            if (first) first.focus();
        });
        block.addEventListener("click", function (e) {
            var btn = e.target.closest("[data-career-remove]");
            if (!btn) return;
            var row = btn.closest("[data-career-row]");
            if (row) row.remove();
        });
        block.addEventListener("change", function (e) {
            if (!e.target.matches("[data-career-now]")) return;
            var row = e.target.closest("[data-career-row]");
            if (row) syncNow(row);
        });
    });
});

/* Profil düzenleme: Eğitim, Deneyim, Projeler… başlıkları tıklanınca açılıp kapanır (kapalı başlar).
   Hata olan ya da tarayıcının doğrulamasına takılan bölüm kendiliğinden açılır. */
document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("[data-career-fold] [data-career], #egitim-deneyim [data-career]").forEach(function (block, n) {
        var h = block.querySelector(":scope > h3");
        if (!h) return;
        var body = document.createElement("div");
        body.className = "career-fold-body";
        body.id = "career-fold-" + n;
        while (h.nextSibling) body.appendChild(h.nextSibling);
        block.appendChild(body);
        var rows = body.querySelectorAll("[data-career-list] > [data-career-row]").length;
        var btn = document.createElement("button");
        btn.type = "button";
        btn.className = "career-fold-toggle";
        btn.setAttribute("aria-controls", body.id);
        btn.innerHTML = '<span class="career-fold-arrow" aria-hidden="true">▸</span><span></span>' +
            (rows ? '<span class="career-fold-count">' + rows + '</span>' : "");
        btn.children[1].textContent = h.textContent.trim();
        h.textContent = "";
        h.appendChild(btn);
        h.classList.add("career-fold-head");
        function set(open) {
            block.classList.toggle("is-open", open);
            btn.setAttribute("aria-expanded", open ? "true" : "false");
            body.hidden = !open;
        }
        var hasError = body.querySelector(".input-validation-error, .field-validation-error:not(:empty)");
        set(!!hasError);
        btn.addEventListener("click", function () { set(body.hidden); });
        body.addEventListener("invalid", function () { set(true); }, true);
    });
});
