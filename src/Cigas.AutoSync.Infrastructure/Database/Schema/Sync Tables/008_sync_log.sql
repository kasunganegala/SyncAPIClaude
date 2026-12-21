-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.sync_log
-- Contents: Append-only operational log of sync events (batch, command, enrolment and
--           connection events) per office, batch and request.
-- =====================================================================

CREATE TABLE IF NOT EXISTS sync.sync_log
(
    sync_log_id  bigint       GENERATED ALWAYS AS IDENTITY,
    at           timestamptz  NOT NULL DEFAULT now(),
    office_id    varchar(20)  NULL,
    batch_id     varchar(50)  NULL,
    command_id   uuid         NULL,
    request_id   varchar(64)  NULL,
    level        varchar(10)  NOT NULL,
    event        varchar(50)  NOT NULL,
    detail       text         NULL,
    CONSTRAINT pk_sync_log PRIMARY KEY (sync_log_id),
    CONSTRAINT ck_sync_log_level CHECK (level IN ('INFO', 'WARNING', 'ERROR'))
);

CREATE INDEX IF NOT EXISTS ix_sync_log_office_id_at ON sync.sync_log (office_id, at DESC);
CREATE INDEX IF NOT EXISTS ix_sync_log_batch_id ON sync.sync_log (batch_id);
