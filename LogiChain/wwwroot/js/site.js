// LogiChain UI helpers
(function () {
    "use strict";

    // Mobile sidebar
    document.addEventListener("click", function (e) {
        if (e.target.closest("[data-sidebar-toggle]")) {
            document.body.classList.toggle("sidebar-open");
        } else if (e.target.closest("[data-sidebar-close]")) {
            document.body.classList.remove("sidebar-open");
        }

        // Dismiss flash message
        var dismiss = e.target.closest("[data-dismiss-flash]");
        if (dismiss) dismiss.closest(".flash").remove();

        // Clickable table rows (ignore clicks on buttons/links/forms inside the row)
        var row = e.target.closest("tr[data-href]");
        if (row && !e.target.closest("a, button, form, input, select")) {
            window.location.href = row.dataset.href;
        }
    });

    // Confirmation for destructive forms: <form data-confirm="...">
    document.addEventListener("submit", function (e) {
        var form = e.target;
        var message = form.getAttribute("data-confirm");
        if (message && !window.confirm(message)) {
            e.preventDefault();
            return;
        }
        // Prevent double submits
        var btn = form.querySelector("button[type=submit]");
        if (btn && !e.defaultPrevented && form.checkValidity && form.checkValidity()) {
            if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) return;
            setTimeout(function () { btn.disabled = true; }, 0);
        }
    });

    // Auto-hide success flashes
    setTimeout(function () {
        document.querySelectorAll(".flash-success").forEach(function (el) {
            el.style.transition = "opacity .4s";
            el.style.opacity = "0";
            setTimeout(function () { el.remove(); }, 400);
        });
    }, 5000);

    // Filter warehouse options by the selected company: <select data-company-source="#CompanyId">
    document.querySelectorAll("select[data-company-source]").forEach(function (select) {
        var source = document.querySelector(select.dataset.companySource);
        if (!source) return;
        var apply = function () {
            var companyId = source.value;
            Array.prototype.forEach.call(select.options, function (opt) {
                if (!opt.dataset.company) return;
                var match = opt.dataset.company === companyId;
                opt.hidden = !match;
                opt.disabled = !match;
                if (!match && opt.selected) select.value = "";
            });
        };
        source.addEventListener("change", apply);
        apply();
    });
})();
