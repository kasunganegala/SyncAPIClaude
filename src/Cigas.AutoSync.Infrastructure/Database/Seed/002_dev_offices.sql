-- =====================================================================
-- DEVELOPMENT SEED 002: sample offices, status rows and enrolment codes
-- Office ID format is an open item (I3); these IDs are placeholders.
-- Enrolment codes (plain text, development only):
--   HO-COL-001 -> DEV-ENROL-0001
--   SO-COL-011 -> DEV-ENROL-0002
-- =====================================================================

INSERT INTO sync.agent_registry (office_id, office_name, head_office_id, office_type, location, status, transport)
VALUES
    ('HO-COL-001', 'Colombo District Head Office', 'HO-COL-001', 'HEAD', 'Colombo',     'ACTIVE', 'SOCKET'),
    ('SO-COL-011', 'Maharagama Sub Office',        'HO-COL-001', 'SUB',  'Maharagama',  'ACTIVE', 'SOCKET'),
    ('SO-COL-012', 'Kaduwela Sub Office',          'HO-COL-001', 'SUB',  'Kaduwela',    'ACTIVE', 'LONGPOLL'),
    ('HO-KAN-001', 'Kandy District Head Office',   'HO-KAN-001', 'HEAD', 'Kandy',       'ACTIVE', 'SOCKET'),
    ('SO-KAN-021', 'Peradeniya Sub Office',        'HO-KAN-001', 'SUB',  'Peradeniya',  'ACTIVE', 'PULLONLY'),
    ('SO-KAN-022', 'Katugastota Sub Office',       'HO-KAN-001', 'SUB',  'Katugastota', 'INACTIVE', 'SOCKET')
ON CONFLICT (office_id) DO NOTHING;

INSERT INTO dash.agent_status_current (office_id, agent_status, flag_not_started)
SELECT office_id, 'UNKNOWN', true
FROM sync.agent_registry
ON CONFLICT (office_id) DO NOTHING;

-- code_hash = lower-case hex SHA-256 of the trimmed code.
INSERT INTO sync.enrolment_codes (office_id, code_hash, expires_at, created_by)
VALUES
    ('HO-COL-001', '9d18e6356478365a6b81fe804cf7f31ff42285093ab09df4aaf376d24d12f047', now() + interval '30 days', 'system:seed'),
    ('SO-COL-011', '21b87116fa83d85fab42cd0db7e9dbca9a44632c76f3a0f1e0906f7e39814676', now() + interval '30 days', 'system:seed')
ON CONFLICT (code_hash) DO NOTHING;
