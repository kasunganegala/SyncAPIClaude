-- =====================================================================
-- 003: Configuration Manager and Agent Gateway tables (SAD 6.9, Appendix A.2)
-- =====================================================================

-- Global agent configuration; every change inserts a new version (current = highest version).
CREATE TABLE IF NOT EXISTS cfg.agent_config
(
    version                 integer      NOT NULL DEFAULT nextval('cfg.config_version_seq'),
    sync_times              text[]       NOT NULL,
    slot_window_seconds     integer      NOT NULL,
    cut_off_time            time         NOT NULL,
    month_end_cut_off_time  time         NOT NULL,
    jitter_seconds          integer      NOT NULL,
    keepalive_seconds       integer      NOT NULL DEFAULT 30,
    heartbeat_minutes       integer      NOT NULL DEFAULT 60,
    sync_api_url            varchar(300) NOT NULL,
    min_agent_version       varchar(20)  NOT NULL,
    change_reason           varchar(500) NULL,
    changed_by              varchar(100) NOT NULL,
    changed_at              timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT pk_agent_config PRIMARY KEY (version),
    CONSTRAINT ck_agent_config_slot_window CHECK (slot_window_seconds > 0),
    CONSTRAINT ck_agent_config_jitter CHECK (jitter_seconds >= 0),
    CONSTRAINT ck_agent_config_keepalive CHECK (keepalive_seconds > 0),
    CONSTRAINT ck_agent_config_heartbeat CHECK (heartbeat_minutes > 0)
);

-- Per-office override; settings_json holds only the overridden settings
-- (same names as the global settings, plus "transport").
CREATE TABLE IF NOT EXISTS cfg.agent_config_override
(
    office_id      varchar(20)  NOT NULL,
    version        integer      NOT NULL DEFAULT nextval('cfg.config_version_seq'),
    settings_json  jsonb        NOT NULL,
    change_reason  varchar(500) NULL,
    changed_by     varchar(100) NOT NULL,
    changed_at     timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT pk_agent_config_override PRIMARY KEY (office_id),
    CONSTRAINT fk_agent_config_override_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id)
);

-- Which gateway node holds each agent's command connection.
-- Written on connect and disconnect; last_seen_at written once a minute in one batch.
CREATE TABLE IF NOT EXISTS cfg.agent_connection
(
    office_id       varchar(20)  NOT NULL,
    gateway_node    varchar(100) NOT NULL,
    remote_ip       varchar(45)  NULL,      -- information only
    agent_version   varchar(20)  NULL,
    config_version  integer      NULL,
    connected_at    timestamptz  NOT NULL,
    last_seen_at    timestamptz  NOT NULL,
    CONSTRAINT pk_agent_connection PRIMARY KEY (office_id),
    CONSTRAINT fk_agent_connection_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id)
);

CREATE INDEX IF NOT EXISTS ix_agent_connection_gateway_node ON cfg.agent_connection (gateway_node);

-- Command queue (SAD 6.9.1, 6.9.4).
CREATE TABLE IF NOT EXISTS cfg.commands
(
    command_id     uuid         NOT NULL,
    office_id      varchar(20)  NOT NULL,
    type           varchar(20)  NOT NULL,
    payload_json   jsonb        NULL,
    status         varchar(10)  NOT NULL DEFAULT 'PENDING',
    attempts       integer      NOT NULL DEFAULT 0,
    broadcast_id   uuid         NULL,
    reason         varchar(500) NULL,
    requested_by   varchar(100) NOT NULL,
    requested_at   timestamptz  NOT NULL DEFAULT now(),
    expires_at     timestamptz  NOT NULL,
    sent_at        timestamptz  NULL,
    completed_at   timestamptz  NULL,
    result         text         NULL,
    CONSTRAINT pk_commands PRIMARY KEY (command_id),
    CONSTRAINT fk_commands_agent_registry FOREIGN KEY (office_id) REFERENCES sync.agent_registry (office_id),
    CONSTRAINT ck_commands_type CHECK (type IN ('CONFIG_PUSH', 'SYNC_NOW', 'RESYNC', 'UPDATE_AGENT', 'PING')),
    CONSTRAINT ck_commands_status CHECK (status IN ('PENDING', 'SENT', 'ACKED', 'FAILED', 'EXPIRED'))
);

CREATE INDEX IF NOT EXISTS ix_commands_office_id_status ON cfg.commands (office_id, status);
CREATE INDEX IF NOT EXISTS ix_commands_status_expires_at ON cfg.commands (status, expires_at);
CREATE INDEX IF NOT EXISTS ix_commands_broadcast_id ON cfg.commands (broadcast_id);
