-- =====================================================================
-- Copyright (c) GovTech Sri Lanka (Pvt) Ltd. All rights reserved.
-- Proprietary and confidential. This file is the property of
-- GovTech Sri Lanka (Pvt) Ltd and may not be copied, distributed or
-- used without its written permission.
--
-- Table:    sync.batch_rows
-- Contents: Cash rows of each UPSERT voucher in a batch. Column names follow [dbo].[Cash] in
--           NEWCIGAS (for example realaized).
-- =====================================================================

CREATE TABLE IF NOT EXISTS sync.batch_rows
(
    batch_id     varchar(50)    NOT NULL,
    vov_piv      varchar(20)    NOT NULL,
    line_no      integer        NOT NULL,
    date         date           NOT NULL,
    type         varchar(5)     NULL,
    imp_no       varchar(20)    NULL,
    bank_code    varchar(20)    NULL,
    receipt      varchar(20)    NULL,
    whom         varchar(100)   NULL,
    acc_code     varchar(100)   NULL,
    rp           varchar(2)     NULL,
    cash         numeric(18, 2) NOT NULL,
    cheque_no    varchar(20)    NULL,
    realaized    varchar(2)     NULL,
    rel_date     date           NULL,
    slips        varchar(20)    NULL,
    total        numeric(18, 2) NOT NULL,
    month        integer        NOT NULL,
    description  varchar(500)   NULL,
    imp_type     varchar(5)     NULL,
    CONSTRAINT pk_batch_rows PRIMARY KEY (batch_id, vov_piv, line_no),
    CONSTRAINT fk_batch_rows_batch_vouchers FOREIGN KEY (batch_id, vov_piv) REFERENCES sync.batch_vouchers (batch_id, vov_piv) ON DELETE CASCADE,
    CONSTRAINT ck_batch_rows_month CHECK (month BETWEEN 1 AND 12)
);
