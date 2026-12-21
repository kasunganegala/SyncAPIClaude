-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.heartbeats
-- Contents: Heartbeats sent by agents: agent and config version, last confirmed sequence,
--           pending count, last error and the latest tally check result.
-- =====================================================================

CREATE TABLE IF NOT EXISTS sync.heartbeats
(
    heartbeat_id             bigint         GENERATED ALWAYS AS IDENTITY,
    office_id                varchar(20)    NOT NULL,
    received_at              timestamptz    NOT NULL DEFAULT now(),
    agent_version            varchar(20)    NULL,
    config_version           integer        NULL,
    last_confirmed_sequence  bigint         NULL,
    pending_count            integer        NOT NULL DEFAULT 0,
    failed_attempts          integer        NOT NULL DEFAULT 0,
    last_error               text           NULL,
    stopping                 boolean        NOT NULL DEFAULT false,
    tally_status             varchar(30)    NULL,
    tally_is_final           boolean        NULL,
    summary_balance          numeric(18, 2) NULL,
    imprest_balance          numeric(18, 2) NULL,
    difference               numeric(18, 2) NULL,
    tally_checked_at         timestamptz    NULL,
    request_id               varchar(64)    NULL,
    CONSTRAINT pk_heartbeats PRIMARY KEY (heartbeat_id),
    CONSTRAINT fk_heartbeats_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id)
);

CREATE INDEX IF NOT EXISTS ix_heartbeats_office_id_received_at ON sync.heartbeats (office_id, received_at DESC);
