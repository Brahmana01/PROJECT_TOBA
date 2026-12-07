import re
import os
from pathlib import Path
import time

import pytest

import subprocess
import shutil
from editor_control import is_editor, editor_request
from dotenv import load_dotenv

ROOT = Path(__file__).resolve().parents[1]
load_dotenv(ROOT / '.env')
PACKAGE = os.environ.get('TOBA_ANDROID_PACKAGE','com.toba.budayabatak')
def adb(*args):
    serial = os.environ.get('TOBA_ANDROID_SERIAL')
    if not serial:
        pytest.skip('Isi TOBA_ANDROID_SERIAL dalam game/.env.')
    return subprocess.run(['adb','-s',serial,*args],capture_output=True,check=True,timeout=25).stdout

def capture(case):
    folder=Path(os.environ.get('TOBA_RUN_DIR',str(ROOT/'evidence')))
    folder.mkdir(parents=True,exist_ok=True)
    data=adb('exec-out','screencap','-p')
    assert data.startswith(b'\x89PNG\r\n\x1a\n')
    (folder/(case+'.png')).write_bytes(data)



def test_ST_01_splash_tampil_sebelum_halaman_awal():
    if is_editor():
        folder = Path(os.environ.get('TOBA_RUN_DIR', str(ROOT / 'evidence')))
        folder.mkdir(parents=True, exist_ok=True)
        run, events = editor_request('startup', 'WELCOME_VISIBLE')
        (folder / 'ST-01-startup.log').write_text('\n'.join(events), encoding='utf-8')
        for name in ('ST-01-splash.png', 'ST-01-welcome.png'):
            if (run / name).exists():
                shutil.copyfile(run / name, folder / name)
        blocked = [e for e in events if e.startswith('BLOCKED_')]
        if blocked:
            pytest.skip('Prasyarat Unity: ' + ', '.join(blocked))
        if 'PLAY_ENTERED' not in events or 'PROBE_READY' not in events:
            pytest.skip('Bridge belum siap. Unity harus terbuka, MainScene aktif, tanpa error kompilasi.')
        assert 'SPLASH_VISIBLE' in events, 'Splash Screen tidak terdeteksi.'
        assert 'WELCOME_VISIBLE' in events, 'Welcome tidak terdeteksi.'
        assert events.index('SPLASH_VISIBLE') < events.index('WELCOME_VISIBLE')
        for name in ('ST-01-splash.png', 'ST-01-welcome.png'):
            assert (folder / name).read_bytes().startswith(b'\x89PNG\r\n\x1a\n')
        print('ST-01 | Splash Screen tampil sebelum Welcome pada Unity Editor.')
        return
    # A new PID keeps evidence from previous launches out of this run.
    adb('shell', 'am', 'force-stop', PACKAGE)
    adb('shell', 'monkey', '-p', PACKAGE, '-c', 'android.intent.category.LAUNCHER', '1')
    evidence = Path(os.environ.get('TOBA_RUN_DIR', str(ROOT / 'evidence')))
    evidence.mkdir(parents=True,exist_ok=True)
    log_path = evidence / 'ST-01-startup.log'
    screenshot_path = evidence / 'ST-01.png'
    screenshot_path.unlink(missing_ok=True)
    log_path.write_text('', encoding='utf-8')
    deadline = time.monotonic() + 40
    events = []
    pid = None
    while time.monotonic() < deadline:
        current_pids = adb('shell', 'pidof', PACKAGE).decode().split()
        if current_pids:
            current_pid = current_pids[0]
            if pid is not None and current_pid != pid:
                pytest.fail('Proses aplikasi dimulai ulang sebelum pengujian selesai.')
            pid = current_pid
            log = adb('logcat', '-d', '--pid=' + pid, '-s', 'Unity:I').decode('utf-8', errors='replace')
            lines = [line for line in log.splitlines() if '[TOBA-ST-01]' in line]
            log_path.write_text('\n'.join(lines) + '\n', encoding='utf-8')
            events = [event for line in lines for event in re.findall(r'\[TOBA-ST-01\] ([A-Z_]+)', line)]
            if 'MAIN_MENU_INSTEAD_OF_WELCOME' in events:
                pytest.fail('Gunakan perangkat uji tanpa sesi aktif. Aplikasi membuka Main Menu.')
            if 'WELCOME_VISIBLE' in events:
                break
        time.sleep(0.4)

    assert 'PROBE_READY' in events, (
        'Observer startup tidak terdeteksi. Pastikan APK adalah Development Build '
        'Android dan TobaStartupEvidence.cs sudah disalin sebelum build.'
    )
    assert 'SPLASH_VISIBLE' in events, 'Splash Screen tidak terdeteksi selama startup.'
    assert 'WELCOME_VISIBLE' in events, 'Halaman awal tidak terdeteksi. Pastikan onboarding sudah selesai.'
    assert events.index('SPLASH_VISIBLE') < events.index('WELCOME_VISIBLE'), events
    capture('ST-01')
    print('ST-01 | Splash Screen tampil, kemudian halaman awal TOBA terbuka.')
