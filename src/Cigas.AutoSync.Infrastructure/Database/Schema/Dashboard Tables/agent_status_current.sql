-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    dash.agent_status_current
-- Contents: Current status of each office shown on the dashboard, one row per office: last sync
--           and batch status, agent connection status, latest tally result and balances,
--           alert flags, pending command, agent and config version.
-- =====================================================================

CREATE TABLE IF NOT EXISTS dash.agent_status_current
(
    office_id                 varchar(20)    NOT NULL,
    last_sync_status          varchar(30)    NULL,
    last_sync_at              timestamptz    NULL,
    last_batch_id             varchar(50)    NULL,
    last_batch_status         varchar(15)    NULL,
    last_batch_received_at    timestamptz    NULL,
    last_batch_applied_at     timestamptz    NULL,
    agent_status              varchar(20)    NOT NULL DEFAULT 'UNKNOWN',
    agent_status_at           timestamptz    NULL,
    connected_since           timestamptz    NULL,
    last_heartbeat_at         timestamptz    NULL,
    last_contact_at           timestamptz    NULL,
    pending_count             integer        NOT NULL DEFAULT 0,
    failed_attempts           integer        NOT NULL DEFAULT 0,
    last_error                text           NULL,
    latest_tally_status       varchar(30)    NULL,
    latest_tally_checked_at   timestamptz    NULL,
    latest_tally_is_day_end   boolean        NOT NULL DEFAULT false,
    summary_balance           numeric(18, 2) NULL,
    imprest_balance           numeric(18, 2) NULL,
    difference                numeric(18, 2) NULL,
    last_tallied_at           timestamptz    NULL,
    flag_rejected             boolean        NOT NULL DEFAULT false,
    flag_delayed              boolean        NOT NULL DEFAULT false,
    flag_not_closed           boolean        NOT NULL DEFAULT false,
    flag_month_end_missed     boolean        NOT NULL DEFAULT false,
    flag_not_started          boolean        NOT NULL DEFAULT false,
    day_closed_date           date           NULL,
    pending_command_id        uuid           NULL,
    pending_command_type      varchar(20)    NULL,
    agent_version             varchar(20)    NULL,
    config_version            integer        NULL,
    updated_at                timestamptz    NOT NULL DEFAULT now(),
    CONSTRAINT pk_agent_status_current PRIMARY KEY (office_id),
    CONSTRAINT fk_agent_status_current_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id),
    CONSTRAINT ck_agent_status_current_agent_status CHECK (agent_status IN ('ONLINE', 'OFFLINE', 'NETWORK_ERROR', 'UNKNOWN')),
    CONSTRAINT ck_agent_status_current_last_sync_status CHECK (last_sync_status IS NULL OR last_sync_status IN
        ('SYNCED', 'RECEIVED', 'NO_NEW_DATA', 'NOT_TALLIED', 'RETRYING', 'DAY_END_NOT_TALLIED', 'MONTH_END_MISSED'))
);

CREATE INDEX IF NOT EXISTS ix_agent_status_current_last_sync_status ON dash.agent_status_current (last_sync_status);
CREATE INDEX IF NOT EXISTS ix_agent_status_current_agent_status ON dash.agent_status_current (agent_status);
