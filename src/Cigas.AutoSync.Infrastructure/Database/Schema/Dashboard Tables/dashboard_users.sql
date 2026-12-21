-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    dash.dashboard_users
-- Contents: Operations dashboard users (local store until the CIGAS Auth API is integrated):
--           user name, display name, PBKDF2 password hash, role, head-office scope,
--           active flag, failed logins, lockout and last login.
-- =====================================================================

CREATE TABLE IF NOT EXISTS dash.dashboard_users
(
    user_id              integer      GENERATED ALWAYS AS IDENTITY,
    user_name            varchar(100) NOT NULL,
    display_name         varchar(150) NOT NULL,
    password_hash        text         NOT NULL,
    role                 varchar(30)  NOT NULL,
    head_office_id       varchar(20)  NULL,     -- office scope for HEAD_OFFICE_USER
    is_active            boolean      NOT NULL DEFAULT true,
    failed_login_count   integer      NOT NULL DEFAULT 0,
    lockout_end_at       timestamptz  NULL,
    last_login_at        timestamptz  NULL,
    password_changed_at  timestamptz  NOT NULL DEFAULT now(),
    created_at           timestamptz  NOT NULL DEFAULT now(),
    updated_at           timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT pk_dashboard_users PRIMARY KEY (user_id),
    CONSTRAINT ck_dashboard_users_role CHECK (role IN ('ADMINISTRATOR', 'OPERATIONS_OFFICER', 'HEAD_OFFICE_USER', 'TREASURY_VIEWER')),
    CONSTRAINT ck_dashboard_users_scope CHECK (role <> 'HEAD_OFFICE_USER' OR head_office_id IS NOT NULL)
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_dashboard_users_user_name ON dash.dashboard_users (lower(user_name));
