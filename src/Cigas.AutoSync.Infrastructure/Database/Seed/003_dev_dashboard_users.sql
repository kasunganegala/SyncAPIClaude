-- =====================================================================
-- DEVELOPMENT SEED 003: one dashboard user per role (SAD 6.8.3)
-- Passwords (development only; hashes are ASP.NET Core Identity V3 format):
--   admin     / Admin@12345
--   ops       / Ops@12345
--   hocolombo / HeadOffice@12345   (scope: HO-COL-001)
--   treasury  / Treasury@12345
-- =====================================================================

INSERT INTO dash.dashboard_users (user_name, display_name, password_hash, role, head_office_id)
SELECT v.user_name, v.display_name, v.password_hash, v.role, v.head_office_id
FROM (VALUES
    ('admin',     'System Administrator',      'AQAAAAIAAYagAAAAEAiDhGjqK4qDqYGAL5aTOeGEklN03ta2O9IuN+uw8ix1mGy5BIYoIws2H0+bk7PTIw==', 'ADMINISTRATOR',      NULL),
    ('ops',       'Operations Officer',        'AQAAAAIAAYagAAAAEBQ4pC2D4eOoLqxmYmB7E0escEHDcb1sBxh6ocoe3jRq0+qYlHSjoC5hS+8dKK8byw==', 'OPERATIONS_OFFICER', NULL),
    ('hocolombo', 'Colombo Head Office User',  'AQAAAAIAAYagAAAAEBIyMBbqZivRbk5wInOOXc9eRKkcknjFSMMewnaKVAyqyDM9txHLA4SOt1s5jtY50A==', 'HEAD_OFFICE_USER',   'HO-COL-001'),
    ('treasury',  'Treasury Viewer',           'AQAAAAIAAYagAAAAEF5xwmyxs90rVUhSnVtF2wR9PgCL2dl4U4V8z0XA/pO+34fVncblapKbiPm39GSROw==', 'TREASURY_VIEWER',    NULL)
) AS v (user_name, display_name, password_hash, role, head_office_id)
WHERE NOT EXISTS (SELECT 1 FROM dash.dashboard_users u WHERE lower(u.user_name) = lower(v.user_name));
