-- =====================================================================
-- 006: Read-only views used by the Dashboard API (SAD 6.8)
-- =====================================================================

CREATE OR REPLACE VIEW dash.v_agent_overview AS
SELECT r.office_id,
       r.office_name,
       r.head_office_id,
       r.office_type,
       r.location,
       r.status            AS registry_status,
       r.transport,
       COALESCE(s.agent_version, r.agent_version) AS agent_version,
       s.last_sync_status,
       s.last_sync_at,
       s.last_batch_id,
       s.last_batch_status,
       s.agent_status,
       s.agent_status_at,
       s.connected_since,
       s.last_heartbeat_at,
       s.pending_count,
       s.last_error,
       s.latest_tally_status,
       s.latest_tally_checked_at,
       s.summary_balance,
       s.imprest_balance,
       s.difference,
       s.last_tallied_at,
       s.flag_rejected,
       s.flag_delayed,
       s.flag_not_closed,
       s.flag_month_end_missed,
       s.flag_not_started,
       s.day_closed_date,
       s.pending_command_id,
       s.pending_command_type,
       s.config_version
FROM sync.agent_registry r
LEFT JOIN dash.agent_status_current s ON s.office_id = r.office_id;
