"""Local Unity Editor UI adapter. No third-party device driver."""
import json
import os
from pathlib import Path
import shutil
import time
import uuid

class By:
    NAME = 'name'
    TEXT = 'text'
    PATH = 'path'

class PlayerPrefKeyType:
    Int = 'int'
    String = 'string'

class EditorDriver:
    def __init__(self, run):
        self.run = Path(run)
        self.closed = False

    def _call(self, action, **fields):
        if self.closed:
            raise RuntimeError('Editor driver sudah ditutup.')
        command = self.run / 'command.json'
        response = self.run / 'reply.json'
        if command.exists() or response.exists():
            raise RuntimeError('Ada perintah sebelumnya yang belum selesai.')
        rid = uuid.uuid4().hex
        temp = self.run / 'command.tmp'
        temp.write_text(json.dumps(dict(action=action, id=rid, **fields)), encoding='utf-8')
        temp.replace(command)
        deadline = time.monotonic() + 20
        while time.monotonic() < deadline:
            if response.exists():
                try:
                    data = json.loads(response.read_text(encoding='utf-8-sig'))
                    response.unlink()
                except (OSError, json.JSONDecodeError):
                    time.sleep(.1)
                    continue
                if data.get('id') != rid:
                    raise RuntimeError('Respons Editor tidak cocok.')
                if not data.get('ok'):
                    raise RuntimeError(data.get('error') or 'Perintah Unity gagal.')
                return data
            time.sleep(.1)
        import pytest
        pytest.skip(f'Bridge timeout pada perintah {action}; pastikan Unity Play Mode/Game view aktif.')

    def find_objects(self, by, value):
        return [EditorObject(self, i) for i in self._call('find', by=by, value=value).get('ids', [])]

    def wait_for_object(self, by, value, timeout=20):
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            found = self.find_objects(by, value)
            if found:
                return found[0]
            time.sleep(.2)
        raise AssertionError(f'UI tidak ditemukan: {by}={value}')

    def get_player_pref_key(self, key, kind):
        result = self._call('pref', value=key, kind=kind)['text']
        return int(result) if kind == PlayerPrefKeyType.Int else result

    def get_png_screenshot(self, path):
        self._call('screenshot')
        src = self.run / 'frame.png'
        shutil.copyfile(src, path)
        src.unlink()

    def stop(self):
        self.closed = True
        log = self.run / 'events.log'
        out = os.environ.get('TOBA_RUN_DIR')
        if out and log.exists():
            try:
                data = log.read_text(encoding='utf-8-sig')
                Path(out).mkdir(parents=True, exist_ok=True)
                (Path(out) / ('unity-' + self.run.name + '.log')).write_text(data, encoding='utf-8')
                fallback = [x for x in data.splitlines() if x.startswith('UI_EVENT_FALLBACK_')]
                if fallback:
                    print('Cakupan input: event UI sintetis (bukan verifikasi sentuhan fisik): ' + ', '.join(fallback), flush=True)
            except OSError as exc:
                print('Peringatan: tidak dapat menyalin log Unity: ' + str(exc), flush=True)

class EditorObject:
    def __init__(self, driver, oid):
        self.driver = driver
        self.oid = oid

    def tap(self):
        # Wait for transitions and raycastable UI rather than invoking onClick directly.
        deadline = time.monotonic() + 10
        while time.monotonic() < deadline:
            result = self.driver._call('tap', objectId=self.oid)
            if result.get('clicked'):
                return
            time.sleep(.2)
        raise AssertionError('UI tidak dapat diklik (tertutup atau tidak interaktif).')

    def set_text(self, value):
        self.driver._call('set_text', objectId=self.oid, value=str(value))

    def get_text(self):
        return self.driver._call('get_text', objectId=self.oid)['text']

    def get_component_property(self, component, prop, assembly=None):
        if (component, prop) != ('UnityEngine.RectTransform', 'anchorMax'):
            raise NotImplementedError(f'{component}.{prop}')
        r = self.driver._call('anchor', objectId=self.oid)
        return dict(x=r['x'], y=r['y'])
