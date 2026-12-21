-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    cfg.agent_config_override
-- Contents: Per-office configuration overrides: only the settings that differ from the global
--           configuration (plus transport), with version, reason and who changed them.
-- =====================================================================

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
