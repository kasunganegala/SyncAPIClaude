-- =====================================================================
-- CIGAS Auto Sync - Staging DB (PostgreSQL)
-- 001: Schemas and shared sequences
-- Database first: these SQL files are the source of truth.
-- After changing them, run scripts/Push-DatabaseSchema.ps1 and then
-- scripts/Scaffold-DbContext.ps1 to regenerate the EF Core entities.
-- =====================================================================

CREATE SCHEMA IF NOT EXISTS sync;   -- Sync API: agents, batches, heartbeats, tally checks, sync log
CREATE SCHEMA IF NOT EXISTS cfg;    -- Configuration Manager: configuration, overrides, commands, connections
CREATE SCHEMA IF NOT EXISTS dash;   -- Operations dashboard: users and summary tables
CREATE SCHEMA IF NOT EXISTS audit;  -- Append-only audit log
