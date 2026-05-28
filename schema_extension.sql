-- ARTHunt HoloLens 2 Extension Schema
-- Run this AFTER the original schema.sql to add HoloLens 2 support

-- 1. Add platform column to distinguish web vs HoloLens hunters
ALTER TABLE public.player_telemetry
ADD COLUMN IF NOT EXISTS platform TEXT DEFAULT 'web';
-- Values: 'web', 'hololens2'

-- 2. Add device metadata for HoloLens-specific telemetry
ALTER TABLE public.player_telemetry
ADD COLUMN IF NOT EXISTS device_info JSONB;
-- Example: { "build": "22621.1", "firmware": "10.0.22621", "os": "Windows Holographic" }

-- 3. Add QR marker confirmation flag
ALTER TABLE public.player_telemetry
ADD COLUMN IF NOT EXISTS qr_confirmed BOOLEAN DEFAULT FALSE;
-- TRUE when QR code was physically scanned (HoloLens), FALSE for image marker (web)

-- 4. Extend events table to include QR code data per marker
-- The existing markers JSONB column structure is extended:
-- markers: [{ id, name, clue, target_url, model_url, qr_data, model_scale }]
-- qr_data: the string encoded in the QR code e.g. "arthunt:marker:UUID"
-- model_scale: float override for 3D model size on HoloLens

-- 5. Add an index for faster platform-filtered queries
CREATE INDEX IF NOT EXISTS idx_telemetry_platform
  ON public.player_telemetry (platform);

-- 6. Add leaderboard view (convenience view for both web and HoloLens)
CREATE OR REPLACE VIEW public.leaderboard AS
SELECT
  participant_id,
  event_id,
  COUNT(DISTINCT marker_id)                          AS markers_found,
  SUM(delta_t_seconds)                               AS total_time_seconds,
  SUM(CASE WHEN hint_used THEN 1 ELSE 0 END)        AS hints_used,
  MAX(detection_time)                                AS last_activity,
  MAX(platform)                                      AS platform
FROM public.player_telemetry
GROUP BY participant_id, event_id
ORDER BY markers_found DESC, total_time_seconds ASC;

-- 7. Grant SELECT on leaderboard view
GRANT SELECT ON public.leaderboard TO anon;
