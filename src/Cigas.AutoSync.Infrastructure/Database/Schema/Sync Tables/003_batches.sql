-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.batches
-- Contents: Batches uploaded by agents: header, control totals, content hash, tally status,
--           processing status and the exact gzip payload as received (for audit).
-- =====================================================================

CREATE TABLE IF NOT EXISTS sync.batches
(
    batch_id        varchar(50)    NOT NULL,
    office_id       varchar(20)    NOT NULL,
    fin_year        integer        NOT NULL,
    sequence        bigint         NOT NULL,
    schema_version  varchar(10)    NOT NULL,
    agent_version   varchar(20)    NULL,
    voucher_count   integer        NOT NULL,
    row_count       integer        NOT NULL,
    sum_cash        numeric(18, 2) NOT NULL,
    sum_total       numeric(18, 2) NOT NULL,
    content_hash    varchar(80)    NOT NULL,
    tally_status    varchar(30)    NOT NULL,
    extracted_at    timestamptz    NOT NULL,
    status          varchar(15)    NOT NULL DEFAULT 'ACCEPTED',
    reject_reason   text           NULL,
    changed_count   integer        NOT NULL DEFAULT 0,
    received_at     timestamptz    NOT NULL DEFAULT now(),
    applied_at      timestamptz    NULL,
    request_id      varchar(64)    NULL,
    payload_gz      bytea          NOT NULL,       -- exact gzip bytes as received (audit)
    CONSTRAINT pk_batches PRIMARY KEY (batch_id),
    CONSTRAINT uq_batches_office_id_sequence UNIQUE (office_id, sequence),
    CONSTRAINT fk_batches_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id),
    CONSTRAINT ck_batches_status CHECK (status IN ('ACCEPTED', 'PROCESSING', 'APPLIED', 'REJECTED'))
);

CREATE INDEX IF NOT EXISTS ix_batches_status_received_at ON sync.batches (status, received_at);
CREATE INDEX IF NOT EXISTS ix_batches_office_id_received_at ON sync.batches (office_id, received_at DESC);
CREATE INDEX IF NOT EXISTS ix_batches_applied_at ON sync.batches (applied_at) WHERE status = 'APPLIED';
