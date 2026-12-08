"""ST-67–71 replacements; reuse the working Unity bridge and local credentials."""
import os
import time
import json
import pytest
from test_game import signed_in, app, welcome, running_game, wait
from test_more import api, identity, profile, progress, writable, required, txt, wait_until
from editor_ui_driver import By


@pytest.fixture
def active_player(app):
    from test_game import login

    for _ in range(60):
        if app.find_objects(By.NAME, 'MainMenu'):
            return app
        if app.find_objects(By.NAME, 'Welcome'):
            login(app)
            wait(app, 'MainMenu')
            return app
        time.sleep(0.5)

    pytest.fail('Main Menu atau Welcome tidak ditemukan.')


def admin_token():
    # Reuse dashboard credentials if game/.env has no admin credentials.
    from dotenv import dotenv_values
    from pathlib import Path
    d = dotenv_values(Path(__file__).resolve().parents[2] / 'dashboard' / '.env')
    u = os.environ.get('TOBA_ADMIN_USER') or d.get('TOBA_ADMIN_USER')
    p = os.environ.get('TOBA_ADMIN_PASSWORD') or d.get('TOBA_ADMIN_PASSWORD')
    if not u or not p:
        pytest.skip('Kredensial admin belum diisi.')
    return api('/admin/login',data={'username':u,'password':p})[1]['token']

def test_ST_67_content_updated(active_player):
    signed_in = active_player
    writable()
    token=admin_token()
    locations=api('/locations')[1]
    ordered=[r for r in locations if r.get('is_active',True)]
    target=next((r for r in ordered if r.get('level_order')==1),None)
    assert target, 'Lokasi level pertama tidak tersedia.'
    row=next(r for r in api('/admin/locations',token)[1] if r['id']==target['id'])
    fields=('name','description','image','reward_xp','reward_stars','level_order','is_active')
    old={k:row[k] for k in fields}
    new={**old,'name':old['name']+' UJI ST67'}
    route='/admin/locations/'+str(row['id'])
    try:
        api(route,token,new,method='PUT')
        fresh=api('/locations')[1]
        assert next(r for r in fresh if r['id']==row['id'])['name']==new['name']
        driver=signed_in
        wait(driver,'MainMenu')
        wait(driver,'MenuIcon_Jelajah Budaya').tap()
        wait(driver,'MapScreen')
        index=next(i for i,r in enumerate(fresh,1) if r['id']==row['id'])
        wait(driver,f'Node_{index}').tap()
        wait(driver,'LocationDetail')
        wait_until(lambda: driver.find_objects(By.TEXT,new['name'].upper()) or driver.find_objects(By.TEXT,new['name']),20)
        print('ST-67 | Nama lokasi baru tampil di Unity:',new['name'])
    finally:
        api(route,token,old,method='PUT')
    assert next(r for r in api('/locations')[1] if r['id']==row['id'])['name']==old['name']
    print('ST-67 | Data asli dipulihkan.')

def test_ST_68_reopen(active_player):
    signed_in = active_player
    pid,_=identity(signed_in)
    before=profile(signed_in)
    old=progress(signed_in)
    with running_game() as driver:
        wait(driver,'MainMenu')
        assert identity(driver)[0]==pid
        after=profile(driver)
        for k in ('xp','stars','level'):
            assert after[k]==before[k],k
        assert progress(driver)==old
        print('ST-68 | Sesi, XP, bintang, level dan progress tetap konsisten.')

def test_ST_70_repeat_submit(active_player):
    signed_in = active_player
    writable()
    _,token=identity(signed_in)
    # Independently choose first available option; score correctness is not
    # the target of this idempotency test.
    category=api('/trivia/categories')[1][0]['id']
    q=api(f'/trivia/{category}/quiz',token)[1]
    assert len(q['questions'])==10
    for question in q['questions']:
        options=question['options']
        assert len(options)==4
        time.sleep(0.8)
        code,_=api('/trivia/answer',token,{'category_id':category,
          'session_id':q['session_id'],'question_id':question['id'],
          'selected_option_id':options[0]['id']},allowed=(200,409))
        # 409 may represent a previously answered item in a resumed session;
        # successful first submission below is still mandatory.
    body={'category_id':category,'session_id':q['session_id']}
    _,result=api('/trivia/submit',token,body)
    assert result.get('total_questions')==10
    after=profile(signed_in)
    status,repeat_result=api('/trivia/submit',token,body,allowed=(200,409))
    repeat=profile(signed_in)
    assert (repeat['xp'],repeat['stars'])==(after['xp'],after['stars'])
    print(f'ST-70 | Submit pertama sukses; submit ulang HTTP {status}; XP dan bintang tidak bertambah.')

