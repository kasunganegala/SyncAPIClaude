-- =====================================================================
-- DEVELOPMENT SEED 001: first global agent configuration (SAD 6.9.1)
-- Safe to run more than once.
-- =====================================================================

INSERT INTO cfg.agent_config
    (version, sync_times, slot_window_seconds, cut_off_time, month_end_cut_off_time, jitter_seconds,
     keepalive_seconds, heartbeat_minutes, sync_api_url, min_agent_version, change_reason, changed_by)
SELECT 1, ARRAY['11:00', '14:00', '17:00'], 3600, TIME '22:00', TIME '22:00', 900,
       30, 60, 'https://localhost:7225/', '1.0.0', 'Initial development configuration', 'system:seed'
WHERE NOT EXISTS (SELECT 1 FROM cfg.agent_config);
