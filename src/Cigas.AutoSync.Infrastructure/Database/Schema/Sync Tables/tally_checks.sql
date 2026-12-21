-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.tally_checks
-- Contents: Tally check results per office (summary vs imprest balance), recorded from
--           heartbeats and batches; one row per office per check time.
-- =====================================================================

CREATE TABLE IF NOT EXISTS sync.tally_checks
(
    tally_check_id   bigint         GENERATED ALWAYS AS IDENTITY,
    office_id        varchar(20)    NOT NULL,
    checked_at       timestamptz    NOT NULL,
    status           varchar(30)    NOT NULL,
    summary_balance  numeric(18, 2) NULL,
    imprest_balance  numeric(18, 2) NULL,
    difference       numeric(18, 2) NULL,
    is_day_end       boolean        NOT NULL DEFAULT false,
    source           varchar(10)    NOT NULL,
    received_at      timestamptz    NOT NULL DEFAULT now(),
    CONSTRAINT pk_tally_checks PRIMARY KEY (tally_check_id),
    CONSTRAINT uq_tally_checks_office_id_checked_at UNIQUE (office_id, checked_at),
    CONSTRAINT fk_tally_checks_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id),
    CONSTRAINT ck_tally_checks_status CHECK (status IN ('TALLIED', 'NOT_TALLIED', 'DAY_END_NOT_TALLIED', 'TALLY_ERROR')),
    CONSTRAINT ck_tally_checks_source CHECK (source IN ('HEARTBEAT', 'BATCH'))
);
