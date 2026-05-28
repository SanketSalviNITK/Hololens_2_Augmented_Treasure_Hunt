/**
 * ARTHunt Local Network Server
 * ─────────────────────────────────────────────────────────────────────────────
 * Mimics the Supabase REST API endpoints used by the HoloLens 2 app.
 * Stores data in local JSON files — no internet or cloud account required.
 *
 * Usage:
 *   cd local-server
 *   npm install
 *   npm start
 *
 *   Then on HoloLens: set config.json → "useLocalServer": true
 *                     and "localServerUrl": "http://<YOUR_PC_IP>:3000"
 *
 * Find your PC's local IP:
 *   Windows: ipconfig → IPv4 Address (e.g. 192.168.1.100)
 *   Make sure PC and HoloLens are on the same WiFi network.
 */

const express    = require('express');
const cors       = require('cors');
const bodyParser = require('body-parser');
const { v4: uuidv4 } = require('uuid');
const fs         = require('fs');
const path       = require('path');

const app  = express();
const PORT = process.env.PORT || 3000;

// ── Middleware ────────────────────────────────────────────────────────────────
app.use(cors());
app.use(bodyParser.json({ limit: '10mb' }));
app.use((req, _res, next) => {
  console.log(`[${new Date().toISOString()}] ${req.method} ${req.path}`);
  next();
});

// ── Data Storage (local JSON files) ──────────────────────────────────────────
const DATA_DIR = path.join(__dirname, 'data');
if (!fs.existsSync(DATA_DIR)) fs.mkdirSync(DATA_DIR);

function loadJSON(filename, defaultVal = []) {
  const p = path.join(DATA_DIR, filename);
  if (!fs.existsSync(p)) return defaultVal;
  try { return JSON.parse(fs.readFileSync(p, 'utf8')); }
  catch { return defaultVal; }
}

function saveJSON(filename, data) {
  fs.writeFileSync(path.join(DATA_DIR, filename), JSON.stringify(data, null, 2));
}

// ── Seed Demo Event (on first run) ───────────────────────────────────────────
function seedDemoEvent() {
  const events = loadJSON('events.json');
  if (events.length > 0) return;

  const demoEvent = {
    id:         uuidv4(),
    event_name: 'Demo Treasure Hunt',
    is_active:  true,
    created_at: new Date().toISOString(),
    markers: [
      {
        id:          uuidv4(),
        name:        'The First Clue',
        clue:        'I stand where knowledge lives, surrounded by shelves of wisdom.',
        target_url:  '',
        model_url:   '',  // Add a Supabase model URL here or leave empty for fallback
        qr_data:     '',  // Will be auto-generated: "arthunt:marker:{id}"
        model_scale: 0.3
      },
      {
        id:          uuidv4(),
        name:        'The Final Treasure',
        clue:        'Seek the place where paths cross and stories begin.',
        target_url:  '',
        model_url:   '',
        qr_data:     '',
        model_scale: 0.3
      }
    ]
  };

  // Set QR data for each marker
  demoEvent.markers.forEach(m => {
    if (!m.qr_data) m.qr_data = `arthunt:marker:${m.id}`;
  });

  saveJSON('events.json', [demoEvent]);
  console.log(`\n🌱 Demo event seeded. Event ID: ${demoEvent.id}`);
  console.log('   QR codes to print:');
  demoEvent.markers.forEach((m, i) => {
    console.log(`   Marker ${i+1}: ${m.qr_data}`);
  });
}

// ── Routes: Events ────────────────────────────────────────────────────────────

// GET /rest/v1/events?is_active=eq.true&select=*
app.get('/rest/v1/events', (req, res) => {
  let events = loadJSON('events.json');

  // Filter by is_active if requested
  if (req.query.is_active === 'eq.true') {
    events = events.filter(e => e.is_active === true);
  }

  res.json(events);
});

// POST /rest/v1/events
app.post('/rest/v1/events', (req, res) => {
  const events = loadJSON('events.json');
  const newEvent = { id: uuidv4(), created_at: new Date().toISOString(), ...req.body };
  events.push(newEvent);
  saveJSON('events.json', events);
  console.log(`  ✅ Event created: ${newEvent.event_name}`);
  res.status(201).json([newEvent]);
});

// ── Routes: Telemetry ─────────────────────────────────────────────────────────

// POST /rest/v1/player_telemetry
app.post('/rest/v1/player_telemetry', (req, res) => {
  const rows = loadJSON('telemetry.json');
  const row  = {
    id:             rows.length + 1,
    detection_time: new Date().toISOString(),
    ...req.body
  };
  rows.push(row);
  saveJSON('telemetry.json', rows);
  console.log(`  📊 Telemetry: ${row.participant_id} → marker ${row.marker_id} (Δt=${row.delta_t_seconds?.toFixed(2)}s)`);
  res.status(201).json([row]);
});

// GET /rest/v1/player_telemetry
app.get('/rest/v1/player_telemetry', (req, res) => {
  res.json(loadJSON('telemetry.json'));
});

// ── Routes: Leaderboard ───────────────────────────────────────────────────────

// GET /rest/v1/leaderboard?event_id=eq.{UUID}&select=*
app.get('/rest/v1/leaderboard', (req, res) => {
  const telemetry = loadJSON('telemetry.json');
  const eventId   = req.query.event_id?.replace('eq.', '');

  // Filter by event
  const filtered = eventId
    ? telemetry.filter(r => r.event_id === eventId)
    : telemetry;

  // Aggregate by participant
  const agg = {};
  filtered.forEach(row => {
    if (!agg[row.participant_id]) {
      agg[row.participant_id] = {
        participant_id:     row.participant_id,
        event_id:           row.event_id,
        markers_found:      0,
        total_time_seconds: 0,
        hints_used:         0,
        platform:           row.platform || 'unknown'
      };
    }
    agg[row.participant_id].markers_found++;
    agg[row.participant_id].total_time_seconds += row.delta_t_seconds || 0;
    if (row.hint_used) agg[row.participant_id].hints_used++;
  });

  const leaderboard = Object.values(agg).sort((a, b) =>
    b.markers_found - a.markers_found || a.total_time_seconds - b.total_time_seconds
  );

  res.json(leaderboard);
});

// ── Routes: Admin Utilities ───────────────────────────────────────────────────

// GET /admin/status — server health + data summary
app.get('/admin/status', (req, res) => {
  const events    = loadJSON('events.json');
  const telemetry = loadJSON('telemetry.json');
  res.json({
    status:         'ok',
    server_time:    new Date().toISOString(),
    events_count:   events.length,
    telemetry_rows: telemetry.length,
    data_dir:       DATA_DIR
  });
});

// DELETE /admin/reset — clear all telemetry (useful between test sessions)
app.delete('/admin/reset', (req, res) => {
  saveJSON('telemetry.json', []);
  console.log('  🗑️  Telemetry reset.');
  res.json({ message: 'Telemetry cleared.' });
});

// ── Start ─────────────────────────────────────────────────────────────────────
app.listen(PORT, '0.0.0.0', () => {
  seedDemoEvent();
  console.log(`\n🚀 ARTHunt Local Server running on port ${PORT}`);
  console.log(`   → Local:   http://localhost:${PORT}`);
  console.log(`   → Network: http://<YOUR_PC_IP>:${PORT}`);
  console.log(`   → Status:  http://localhost:${PORT}/admin/status\n`);
});
