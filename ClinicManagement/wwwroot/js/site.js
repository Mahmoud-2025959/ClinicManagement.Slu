(function () {
    'use strict';

    /* ─────────────────────────────────────
       SIDEBAR COLLAPSE
       ───────────────────────────────────── */
    const sidebar = document.getElementById('sidebar');
    const collapseToggle = document.getElementById('sidebarCollapseBtn');
    const mainWrapper = document.querySelector('.main-wrapper');
    const topbar = document.querySelector('.topbar');

    if (collapseToggle && sidebar) {
        // Restore saved state
        const saved = localStorage.getItem('sidebarCollapsed');
        if (saved === 'true') {
            sidebar.classList.add('collapsed');
        }

        collapseToggle.addEventListener('click', function () {
            sidebar.classList.toggle('collapsed');
            localStorage.setItem('sidebarCollapsed', sidebar.classList.contains('collapsed'));
        });
    }

    /* ─────────────────────────────────────
       MOBILE SIDEBAR TOGGLE
       ───────────────────────────────────── */
    const hamburgerBtn = document.getElementById('hamburgerBtn');
    const overlay = document.getElementById('sidebarOverlay');

    if (hamburgerBtn && sidebar && overlay) {
        hamburgerBtn.addEventListener('click', function () {
            sidebar.classList.toggle('mobile-open');
            overlay.classList.toggle('active');
        });
        overlay.addEventListener('click', function () {
            sidebar.classList.remove('mobile-open');
            overlay.classList.remove('active');
        });
    }

    /* ─────────────────────────────────────
       SEARCH BAR
       ───────────────────────────────────── */
    const searchBar = document.getElementById('globalSearch');
    const searchInput = searchBar ? searchBar.querySelector('input') : null;

    if (searchBar && searchInput) {
        searchBar.addEventListener('click', function (e) {
            if (e.target === searchBar || e.target === searchBar.querySelector('i')) {
                searchBar.classList.add('open');
                searchInput.focus();
            }
        });

        searchInput.addEventListener('blur', function () {
            if (!this.value) {
                searchBar.classList.remove('open');
            }
        });

        document.addEventListener('keydown', function (e) {
            if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
                e.preventDefault();
                searchBar.classList.add('open');
                searchInput.focus();
            }
            if (e.key === 'Escape' && searchInput === document.activeElement) {
                searchInput.blur();
                searchBar.classList.remove('open');
            }
        });
    }

    /* ─────────────────────────────────────
       SUB-MENU ACCORDION
       ───────────────────────────────────── */
    document.querySelectorAll('.has-sub > a').forEach(function (link) {
        link.addEventListener('click', function (e) {
            e.preventDefault();
            const parent = link.parentElement;
            parent.classList.toggle('open');
        });
    });

    /* ─────────────────────────────────────
       AUTO-DISMISS ALERTS
       ───────────────────────────────────── */
    setTimeout(function () {
        document.querySelectorAll('.alert').forEach(function (el) {
            const bsAlert = bootstrap.Alert.getOrCreateInstance(el);
            bsAlert.close();
        });
    }, 5000);

    /* ─────────────────────────────────────
       BOOTSTRAP TOOLTIPS
       ───────────────────────────────────── */
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
        new bootstrap.Tooltip(el);
    });

    /* ─────────────────────────────────────
       SCROLL TO TOP
       ───────────────────────────────────── */
    const scrollBtn = document.getElementById('scrollTopBtn');

    if (scrollBtn) {
        window.addEventListener('scroll', function () {
            if (window.scrollY > 300) {
                scrollBtn.classList.add('visible');
            } else {
                scrollBtn.classList.remove('visible');
            }
        });

        scrollBtn.addEventListener('click', function () {
            window.scrollTo({ top: 0, behavior: 'smooth' });
        });
    }

    /* ─────────────────────────────────────
       PAGE LOADER
       ───────────────────────────────────── */
    const loader = document.getElementById('pageLoader');
    if (loader) {
        window.addEventListener('load', function () {
            setTimeout(function () {
                loader.classList.add('hidden');
            }, 300);
        });
    }

})();
