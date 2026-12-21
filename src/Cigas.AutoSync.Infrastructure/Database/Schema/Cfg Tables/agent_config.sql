-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    cfg.agent_config
-- Contents: Global Sync Agent configuration history: sync times, slot window, cut-off times,
--           jitter, keepalive and heartbeat intervals, Sync API URL and minimum agent version.
--           Every change inserts a new version; the current configuration is the highest version.
--           Versions are shared with cfg.agent_config_override: the application takes the highest
--           version in either table plus one, in a serializable transaction (SAD 6.9.1).
-- =====================================================================

CREATE TABLE IF NOT EXISTS cfg.agent_config
(
    version                 integer      NOT NULL,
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
