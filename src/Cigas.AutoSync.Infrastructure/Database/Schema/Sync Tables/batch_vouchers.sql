-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.batch_vouchers
-- Contents: Vouchers in each batch: voucher number (vovPIV), operation (UPSERT / DELETE),
--           voucher hash, line count and total.
-- =====================================================================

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
