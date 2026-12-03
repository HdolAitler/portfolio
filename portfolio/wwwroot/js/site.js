// =====================================================================
// site.js · small helpers used on every page
//  1. The hamburger menu on phones.
//  2. Sections fade in when they scroll into view.
//  3. The menu link of the section you are looking at is highlighted.
// =====================================================================
(function () {
    // 1. Hamburger menu: open and close it, and close it after a link is clicked.
    const toggle = document.querySelector(".nav-toggle");
    if (toggle) {
        toggle.addEventListener("click", () => {
            const open = document.body.classList.toggle("nav-open");
            toggle.setAttribute("aria-expanded", open ? "true" : "false");
        });
        document.querySelectorAll(".nav a").forEach((link) =>
            link.addEventListener("click", () => document.body.classList.remove("nav-open")));
    }

    // 2. Fade-in: every element with class "reveal" gets "is-visible" when it appears.
    const reveals = document.querySelectorAll(".reveal");
    if ("IntersectionObserver" in window) {
        const revealObserver = new IntersectionObserver((entries) => {
            entries.forEach((entry) => {
                if (entry.isIntersecting) {
                    entry.target.classList.add("is-visible");
                    revealObserver.unobserve(entry.target);     // only once
                }
            });
        }, { threshold: 0.12 });
        reveals.forEach((el) => revealObserver.observe(el));
    } else {
        reveals.forEach((el) => el.classList.add("is-visible"));
    }

    // 3. Highlight the menu link of the section in the middle of the screen.
    //    It also tells the companion (if she is on the page) which section is showing.
    const sections = document.querySelectorAll("section[id]");
    if (sections.length && "IntersectionObserver" in window) {
        const sectionObserver = new IntersectionObserver((entries) => {
            entries.forEach((entry) => {
                if (!entry.isIntersecting) return;
                const id = entry.target.id;
                document.querySelectorAll(".nav a[data-section]").forEach((a) =>
                    a.classList.toggle("is-active", a.dataset.section === id));
                document.dispatchEvent(new CustomEvent("section:change", { detail: id }));
            });
        }, { rootMargin: "-45% 0px -50% 0px" });     // "in the middle of the screen"
        sections.forEach((s) => sectionObserver.observe(s));
    }

    // 4. Screenshots: show a bigger copy on this page instead of opening another tab.
    const lightbox = document.getElementById("lightbox");
    if (lightbox && typeof lightbox.showModal === "function") {
        const bigImage = lightbox.querySelector("img");
        document.querySelectorAll("a[data-lightbox]").forEach((link) => {
            link.addEventListener("click", (e) => {
                e.preventDefault();                          // do not leave the page
                const small = link.querySelector("img");
                bigImage.src = link.href;
                bigImage.alt = small ? small.alt : "";
                lightbox.showModal();
            });
        });
        // Close with the ✕ button, or by clicking the dark area around the picture.
        // (The Esc key closes a <dialog> by itself.)
        lightbox.querySelector(".lightbox-close").addEventListener("click", () => lightbox.close());
        lightbox.addEventListener("click", (e) => { if (e.target === lightbox) lightbox.close(); });
    }
})();
