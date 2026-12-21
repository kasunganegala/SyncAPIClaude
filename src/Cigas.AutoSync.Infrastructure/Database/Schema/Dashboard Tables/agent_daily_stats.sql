-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    dash.agent_daily_stats
-- Contents: Daily statistics per office per business day (Asia/Colombo): rows and batches
--           received, applied and rejected, failed send slots, tally and day/month-end failures,
--           and whether the day was closed.
-- =====================================================================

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
