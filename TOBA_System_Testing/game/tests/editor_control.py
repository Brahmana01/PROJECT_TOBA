"""Local Editor Play Mode control for the TOBA testing project."""
import os
from pathlib import Path
import time
import uuid
import pytest

ROOT = Path(__file__).resolve().parents[1]

def is_editor():
    return os.environ.get('TOBA_TEST_TARGET', 'editor').strip().lower() == 'editor'

def editor_request(mode, wait_for, timeout=100):
    project = Path(os.environ.get('TOBA_UNITY_PROJECT') or ROOT.parent.parent / 'toba-app' / 'toba').resolve()
    if not (project / 'Assets' / 'Scripts' / 'TobaEditorAutomation.cs').is_file():
        pytest.skip('Salin TobaEditorAutomation.cs ke folder Assets/Scripts Unity, lalu buka MainScene.')
    root = project / 'Library' / 'TOBA_SystemTesting'
    root.mkdir(parents=True, exist_ok=True)
    request = root / 'request.txt'
    if request.exists():
        pytest.skip('Ada request Editor sebelumnya. Jangan jalankan dua pengujian bersamaan; periksa Editor.')
    run_id = uuid.uuid4().hex
    run = root / run_id
    run.mkdir()
    temporary = root / (run_id + '.tmp')
    temporary.write_text(run_id + '|' + mode, encoding='utf-8')
    temporary.replace(request)
    print('Menunggu Unity Editor:', mode, flush=True)
    deadline = time.monotonic() + timeout
    events = []
    entered_at = None
    try:
        while time.monotonic() < deadline:
            log = run / 'events.log'
            try:
                events = log.read_text(encoding='utf-8-sig').splitlines() if log.exists() else []
            except (OSError, UnicodeError):
                time.sleep(.15)
                continue
            if any(e.startswith('BLOCKED_') for e in events) or wait_for in events:
                return run, events
            if mode == 'restart' and 'PLAY_ENTERED' in events:
                if entered_at is None:
                    entered_at = time.monotonic()
                elif time.monotonic() - entered_at >= 15:
                    return run, events + ['BLOCKED_UI_READY_TIMEOUT']
            time.sleep(.25)
        return run, events
    finally:
        # Only remove our own unconsumed request, not another test's.
        try:
            if request.read_text(encoding='utf-8').startswith(run_id + '|'):
                request.unlink(missing_ok=True)
        except OSError:
            pass
