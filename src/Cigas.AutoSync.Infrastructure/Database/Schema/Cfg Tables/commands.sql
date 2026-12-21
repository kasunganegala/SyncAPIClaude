-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    cfg.commands
-- Contents: Command queue for agents (CONFIG_PUSH, SYNC_NOW, RESYNC, UPDATE_AGENT, PING):
--           payload, delivery status, attempts, expiry, requester, reason and the agent's reply.
-- =====================================================================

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
