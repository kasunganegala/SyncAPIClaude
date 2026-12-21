-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.enrolment_codes
-- Contents: One-time enrolment codes issued through CIGAS Web for agent registration.
--           Only the SHA-256 hash of each code is stored, with expiry and when and where it was used.
-- =====================================================================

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
