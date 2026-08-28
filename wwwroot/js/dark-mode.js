/* ═══════════════════════════════════════════════════════════
   Workout Calendar – Dark Mode Toggle
   Uses Bootstrap 5.3 data-bs-theme attribute.
   Persists preference in localStorage.
   ═══════════════════════════════════════════════════════════ */
(function () {
    "use strict";

    const STORAGE_KEY = "wc-theme";
    const html = document.documentElement;

    // ── Apply saved theme on load ──
    const saved = localStorage.getItem(STORAGE_KEY);
    if (saved === "dark" || saved === "light") {
        html.setAttribute("data-bs-theme", saved);
    } else if (window.matchMedia("(prefers-color-scheme: dark)").matches) {
        html.setAttribute("data-bs-theme", "dark");
    }

    // ── Toggle button handler ──
    function initToggle() {
        const btn = document.getElementById("themeToggle");
        if (!btn) return;

        // Set initial icon
        updateIcon(btn);

        btn.addEventListener("click", function () {
            const current = html.getAttribute("data-bs-theme") || "light";
            const next = current === "dark" ? "light" : "dark";
            html.setAttribute("data-bs-theme", next);
            localStorage.setItem(STORAGE_KEY, next);
            updateIcon(btn);
        });
    }

    function updateIcon(btn) {
        const isDark = html.getAttribute("data-bs-theme") === "dark";
        btn.innerHTML = isDark ? "☀️" : "🌙";
        btn.setAttribute("aria-label", isDark ? "Switch to light mode" : "Switch to dark mode");
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initToggle);
    } else {
        initToggle();
    }
})();
