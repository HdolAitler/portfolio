// =====================================================================
// background.js · the animated polygon network behind the page
// ---------------------------------------------------------------------
// It mixes the red/black low-poly style with the violet theme:
//  1. Make a grid of points, each moved a little at random (jitter).
//  2. Split every grid square into two triangles.
//  3. Fill the triangles with red or violet, brighter toward the
//     lower-right corner and almost invisible on the left, so the
//     text on the left stays easy to read.
//  4. Draw glowing lines on the edges and let the points drift slowly.
// =====================================================================
(function () {
    const canvas = document.getElementById("bg-mesh");
    if (!canvas) return;
    const ctx = canvas.getContext("2d");

    const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const CELL = 140;            // size of one grid square, in pixels
    let cols, rows, points, width, height;
    let mouse = { x: -9999, y: -9999 };

    // 1. A grid of points with a random offset and a random "speed" for the drift.
    function buildPoints() {
        width = canvas.width = window.innerWidth;
        height = canvas.height = window.innerHeight;
        cols = Math.ceil(width / CELL) + 2;
        rows = Math.ceil(height / CELL) + 2;
        points = [];
        for (let r = 0; r < rows; r++) {
            for (let c = 0; c < cols; c++) {
                points.push({
                    baseX: (c - 1) * CELL + (Math.random() - 0.5) * CELL * 0.8,
                    baseY: (r - 1) * CELL + (Math.random() - 0.5) * CELL * 0.8,
                    phase: Math.random() * Math.PI * 2,
                    speed: 0.3 + Math.random() * 0.5,
                    x: 0, y: 0
                });
            }
        }
    }

    // How strong the colors are at (x, y): 0 on the left, 1 in the lower-right corner.
    function strength(x, y) {
        const sx = x / width, sy = y / height;
        const s = (sx - 0.45) * 1.4 + (sy - 0.25) * 0.7;
        return Math.max(0, Math.min(1, s));
    }

    function point(r, c) { return points[r * cols + c]; }

    // Fill one triangle and stroke its edges.
    function triangle(a, b, d, useRed) {
        const cx = (a.x + b.x + d.x) / 3, cy = (a.y + b.y + d.y) / 3;
        let s = strength(cx, cy);
        // The mouse lights up the triangles near it.
        const dist = Math.hypot(cx - mouse.x, cy - mouse.y);
        if (dist < 220) s = Math.min(1, s + (1 - dist / 220) * 0.35);
        if (s <= 0.02) return;

        const grad = ctx.createLinearGradient(a.x, a.y, d.x, d.y);
        if (useRed) {
            grad.addColorStop(0, `rgba(255, 30, 70, ${0.42 * s})`);
            grad.addColorStop(1, `rgba(40, 4, 16, ${0.15 * s})`);
        } else {
            grad.addColorStop(0, `rgba(150, 70, 255, ${0.34 * s})`);
            grad.addColorStop(1, `rgba(20, 6, 40, ${0.12 * s})`);
        }
        ctx.beginPath();
        ctx.moveTo(a.x, a.y);
        ctx.lineTo(b.x, b.y);
        ctx.lineTo(d.x, d.y);
        ctx.closePath();
        ctx.fillStyle = grad;
        ctx.fill();
        ctx.strokeStyle = useRed ? `rgba(255, 45, 85, ${0.75 * s})` : `rgba(192, 132, 252, ${0.6 * s})`;
        ctx.lineWidth = 1.2;
        ctx.stroke();
    }

    function draw(time) {
        // 4. Move every point a little around its base position.
        const t = time / 1000;
        for (const p of points) {
            p.x = p.baseX + Math.cos(t * p.speed + p.phase) * 10;
            p.y = p.baseY + Math.sin(t * p.speed * 0.8 + p.phase) * 10;
        }

        ctx.clearRect(0, 0, width, height);
        ctx.shadowColor = "rgba(255, 45, 85, 0.6)";
        ctx.shadowBlur = 6;

        // 2 and 3. Two triangles per grid square; red and violet take turns.
        for (let r = 0; r < rows - 1; r++) {
            for (let c = 0; c < cols - 1; c++) {
                const p1 = point(r, c), p2 = point(r, c + 1), p3 = point(r + 1, c), p4 = point(r + 1, c + 1);
                const red = (r * 7 + c * 3) % 5 < 3;      // a fixed mix: about 60% red, 40% violet
                triangle(p1, p2, p3, red);
                triangle(p2, p4, p3, !red);
            }
        }
        ctx.shadowBlur = 0;

        if (!reduceMotion) requestAnimationFrame(draw);
    }

    window.addEventListener("resize", () => { buildPoints(); if (reduceMotion) draw(0); });
    window.addEventListener("mousemove", (e) => { mouse.x = e.clientX; mouse.y = e.clientY; });

    buildPoints();
    requestAnimationFrame(draw);
})();