def test_ST_71_expired_session(active_player):
    signed_in = active_player
    writable()
    pid,token=identity(signed_in)
    api('/logout',token,{},allowed=(200,401))
    api(f'/profile/{pid}',token,allowed=(401,))
    with running_game() as driver:
        wait(driver,'Welcome')
        assert not driver.find_objects(By.NAME,'MainMenu')
    print('ST-71 | Token lama ditolak HTTP 401; aplikasi kembali ke Welcome.')

# Real connection interruption for Windows Unity Editor, not a mocked UI event.
# Explicit opt-in is needed because a firewall rule temporarily blocks Unity.exe.
from contextlib import contextmanager
import subprocess
import uuid
from editor_control import is_editor
from editor_ui_driver import PlayerPrefKeyType

@contextmanager
def unity_network_block():
    if os.name!='nt' or os.environ.get('TOBA_ALLOW_NETWORK_TOGGLE')!='1':
        pytest.skip('Untuk Unity Windows: set TOBA_ALLOW_NETWORK_TOGGLE=1 dan buka PowerShell sebagai Administrator.')
    import ctypes
    if not ctypes.windll.shell32.IsUserAnAdmin():
        pytest.skip('Jalankan PowerShell sebagai Administrator untuk uji koneksi Unity.')
    paths=subprocess.check_output(['powershell','-NoProfile','-Command',
        'Get-Process Unity -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Path -Unique'],
        text=True).splitlines()
    paths=[p.strip() for p in paths if p.strip()]
    if len(paths)!=1:
        pytest.skip('Pastikan satu instalasi Unity Editor sedang terbuka.')
    rule='TOBA-SystemTest-'+uuid.uuid4().hex
    def netsh(*argv):
        proc=subprocess.run(['netsh','advfirewall','firewall',*argv],capture_output=True,text=True)
        assert proc.returncode==0,proc.stdout+proc.stderr
    netsh('add','rule','name='+rule,'dir=out','action=block','program='+paths[0],'enable=no','profile=any')
    def block():
        netsh('set','rule','name='+rule,'new','enable=yes')
        print('Koneksi outbound Unity diblokir sementara.')
    try:
        yield block
    finally:
        netsh('delete','rule','name='+rule)
        print('Koneksi Unity dipulihkan.')

@pytest.mark.skipif(not is_editor(),reason='Gunakan pengujian ADB lama untuk Android.')
def test_ST_69_editor_connection(active_player):
    signed_in = active_player
    writable()
    with unity_network_block() as block:
        block()
        wait_until(lambda: signed_in.find_objects(By.NAME,'OfflineConnectionOverlay'),90)
        print('ST-69 | Overlay koneksi terputus tampil.')
    wait_until(lambda: not signed_in.find_objects(By.NAME,'OfflineConnectionOverlay'),90)
    print('ST-69 | Aplikasi mendeteksi koneksi kembali.')

@pytest.mark.skipif(not is_editor(),reason='Gunakan pengujian ADB lama untuk Android.')
def test_ST_73_editor_queue(active_player):
    signed_in = active_player
    writable()
    from test_more import play
    pid,token=identity(signed_in)
    def queue():
        try:
            raw=signed_in.get_player_pref_key('OfflineSubmitQueueV2',PlayerPrefKeyType.String)
        except RuntimeError as e:
            if 'Pref key missing: OfflineSubmitQueueV2' in str(e):
                return []
            raise
        return json.loads(raw).get('items',[]) if raw else []
    assert not queue(), 'Selesaikan sinkronisasi antrean lama sebelum pengujian.'
    before=profile(signed_in)
    with unity_network_block() as block:
        play(signed_in,'ST-73',10,True,leave_after=10,after_last=block)
        item=wait_until(lambda: next((x for x in queue() if x.get('endpoint')=='/trivia/submit' and x.get('player_id')==pid),None),90)
        payload=json.loads(item['payload'])
        assert payload.get('session_id') and payload.get('category_id')
        offline=profile(signed_in)
        assert (offline['xp'],offline['stars'])==(before['xp'],before['stars'])
        print('ST-73 | Payload hasil Trivia masuk antrean offline.')
    wait_until(lambda: not any(x.get('payload')==item['payload'] for x in queue()),120)
    # A new quiz session is returned only after the previous one has completed
    # (this test runs well within the original session lifetime).
    fresh=api('/trivia/'+str(payload['category_id'])+'/quiz',token)[1]
    assert fresh['session_id']!=payload['session_id']
    after=profile(signed_in)
    assert after['xp']>=before['xp'] and after['stars']>=before['stars']
    print('ST-73 | Antrean terkirim; sesi lama telah selesai di backend.')
