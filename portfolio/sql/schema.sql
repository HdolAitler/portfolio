-- =====================================================================
-- portfolio · schema.sql
-- Run this once in the Supabase SQL Editor (it is safe to run again:
-- it drops and recreates the whole schema).
--
-- Tables
--   course           one course I have taken (SITNET2, DBMWEB1, PROGIT2 ...)
--   project          a project I made in a course   (course 1 ──< many project)
--   project_image    the images of a project        (project 1 ──< many image)
--   contact_message  messages sent from the Contact form (stands alone)
--
-- Every constraint has a name, so the application can tell which rule
-- the database refused (PostgresException.ConstraintName).
-- =====================================================================

DROP SCHEMA IF EXISTS portfolio CASCADE;
CREATE SCHEMA portfolio;

-- ---------------------------------------------------------------------
-- COURSE
-- ---------------------------------------------------------------------
CREATE TABLE portfolio.course (
    course_id    bigint GENERATED ALWAYS AS IDENTITY,
    code         varchar(12)  NOT NULL,
    title        varchar(120) NOT NULL,
    description  varchar(1000),                 -- optional
    school_year  varchar(9)   NOT NULL,         -- for example 2026-2027

    CONSTRAINT course_pk PRIMARY KEY (course_id),

    -- UNIQUE: no two courses share a code.          (refusal 23505)
    CONSTRAINT course_code_uq UNIQUE (code),

    -- CHECK: a code is 4-8 capital letters and then 1-2 digits, like DBMWEB1.
    CONSTRAINT course_code_ck CHECK (code ~ '^[A-Z]{4,8}[0-9]{1,2}$'),

    -- CHECK: a school year is two consecutive years, like 2026-2027.
    -- The form only checks the shape (0000-0000); the database also checks
    -- that the second year is the first year + 1.        (refusal 23514)
    -- CASE makes sure the numbers are only read after the shape is right.
    CONSTRAINT course_school_year_ck CHECK (
        CASE WHEN school_year ~ '^[0-9]{4}-[0-9]{4}$'
             THEN split_part(school_year, '-', 2)::int = split_part(school_year, '-', 1)::int + 1
             ELSE false
        END
    )
);

-- ---------------------------------------------------------------------
-- PROJECT   (many projects belong to one course)
-- ---------------------------------------------------------------------
CREATE TABLE portfolio.project (
    project_id    bigint GENERATED ALWAYS AS IDENTITY,
    course_id     bigint        NOT NULL,       -- MUST belong to a course
    title         varchar(150)  NOT NULL,
    summary       varchar(2000) NOT NULL,
    technologies  varchar(200),                 -- optional, for example "C#, ASP.NET, PostgreSQL"
    video_url     varchar(300),                 -- optional YouTube link
    completed_on  date,                         -- optional

    CONSTRAINT project_pk PRIMARY KEY (project_id),

    -- ON DELETE RESTRICT: a course that still has projects cannot be deleted. (refusal 23503)
    CONSTRAINT project_course_fk FOREIGN KEY (course_id)
        REFERENCES portfolio.course (course_id) ON DELETE RESTRICT,

    -- UNIQUE: one course cannot have two projects with the same title.     (refusal 23505)
    CONSTRAINT project_course_title_uq UNIQUE (course_id, title),

    -- CHECK: the summary has real content.
    CONSTRAINT project_summary_ck CHECK (char_length(trim(summary)) >= 10),

    -- CHECK: only YouTube links are stored as the video.
    CONSTRAINT project_video_url_ck CHECK (
        video_url IS NULL OR video_url ~ '^https://(www\.|m\.)?(youtube\.com|youtu\.be)/'
    ),

    -- CHECK: a project cannot be finished before 2020 (database-only rule).  (refusal 23514)
    CONSTRAINT project_completed_on_ck CHECK (completed_on IS NULL OR completed_on >= DATE '2020-01-01')
);

-- ---------------------------------------------------------------------
-- PROJECT_IMAGE   (many images belong to one project)
-- Images are stored as public URLs, never as files.
-- ---------------------------------------------------------------------
CREATE TABLE portfolio.project_image (
    image_id    bigint GENERATED ALWAYS AS IDENTITY,
    project_id  bigint       NOT NULL,          -- MUST belong to a project
    image_url   varchar(500) NOT NULL,
    sort_order  integer      NOT NULL,          -- 1, 2, 3 ... the line number in the form

    CONSTRAINT project_image_pk PRIMARY KEY (image_id),

    -- ON DELETE CASCADE: deleting a project deletes its images too.
    CONSTRAINT project_image_project_fk FOREIGN KEY (project_id)
        REFERENCES portfolio.project (project_id) ON DELETE CASCADE,

    -- UNIQUE: the same URL cannot appear twice in one project.
    -- This is the rule that makes the whole transaction roll back.         (refusal 23505)
    CONSTRAINT project_image_project_url_uq UNIQUE (project_id, image_url),

    CONSTRAINT project_image_url_ck   CHECK (image_url ~ '^https://\S+$'),
    CONSTRAINT project_image_order_ck CHECK (sort_order >= 1)
);

-- ---------------------------------------------------------------------
-- CONTACT_MESSAGE   (not related to the other tables)
-- ---------------------------------------------------------------------
CREATE TABLE portfolio.contact_message (
    message_id   bigint GENERATED ALWAYS AS IDENTITY,
    sender_name  varchar(80)   NOT NULL,
    email        varchar(120)  NOT NULL,
    body         varchar(2000) NOT NULL,
    sent_at      timestamptz   NOT NULL DEFAULT now(),

    CONSTRAINT contact_message_pk       PRIMARY KEY (message_id),
    CONSTRAINT contact_message_email_ck CHECK (email ~ '^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$'),
    CONSTRAINT contact_message_body_ck  CHECK (char_length(trim(body)) >= 10)
);

-- Supabase: let the database user used by the app read and write the schema.
GRANT USAGE ON SCHEMA portfolio TO postgres;
GRANT ALL ON ALL TABLES IN SCHEMA portfolio TO postgres;
