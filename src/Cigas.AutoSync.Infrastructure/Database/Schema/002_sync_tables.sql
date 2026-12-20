-- =====================================================================
-- 002: Sync API tables (SAD 6.6, Appendix A.2)
-- =====================================================================

CREATE TABLE IF NOT EXISTS sync.agent_registry
(
    office_id               varchar(20)  NOT NULL,
    office_name             varchar(150) NOT NULL,
    head_office_id          varchar(20)  NULL,
    office_type             varchar(10)  NOT NULL,
    location                varchar(150) NULL,
    cert_thumbprint         varchar(64)  NULL,
    cert_serial_number      varchar(64)  NULL,
    cert_expires_at         timestamptz  NULL,
    status                  varchar(10)  NOT NULL DEFAULT 'ACTIVE',
    transport               varchar(10)  NOT NULL DEFAULT 'SOCKET',
    agent_version           varchar(20)  NULL,
    last_seen_at            timestamptz  NULL,
    last_remote_ip          varchar(45)  NULL,      -- information only, never used for identity
    last_connected_at       timestamptz  NULL,
    last_disconnect_reason  varchar(50)  NULL,
    enrolled_at             timestamptz  NULL,
    revoked_at              timestamptz  NULL,
    revoked_by              varchar(100) NULL,
    created_at              timestamptz  NOT NULL DEFAULT now(),
    updated_at              timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT pk_agent_registry PRIMARY KEY (office_id),
    CONSTRAINT uq_agent_registry_cert_thumbprint UNIQUE (cert_thumbprint),
    CONSTRAINT ck_agent_registry_office_type CHECK (office_type IN ('HEAD', 'MID', 'SUB')),
    CONSTRAINT ck_agent_registry_status CHECK (status IN ('ACTIVE', 'INACTIVE', 'REVOKED')),
    CONSTRAINT ck_agent_registry_transport CHECK (transport IN ('SOCKET', 'LONGPOLL', 'PULLONLY'))
);

CREATE INDEX IF NOT EXISTS ix_agent_registry_head_office_id ON sync.agent_registry (head_office_id);

-- One-time enrolment codes issued through CIGAS Web (SAD 6.6.1 POST /enrol, 10.7).
-- Only the SHA-256 hash of the code is stored.
CREATE TABLE IF NOT EXISTS sync.enrolment_codes
(
    enrolment_code_id  bigint       GENERATED ALWAYS AS IDENTITY,
    office_id          varchar(20)  NOT NULL,
    code_hash          varchar(64)  NOT NULL,
    expires_at         timestamptz  NOT NULL,
    used_at            timestamptz  NULL,
    used_from_ip       varchar(45)  NULL,
    created_by         varchar(100) NOT NULL,
    created_at         timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT pk_enrolment_codes PRIMARY KEY (enrolment_code_id),
    CONSTRAINT uq_enrolment_codes_code_hash UNIQUE (code_hash),
    CONSTRAINT fk_enrolment_codes_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id)
);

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

CREATE TABLE IF NOT EXISTS sync.batch_vouchers
(
    batch_id    varchar(50)    NOT NULL,
    vov_piv     varchar(20)    NOT NULL,
    op          varchar(6)     NOT NULL,
    hash        varchar(80)    NULL,
    line_count  integer        NOT NULL DEFAULT 0,
    total       numeric(18, 2) NOT NULL DEFAULT 0,
    CONSTRAINT pk_batch_vouchers PRIMARY KEY (batch_id, vov_piv),
    CONSTRAINT fk_batch_vouchers_batches FOREIGN KEY (batch_id) REFERENCES sync.batches (batch_id) ON DELETE CASCADE,
    CONSTRAINT ck_batch_vouchers_op CHECK (op IN ('UPSERT', 'DELETE'))
);

-- Column names follow [dbo].[Cash] in NEWCIGAS (for example realaized).
CREATE TABLE IF NOT EXISTS sync.batch_rows
(
    batch_id     varchar(50)    NOT NULL,
    vov_piv      varchar(20)    NOT NULL,
    line_no      integer        NOT NULL,
    date         date           NOT NULL,
    type         varchar(5)     NULL,
    imp_no       varchar(20)    NULL,
    bank_code    varchar(20)    NULL,
    receipt      varchar(20)    NULL,
    whom         varchar(100)   NULL,
    acc_code     varchar(100)   NULL,
    rp           varchar(2)     NULL,
    cash         numeric(18, 2) NOT NULL,
    cheque_no    varchar(20)    NULL,
    realaized    varchar(2)     NULL,
    rel_date     date           NULL,
    slips        varchar(20)    NULL,
    total        numeric(18, 2) NOT NULL,
    month        integer        NOT NULL,
    description  varchar(500)   NULL,
    imp_type     varchar(5)     NULL,
    CONSTRAINT pk_batch_rows PRIMARY KEY (batch_id, vov_piv, line_no),
    CONSTRAINT fk_batch_rows_batch_vouchers FOREIGN KEY (batch_id, vov_piv) REFERENCES sync.batch_vouchers (batch_id, vov_piv) ON DELETE CASCADE,
    CONSTRAINT ck_batch_rows_month CHECK (month BETWEEN 1 AND 12)
);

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

-- Append-only sync log (SAD 6.13, 14.1).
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
