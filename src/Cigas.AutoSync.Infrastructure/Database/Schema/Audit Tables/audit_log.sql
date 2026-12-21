-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    audit.audit_log
-- Contents: Append-only audit trail of user and system actions (dashboard actions,
--           configuration changes, commands, enrolments, logins): who, what, target,
--           office, old and new values, reason, result, request ID and source IP.
--           A trigger blocks UPDATE and DELETE.
-- =====================================================================

CREATE TABLE IF NOT EXISTS audit.audit_log
(
    audit_log_id  bigint       GENERATED ALWAYS AS IDENTITY,
    at            timestamptz  NOT NULL DEFAULT now(),
    user_name     varchar(100) NOT NULL,
    action        varchar(50)  NOT NULL,
    target_type   varchar(30)  NOT NULL,
    target_id     varchar(100) NULL,
    office_id     varchar(20)  NULL,
    old_value     jsonb        NULL,
    new_value     jsonb        NULL,
    reason        varchar(500) NULL,
    result        varchar(50)  NULL,
    request_id    varchar(64)  NULL,
    source_ip     varchar(45)  NULL,
    CONSTRAINT pk_audit_log PRIMARY KEY (audit_log_id)
);

CREATE INDEX IF NOT EXISTS ix_audit_log_at ON audit.audit_log (at DESC);
CREATE INDEX IF NOT EXISTS ix_audit_log_office_id ON audit.audit_log (office_id);

-- Append-only: block UPDATE and DELETE.
CREATE OR REPLACE FUNCTION audit.prevent_audit_change() RETURNS trigger
    LANGUAGE plpgsql AS
$$
BEGIN
    RAISE EXCEPTION 'audit.audit_log is append-only';
END;
$$;

DROP TRIGGER IF EXISTS trg_audit_log_append_only ON audit.audit_log;
CREATE TRIGGER trg_audit_log_append_only
    BEFORE UPDATE OR DELETE ON audit.audit_log
    FOR EACH ROW EXECUTE FUNCTION audit.prevent_audit_change();
