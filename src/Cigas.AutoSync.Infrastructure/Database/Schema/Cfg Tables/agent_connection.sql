-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    cfg.agent_connection
-- Contents: Live command-channel connections: which Agent Gateway node holds each agent's
--           connection, with agent and config version and connect / last-seen times.
-- =====================================================================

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
