-- =====================================================================
-- portfolio · seed.sql
-- Run this AFTER schema.sql, in the Supabase SQL Editor.
-- It fills the tables with my real courses and projects.
--
-- The images below are placeholder pictures from placehold.co so the
-- page works on day one. Replace them with your own screenshots:
-- upload them to a PUBLIC Supabase Storage bucket and paste the URL
-- in the editor side of the website (Edit project → Image URLs).
-- =====================================================================

-- ---------------- Courses ----------------
INSERT INTO portfolio.course (code, title, description, school_year) VALUES
('SITNET2', 'Cisco Networking',
 'I learned how computer networks work using Cisco equipment. I configured routers and switches, connected devices into working networks, and found and fixed connection problems step by step.',
 '2026-2027'),
('DBMWEB1', 'Database Management and Web Systems',
 'I learned to design PostgreSQL databases and to build web applications on top of them with C# and ASP.NET Core MVC. I connected to a Supabase database, wrote safe parameterized SQL, handled database errors, validated input and used transactions.',
 '2026-2027'),
('PROGIT2', 'Programming',
 'I learned the fundamentals of Java programming. I practiced for loops, nested loops and other repetition statements, and used them to build my problem-solving and programming logic.',
 '2026-2027');

-- ---------------- Projects ----------------
-- course_id is looked up by code, so the ids do not need to be known.
INSERT INTO portfolio.project (course_id, title, summary, technologies, video_url, completed_on)
SELECT course_id, 'Library System 1 — Books and Members',
 'Laboratory Activity 10. A Library Management System connected to Supabase. I built the list, add, edit and delete pages for books and then for members, one CRUD operation at a time, through the repository, the controller and the view. The database password is kept in User Secrets, never in the repository.',
 'C#, ASP.NET Core MVC, Npgsql, PostgreSQL, Supabase, Git, GitHub',
 NULL, DATE '2026-10-15'
FROM portfolio.course WHERE code = 'DBMWEB1';

INSERT INTO portfolio.project (course_id, title, summary, technologies, video_url, completed_on)
SELECT course_id, 'Library System 2 — Errors, Validation and Loans',
 'Laboratory Activity 11. I continued the Library System: a member who still has loans cannot be deleted, a duplicate email is shown under the Email box, every form is validated with regular expressions in the browser and on the server, and borrowing a book runs inside one database transaction that commits or rolls back.',
 'C#, ASP.NET Core MVC, Npgsql, PostgreSQL, Supabase, Git, GitHub',
 NULL, DATE '2026-11-20'
FROM portfolio.course WHERE code = 'DBMWEB1';

INSERT INTO portfolio.project (course_id, title, summary, technologies, video_url, completed_on)
SELECT course_id, 'Router and Switch Configuration',
 'Networking practice in Cisco Packet Tracer: I set up routers and switches, assigned IP addresses, connected the devices and tested connectivity with ping, then troubleshot the links that did not work.',
 'Cisco IOS, Cisco Packet Tracer',
 NULL, NULL
FROM portfolio.course WHERE code = 'SITNET2';

INSERT INTO portfolio.project (course_id, title, summary, technologies, video_url, completed_on)
SELECT course_id, 'Loop and Pattern Programs',
 'Java exercises with for loops and nested loops: number patterns, star triangles and multiplication tables. They trained me to plan the logic of a program before writing it.',
 'Java',
 NULL, NULL
FROM portfolio.course WHERE code = 'PROGIT2';

-- ---------------- Project images ----------------
INSERT INTO portfolio.project_image (project_id, image_url, sort_order)
SELECT project_id, 'https://lrptgdhkxkmtagffbwxl.supabase.co/storage/v1/object/public/portfolio/dbmweb1-git-push-force.jpg', 1
FROM portfolio.project WHERE title LIKE 'Library System 1%';
INSERT INTO portfolio.project_image (project_id, image_url, sort_order)
SELECT project_id, 'https://placehold.co/960x540/12051f/ff3b5c/png?text=Library+System+1+-+Members', 2
FROM portfolio.project WHERE title LIKE 'Library System 1%';

INSERT INTO portfolio.project_image (project_id, image_url, sort_order)
SELECT project_id, 'https://lrptgdhkxkmtagffbwxl.supabase.co/storage/v1/object/public/portfolio/dbmweb1-frontend-backend.jpg', 1
FROM portfolio.project WHERE title LIKE 'Library System 2%';
INSERT INTO portfolio.project_image (project_id, image_url, sort_order)
SELECT project_id, 'https://placehold.co/960x540/12051f/ff3b5c/png?text=Library+System+2+-+Validation', 2
FROM portfolio.project WHERE title LIKE 'Library System 2%';

INSERT INTO portfolio.project_image (project_id, image_url, sort_order)
SELECT project_id, 'https://lrptgdhkxkmtagffbwxl.supabase.co/storage/v1/object/public/portfolio/sitnet2-cisco.webp', 1
FROM portfolio.project WHERE title = 'Router and Switch Configuration';

INSERT INTO portfolio.project_image (project_id, image_url, sort_order)
SELECT project_id, 'https://lrptgdhkxkmtagffbwxl.supabase.co/storage/v1/object/public/portfolio/progit2-java-hello-world.png', 1
FROM portfolio.project WHERE title = 'Loop and Pattern Programs';

-- ---------------- One sample message ----------------
INSERT INTO portfolio.contact_message (sender_name, email, body) VALUES
('Portfolio Tester', 'tester@example.com', 'Hello! This is a sample message to show the inbox works.');

-- Quick check: every course with its number of projects (zeros kept).
SELECT c.code, COUNT(p.project_id) AS projects
FROM portfolio.course c
LEFT JOIN portfolio.project p ON p.course_id = c.course_id
GROUP BY c.code
ORDER BY c.code;
