// =====================================================================
// companion.js · makes Viola react to what the visitor does
// ---------------------------------------------------------------------
//  - Clicking a menu link        → she changes pose right away.
//  - Scrolling to a section      → she changes pose for that section.
//  - Opening another page        → a pose for that page (body data-page).
//  - A form with errors          → the "alert" pose.
//  - A green "saved" message     → the "cheer" pose.
//  - Moving the mouse            → her head turns a little toward it.
//  - Clicking her                → a random reaction.
//  - Always                      → she floats, blinks and her visor scans (CSS).
// =====================================================================
(function () {
    const companion = document.getElementById("companion");
    if (!companion) return;
    const textBox = document.getElementById("companion-text");
    const NAME = "Viola";

    // ---- What she does for each section or page: the pose and what she says. ----
    const reactions = {
        home:      { pose: "wave",    say: `Hi! I'm ${NAME}, your guide. Click the menu and I'll show you around.` },
        about:     { pose: "present", say: "Meet the developer: an IT student who likes databases, web systems and networks." },
        skills:    { pose: "think",   say: "Scanning the skill tree... C#, SQL, Python and Cisco. Nice stack!" },
        education: { pose: "study",   say: "Education records loaded. Learning never stops here." },
        courses:   { pose: "scan",    say: "These courses come straight from the PostgreSQL database. Click one to open it." },
        projects:  { pose: "present", say: "Project files! Open one to see its images and its video." },
        contact:   { pose: "call",    say: "Want to say hello? Send a message and I'll deliver it." },
        course:    { pose: "scan",    say: "Course file opened. Its projects are listed below." },
        project:   { pose: "present", say: "Here it is: the details, the screenshots and the demo video." },
        search:    { pose: "scan",    say: "Searching the project database..." },
        login:     { pose: "study",   say: "Editor area. Password, please: only the editor gets past me." },
        editor:    { pose: "study",   say: "Editor mode. The database checks everything you save." },
        notfound:  { pose: "scan",    say: "404. I scanned everywhere, but that page does not exist." },
        error:     { pose: "alert",   say: "Something unexpected happened. Don't worry, your data is safe." },
        alert:     { pose: "alert",   say: "Hold on! Read the red messages in the form and try again." },
        saved:     { pose: "cheer",   say: "Saved! The database said yes." },
        page:      { pose: "idle",    say: "Systems online." }
    };

    // Lines she says when you click on her.
    const clickLines = [
        { pose: "cheer", say: "Hey, that tickles!" },
        { pose: "wave",  say: "Still here, still glowing." },
        { pose: "think", say: "Did you know? Every image here is saved as a URL, never as a file." },
        { pose: "scan",  say: "Fun fact: a project and its images are saved in ONE transaction." },
        { pose: "study", say: "COMMIT or ROLLBACK. Nothing in between." }
    ];

    let typingTimer = null;
    let hideTimer = null;
    let currentKey = "";
    const isPhone = () => window.matchMedia("(max-width: 900px)").matches;

    // ---- Type the text letter by letter into the bubble. ----
    function say(text) {
        clearInterval(typingTimer);
        // On a phone the bubble covers the page, so it hides itself after 7 seconds.
        clearTimeout(hideTimer);
        companion.classList.remove("bubble-hidden");
        if (isPhone()) hideTimer = setTimeout(() => companion.classList.add("bubble-hidden"), 7000);
        textBox.textContent = "";
        let i = 0;
        typingTimer = setInterval(() => {
            textBox.textContent = text.slice(0, ++i);
            if (i >= text.length) clearInterval(typingTimer);
        }, 22);
    }

    // ---- Change the pose, with a short glitch flash. ----
    function setPose(pose) {
        if (companion.dataset.pose === pose) return;
        companion.classList.add("switching");
        companion.dataset.pose = pose;
        setTimeout(() => companion.classList.remove("switching"), 360);
    }

    // ---- React to a section or page name, like "skills" or "project". ----
    function react(key) {
        const reaction = reactions[key];
        if (!reaction || key === currentKey) return;
        currentKey = key;
        setPose(reaction.pose);
        say(reaction.say);
    }

    // 1. Menu links (and buttons such as "View my projects"): react immediately when clicked.
    document.querySelectorAll("a[data-section]").forEach((link) => {
        link.addEventListener("click", () => react(link.dataset.section));
    });

    // 2. Scrolling: site.js sends "section:change" when another section is in the middle.
    document.addEventListener("section:change", (e) => react(e.detail));

    // 3. Clicking on her: a random reaction. On a phone it also hides/shows the bubble.
    companion.addEventListener("click", () => {
        if (isPhone() && !companion.classList.contains("bubble-hidden")) {
            companion.classList.add("bubble-hidden");     // first tap on a phone: hide the bubble
            return;
        }
        const line = clickLines[Math.floor(Math.random() * clickLines.length)];
        currentKey = "";
        setPose(line.pose);
        say(line.say);
    });

    // 4. The head follows the mouse a little (at most 8 degrees).
    window.addEventListener("mousemove", (e) => {
        const box = companion.getBoundingClientRect();
        const centerX = box.left + box.width / 2;
        const turn = Math.max(-1, Math.min(1, (e.clientX - centerX) / window.innerWidth * 2));
        companion.style.setProperty("--look", (turn * 8).toFixed(1) + "deg");
    });

    // 5. Blink every 2.5 to 6 seconds.
    (function blink() {
        companion.classList.add("blink");
        setTimeout(() => companion.classList.remove("blink"), 140);
        setTimeout(blink, 2500 + Math.random() * 3500);
    })();

    // 6. First reaction when the page opens.
    //    Errors win over "saved", and both win over the page itself.
    const hasErrors = document.querySelector(".field-validation-error, .validation-summary-errors, .flash-error, .danger-box");
    const wasSaved = document.querySelector("[data-flash='ok']");
    const page = document.body.dataset.page || "page";
    const hashSection = location.hash ? location.hash.slice(1) : "";

    if (hasErrors) react("alert");
    else if (wasSaved) react("saved");
    else if (reactions[hashSection]) react(hashSection);
    else react(page);

    // When the browser itself finds an error in a form (jQuery validation), react too.
    document.addEventListener("submit", () => {
        setTimeout(() => {
            if (document.querySelector(".input-validation-error")) { currentKey = ""; react("alert"); }
        }, 50);
    }, true);
})();
