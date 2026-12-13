// AppStarter learning guide: menu (like the Metronic documentation), one topic at a time, breadcrumb, search,
// previous/next, code blocks, language switch.
// Works from the running app (/guide/index.html) and straight from the disk (file://).
(function () {
    var lang = document.documentElement.lang === "en" ? "en" : "ar";
    var isFile = location.protocol === "file:";

    // Menu section titles (data-part on each <section>).
    var PARTS = {
        "0": { ar: "البداية", en: "Getting started" },
        "1": { ar: "الجزء 1: الهيكل وكرد البنر", en: "Part 1: Structure and CRUD" },
        "2": { ar: "الجزء 2: المستخدمين والصلاحيات", en: "Part 2: Users and permissions" },
        "3": { ar: "الجزء 3: الترجمة وباقي الشاشات", en: "Part 3: Languages and screens" },
        "4": { ar: "الجزء 4: الـ API والاختبارات", en: "Part 4: API and tests" },
        "9": { ar: "مراجع", en: "Reference" }
    };
    // Collapsible menu items (data-group on each <section>).
    var GROUPS = {
        crud: { ar: "كرد البنر من الصفر", en: "Banner CRUD from zero" },
        flow: { ar: "كيف تشتغل الشاشة", en: "How a screen works" },
        users: { ar: "المستخدمين والصلاحيات", en: "Users and permissions" },
        screens: { ar: "باقي الشاشات", en: "Other screens" },
        api: { ar: "الـ API", en: "The API" },
        tests: { ar: "الاختبارات", en: "Tests" }
    };
    var TEXT = {
        previous: { ar: "السابق", en: "Previous" },
        next: { ar: "التالي", en: "Next" },
        copy: { ar: "نسخ", en: "copy" },
        copied: { ar: "تم النسخ", en: "copied" },
        task: { ar: "تكليف", en: "Task" },
        search: { ar: "ابحث بالدليل...", en: "Search the guide..." },
        noResults: { ar: "ما في نتائج", en: "No results" }
    };
    function t(o) { return o[lang]; }

    // The arrow of the previous / next buttons (defined first: the buttons are built right below).
    var CHEVRON = '<svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none">' +
        '<path d="M9 5l7 7-7 7" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>';

    var topics = Array.prototype.slice.call(document.querySelectorAll("section.guide-topic"));
    function titleOf(section) { return section.getAttribute("data-title-" + lang) || section.id; }
    function partOf(section) { return section.getAttribute("data-part") || "0"; }
    function groupOf(section) { return section.getAttribute("data-group"); }

    // ---------------------------------------------------------------- menu
    var menu = document.getElementById("guide-menu");
    var lastPart = null;
    var currentAccordion = null, currentGroup = null;

    topics.forEach(function (section) {
        var part = partOf(section);
        if (part !== lastPart) {
            if (lastPart !== null) {
                var gap = document.createElement("div");
                gap.className = "menu-item";
                gap.innerHTML = '<div class="h-20px"></div>';
                menu.appendChild(gap);
            }
            var head = document.createElement("div");
            head.className = "menu-item";
            head.innerHTML = '<h4 class="menu-content text-muted mb-0 fs-7 text-uppercase"></h4>';
            head.querySelector("h4").textContent = PARTS[part] ? t(PARTS[part]) : part;
            menu.appendChild(head);
            lastPart = part;
            currentGroup = null;
        }

        var group = groupOf(section);
        var parent = menu;
        if (group) {
            if (group !== currentGroup) {
                currentAccordion = document.createElement("div");
                currentAccordion.className = "menu-item menu-accordion";
                currentAccordion.setAttribute("data-kt-menu-trigger", "click");
                currentAccordion.setAttribute("data-group", group);
                currentAccordion.innerHTML =
                    '<span class="menu-link py-2"><span class="menu-title"></span><span class="menu-arrow"></span></span>' +
                    '<div class="menu-sub menu-sub-accordion"></div>';
                currentAccordion.querySelector(".menu-title").textContent = GROUPS[group] ? t(GROUPS[group]) : group;
                menu.appendChild(currentAccordion);
                currentGroup = group;
            }
            parent = currentAccordion.querySelector(".menu-sub");
        } else {
            currentGroup = null;
        }

        var item = document.createElement("div");
        item.className = "menu-item";
        var a = document.createElement("a");
        a.className = "menu-link py-2";
        a.href = "#" + section.id;
        if (group) a.innerHTML = '<span class="menu-bullet"><span class="bullet bullet-dot"></span></span>';
        var title = document.createElement("span");
        title.className = "menu-title";
        title.textContent = titleOf(section);
        if (section.hasAttribute("data-task")) {
            var badge = document.createElement("span");
            badge.className = "badge badge-light-warning fw-bold fs-9 px-2 ms-2";
            badge.textContent = t(TEXT.task);
            title.appendChild(badge);
        }
        a.appendChild(title);
        item.appendChild(a);
        parent.appendChild(item);
    });

    // ---------------------------------------------------------------- previous / next
    topics.forEach(function (section, i) {
        var pager = document.createElement("div");
        pager.className = "guide-pager";
        if (i > 0) pager.appendChild(pagerLink(topics[i - 1], t(TEXT.previous), "prev"));
        if (i < topics.length - 1) pager.appendChild(pagerLink(topics[i + 1], t(TEXT.next), "next"));
        section.appendChild(pager);
    });
    function pagerLink(target, label, cls) {
        var a = document.createElement("a");
        a.className = "guide-pager-link " + cls;
        a.href = "#" + target.id;

        var icon = document.createElement("span");
        icon.className = "guide-pager-icon";
        icon.innerHTML = CHEVRON;

        var text = document.createElement("span");
        text.className = "guide-pager-text";
        var small = document.createElement("small");
        small.textContent = label;
        var title = document.createElement("span");
        title.className = "guide-pager-title";
        title.textContent = titleOf(target);
        text.appendChild(small);
        text.appendChild(title);

        // The arrow sits on the outer side: "previous" at the start, "next" at the end (follows the reading direction).
        if (cls === "prev") { a.appendChild(icon); a.appendChild(text); }
        else { a.appendChild(text); a.appendChild(icon); }
        return a;
    }

    // ---------------------------------------------------------------- routing + breadcrumb
    var breadcrumb = document.getElementById("guide-breadcrumb");
    function crumb(text, cls) {
        var li = document.createElement("li");
        li.className = "breadcrumb-item " + cls;
        li.textContent = text;
        return li;
    }
    function separator() {
        var li = document.createElement("li");
        li.className = "breadcrumb-item";
        li.innerHTML = '<span class="bullet w-5px h-2px"></span>';
        return li;
    }
    function show(id) {
        var section = document.getElementById(id);
        if (!section || topics.indexOf(section) < 0) section = topics[0];

        topics.forEach(function (s) { s.classList.toggle("active", s === section); });
        Array.prototype.forEach.call(menu.querySelectorAll("a.menu-link"), function (a) {
            a.classList.toggle("active", a.getAttribute("href") === "#" + section.id);
        });
        // Open the collapsible item that holds the current page.
        Array.prototype.forEach.call(menu.querySelectorAll(".menu-accordion"), function (acc) {
            var holds = acc.getAttribute("data-group") === groupOf(section);
            acc.classList.toggle("show", holds);
            acc.classList.toggle("here", holds);
        });

        breadcrumb.innerHTML = "";
        var part = PARTS[partOf(section)];
        if (part) { breadcrumb.appendChild(crumb(t(part), "text-gray-600")); breadcrumb.appendChild(separator()); }
        var group = groupOf(section);
        if (group && GROUPS[group]) { breadcrumb.appendChild(crumb(t(GROUPS[group]), "text-gray-600")); breadcrumb.appendChild(separator()); }
        breadcrumb.appendChild(crumb(titleOf(section), "text-dark"));

        document.title = titleOf(section) + " | AppStarter";
        toTop();
        closeDrawer();
    }
    // The browser jumps to the element whose id is in the address (#step-entity): every page starts at the top instead.
    function toTop() {
        window.scrollTo(0, 0);
        setTimeout(function () { window.scrollTo(0, 0); }, 0);
    }
    if ("scrollRestoration" in history) history.scrollRestoration = "manual";
    window.addEventListener("load", toTop);
    function closeDrawer() {
        // On a phone the menu is a drawer: close it after choosing a page.
        try {
            var aside = document.getElementById("kt_docs_aside");
            if (window.KTDrawer && KTDrawer.getInstance && aside) {
                var drawer = KTDrawer.getInstance(aside);
                if (drawer && drawer.isShown && drawer.isShown()) drawer.hide();
            }
        } catch (e) { /* the drawer is not ready yet */ }
    }
    window.addEventListener("hashchange", function () { show(location.hash.slice(1)); });
    show(location.hash.slice(1));

    // ---------------------------------------------------------------- search (titles and page text)
    var input = document.getElementById("guide-search-input");
    var results = document.getElementById("guide-search-results");
    if (input && results) {
        input.placeholder = t(TEXT.search);
        var index = topics.map(function (section) {
            var text = Array.prototype.map.call(section.querySelectorAll('[data-lang="' + lang + '"]'), function (el) { return el.textContent; }).join(" ");
            return { section: section, title: titleOf(section), haystack: (titleOf(section) + " " + text).toLowerCase() };
        });
        input.addEventListener("input", function () {
            var q = input.value.trim().toLowerCase();
            results.innerHTML = "";
            if (q.length < 2) { results.classList.remove("show"); return; }
            var found = index.filter(function (e) { return e.haystack.indexOf(q) >= 0; })
                .sort(function (x, y) { return (y.title.toLowerCase().indexOf(q) >= 0) - (x.title.toLowerCase().indexOf(q) >= 0); })
                .slice(0, 8);
            if (!found.length) {
                var none = document.createElement("div");
                none.className = "text-muted fs-7 py-2";
                none.textContent = t(TEXT.noResults);
                results.appendChild(none);
            }
            found.forEach(function (e) {
                var a = document.createElement("a");
                a.href = "#" + e.section.id;
                a.className = "d-flex flex-column text-dark text-hover-primary py-2";
                var title = document.createElement("span");
                title.className = "fw-bolder fs-6";
                title.textContent = e.title;
                var where = document.createElement("span");
                where.className = "fw-bold fs-7 text-muted";
                where.textContent = PARTS[partOf(e.section)] ? t(PARTS[partOf(e.section)]) : "";
                a.appendChild(title);
                a.appendChild(where);
                a.addEventListener("click", function () { results.classList.remove("show"); input.value = ""; });
                results.appendChild(a);
            });
            results.classList.add("show");
        });
        document.addEventListener("click", function (e) {
            if (!document.getElementById("guide-search").contains(e.target)) results.classList.remove("show");
        });
    }

    // ---------------------------------------------------------------- code blocks
    // <textarea class="code" data-code="csharp"> keeps the code as plain text (no HTML escaping needed in the page).
    var LABELS = { csharp: "C#", markup: "Razor / HTML", javascript: "JavaScript", powershell: "Terminal", json: "JSON", http: "HTTP" };
    // The Metronic Prism bundle has no C# or PowerShell: a small C# grammar on top of "clike", and "bash" for the terminal.
    var HIGHLIGHT_AS = { powershell: "bash", http: "plain" };
    if (window.Prism && Prism.languages.clike && !Prism.languages.csharp) {
        Prism.languages.csharp = Prism.languages.extend("clike", {
            keyword: /\b(?:abstract|async|await|base|bool|catch|class|const|decimal|else|false|foreach|get|if|in|init|int|interface|internal|namespace|new|null|object|override|private|protected|public|readonly|record|return|sealed|set|static|string|this|throw|true|try|typeof|nameof|using|var|virtual|void|where)\b/,
            "class-name": /\b[A-Z][A-Za-z0-9_]*(?=\s*[<\s(.]|\b)/
        });
    }
    Array.prototype.forEach.call(document.querySelectorAll("textarea.code"), function (area) {
        var lines = area.value.replace(/^\n+/, "").replace(/\s+$/, "").split("\n");
        var indent = lines.filter(function (l) { return l.trim(); })
            .reduce(function (min, l) { return Math.min(min, l.match(/^ */)[0].length); }, 99);
        var text = lines.map(function (l) { return l.slice(indent); }).join("\n");
        var language = area.getAttribute("data-code") || "csharp";
        var highlightAs = HIGHLIGHT_AS[language] || language;

        var wrap = document.createElement("div");
        wrap.className = "guide-code";
        var head = document.createElement("div");
        head.className = "guide-code-head";
        var label = document.createElement("span");
        label.textContent = area.getAttribute("data-label") || LABELS[language] || language;
        var button = document.createElement("button");
        button.type = "button";
        button.className = "guide-copy";
        button.textContent = t(TEXT.copy);
        button.addEventListener("click", function () {
            copyText(text, function () {
                button.textContent = t(TEXT.copied);
                setTimeout(function () { button.textContent = t(TEXT.copy); }, 1500);
            });
        });
        head.appendChild(label);
        head.appendChild(button);

        var pre = document.createElement("pre");
        pre.className = "language-" + highlightAs;
        var code = document.createElement("code");
        code.className = "language-" + highlightAs;
        code.textContent = text;
        pre.appendChild(code);

        wrap.appendChild(head);
        wrap.appendChild(pre);
        area.parentNode.replaceChild(wrap, area);
    });
    if (window.Prism && Prism.highlightAll) Prism.highlightAll();

    function copyText(text, done) {
        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text).then(done, function () { fallback(); });
        } else {
            fallback();
        }
        function fallback() {
            var helper = document.createElement("textarea");
            helper.value = text;
            helper.style.position = "fixed";
            helper.style.opacity = "0";
            document.body.appendChild(helper);
            helper.select();
            try { document.execCommand("copy"); done(); } catch (e) { /* nothing more we can do */ }
            document.body.removeChild(helper);
        }
    }

    // ---------------------------------------------------------------- links to the running app
    // From the app: a normal link. From the disk: the app's default address (AppStarter.Web, profile "http").
    Array.prototype.forEach.call(document.querySelectorAll("a[data-app]"), function (a) {
        a.href = (isFile ? "http://localhost:5100" : "") + a.getAttribute("data-app");
        a.target = "_blank";
        a.rel = "noopener";
    });

    // ---------------------------------------------------------------- language switch
    var switcher = document.getElementById("guide-lang");
    if (switcher) {
        switcher.addEventListener("click", function () {
            var next = lang === "ar" ? "en" : "ar";
            try { localStorage.setItem("guide-lang", next); } catch (e) { /* private window: the URL still carries it */ }
            location.href = location.href.split("#")[0].split("?")[0] + "?lang=" + next + location.hash;
        });
    }
})();
