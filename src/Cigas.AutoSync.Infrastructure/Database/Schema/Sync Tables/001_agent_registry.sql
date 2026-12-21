-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.agent_registry
-- Contents: Registry of Sync Agents, one row per NEWCIGAS office: office identity and hierarchy,
--           enrolled client certificate, status (ACTIVE / INACTIVE / REVOKED), transport and last contact.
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
