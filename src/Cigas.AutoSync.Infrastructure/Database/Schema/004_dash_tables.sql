-- =====================================================================
-- 004: Operations dashboard tables (SAD 6.8, 6.10, 6.11)
-- =====================================================================

-- Dashboard users (local store; replaces the CIGAS Auth API until it is integrated).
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

-- One row per office: current status shown on the dashboard (SAD 6.8.6).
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

-- One row per office per business day (Asia/Colombo).
CREATE TABLE IF NOT EXISTS dash.agent_daily_stats
(
    office_id            varchar(20) NOT NULL,
    business_date        date        NOT NULL,
    rows_received        integer     NOT NULL DEFAULT 0,
    rows_applied         integer     NOT NULL DEFAULT 0,
    batches_received     integer     NOT NULL DEFAULT 0,
    batches_applied      integer     NOT NULL DEFAULT 0,
    batches_rejected     integer     NOT NULL DEFAULT 0,
    failed_send_slots    integer     NOT NULL DEFAULT 0,
    not_tallied_checks   integer     NOT NULL DEFAULT 0,
    day_end_failures     integer     NOT NULL DEFAULT 0,
    month_end_failures   integer     NOT NULL DEFAULT 0,
    day_closed           boolean     NOT NULL DEFAULT false,
    last_failure_at      timestamptz NULL,
    updated_at           timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_agent_daily_stats PRIMARY KEY (office_id, business_date),
    CONSTRAINT fk_agent_daily_stats_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id)
);

CREATE INDEX IF NOT EXISTS ix_agent_daily_stats_business_date ON dash.agent_daily_stats (business_date);
