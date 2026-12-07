"""System tests on the installed Android build, with optional backend cross-checks."""
import json
import os
import re
import time
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from pathlib import Path
import pytest
from editor_control import is_editor
from editor_ui_driver import By, PlayerPrefKeyType
from test_game import (ROOT, PACKAGE, adb, capture, wait, signed_in, app, welcome,
                       running_game, login, reach_welcome, logout, credentials, submit_login)

def required(key):
    value = os.environ.get(key, '').strip()
    if not value:
        pytest.skip(f'Prasyarat: isi {key} di game/.env.')
    return value

def writable():
    if os.environ.get('TOBA_TEST_ENVIRONMENT') != '1':
        pytest.skip('Gunakan APK dan database pengujian terisolasi, lalu set TOBA_TEST_ENVIRONMENT=1.')

def api(path, token=None, data=None, allowed=(200,), method=None):
    base = required('TOBA_API_URL').rstrip('/')
    headers = {'Accept': 'application/json'}
    if token:
        headers['Authorization'] = 'Bearer ' + token
    if data is not None:
        headers['Content-Type'] = 'application/json'
    request = Request(base + path, headers=headers, method=method,
                      data=None if data is None else json.dumps(data).encode())
    try:
        with urlopen(request, timeout=20) as response:
            status, raw = response.status, response.read()
    except HTTPError as error:
        status, raw = error.code, error.read()
    assert status in allowed, f'{path} HTTP {status}; diharapkan {allowed}'
    return status, json.loads(raw)

def identity(driver):
    return (int(driver.get_player_pref_key('PlayerID', PlayerPrefKeyType.Int)),
            driver.get_player_pref_key('UserToken', PlayerPrefKeyType.String))

def get(driver, path):
    pid, token = identity(driver)
    return api(path.format(pid=pid), token)[1]

def profile(driver):
    return get(driver, '/profile/{pid}')

def progress(driver):
    return {p['location_id']: p for p in (get(driver, '/player/{pid}/progress') or [])}

def owned(g):
    return sum(bool(x['is_owned']) for x in g['cards'])

def gallery(driver):
    return get(driver, '/player/{pid}/gallery')

def txt(driver, text, timeout=20):
    return driver.wait_for_object(By.TEXT, str(text), timeout=timeout)

def menu(driver, label, screen):
    wait(driver, 'MenuIcon_' + label).tap()
    return wait(driver, screen)

def location(driver):
    rows = api('/locations')[1]
    first = next((r for r in rows if r['level_order'] == 1), None)
    assert first is not None, 'Lokasi budaya pertama tidak ditemukan.'

    node = 'Node_' + str(rows.index(first) + 1)

    menu(driver, 'Jelajah Budaya', 'MapScreen')
    print(f'Memilih lokasi: {first["name"]} ({node})')
    wait(driver, node).tap()
    wait(driver, 'LocationDetail')

def quiz(driver, trivia=False):
    writable()
    if trivia:
        menu(driver, 'Trivia Budaya', 'TriviaMenu')
        categories = api('/trivia/categories')[1]
        is_st35 = 'test_ST_35_' in os.environ.get('PYTEST_CURRENT_TEST', '')
        cat = next(c for c in categories if c['id'] == 5) if is_st35 else categories[0]

        if is_st35:
            wait(driver, 'NextPageButton').tap()
            time.sleep(1)
        wait(driver, 'CategoryCard_' + str(cat['id'])).tap()
        wait(driver, 'TriviaQuiz')
    else:
        location(driver)
        wait(driver, 'BtnMulai').tap()
        wait(driver, 'QuizScreen')

def fixture():
    path = ROOT / 'data_uji.json'
    if not path.exists():
        pytest.skip('Salin data_uji.example.json ke data_uji.json dan isi data bank soal/challenge uji.')
    return json.loads(path.read_text(encoding='utf-8'))

def wait_until(fn, timeout=20):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        value = fn()
        if value:
            return value
        time.sleep(.25)
    pytest.fail('Kondisi yang diharapkan belum teramati sebelum timeout.')

def quiz_bank(trivia):
    bank = fixture().get('trivia' if trivia else 'jelajah', {})
    if not bank:
        pytest.skip('Isi kunci jawaban bank soal uji pada data_uji.json.')
    return bank

def play(driver, case, correct_count, trivia=False, leave_after=None, after_last=None):
    bank = quiz_bank(trivia)
    quiz(driver, trivia)
    prefix = 'Option_' if trivia else 'Opt_'
    seen = []
    for index in range(1, 11):
        txt(driver, f'SOAL {index} / 10')
        options = [wait(driver, prefix + letter) for letter in 'ABCD']
        assert not driver.find_objects(By.NAME, prefix+'E')
        # The answer key is independently supplied from the test question bank,
        # never read from the game object's private correctness flags.
        displayed = [o.get_text() for o in driver.find_objects(By.NAME, 'OptionText')]
        assert len(displayed) == 4 and len(set(displayed)) == 4
        matches = [(q, a) for q,a in bank.items() if driver.find_objects(By.TEXT,q)]
        assert len(matches) == 1, 'Pertanyaan tidak unik atau belum ada pada bank uji.'
        question, answer = matches[0]
        assert question not in seen
        seen.append(question)
        assert displayed.count(answer) == 1
        desired = answer if index <= correct_count else next(x for x in displayed if x != answer)
        # Locate the visible option text itself; Unity routes the click to its button.
        selected = driver.find_objects(By.TEXT, desired)
        assert len(selected) == 1, f'Opsi tidak tersedia: {desired}'
        selected[0].tap()
        txt(driver, 'BENAR!' if index <= correct_count else 'SALAH!', timeout=12)
        if index == 1:
            capture(case+'-feedback')
        if index == 10 and after_last:
            after_last()
        if leave_after == index:
            return seen
    wait(driver, 'TriviaResult' if trivia else 'QuizResult')
    txt(driver, f'{correct_count} / 10 JAWABAN BENAR' if trivia else f'{correct_count} / 10')
    capture(case+'-hasil')
    return seen

def test_ST_07_logout_token_invalid(signed_in):
    pid, token = identity(signed_in)
    writable()
    api(f'/profile/{pid}', token)
    logout(signed_in)
    wait_until(lambda: api(f'/profile/{pid}', token, allowed=(200,401))[0]==401)
    capture('ST-07')

def test_ST_08_two_device_sessions():
    writable()
    user,pin = credentials()
    a=api('/login',data={'username':user,'pin':pin,'device_id':'system-test-device-A'})[1]
    b=api('/login',data={'username':user,'pin':pin,'device_id':'system-test-device-B'})[1]
    assert a['token'] != b['token']
    for x in (a,b):
        api('/profile/'+str(x['id']),x['token'])
    for x in (a,b):
        api('/logout',x['token'],{})
    print('Kedua sesi dengan device_id berbeda tetap aktif (API; bukan dua HP fisik).')

def test_ST_11_main_menu(app):
    signed_in = app

    for _ in range(60):
        if app.find_objects(By.NAME, 'MainMenu'):
            break
        if app.find_objects(By.NAME, 'Welcome'):
            login(app)
            break
        time.sleep(0.5)
    else:
        pytest.fail('Aplikasi tidak mencapai Main Menu atau Welcome.')

    wait(signed_in, 'MainMenu')
    p=profile(signed_in)
    assert p['username'] == credentials()[0], 'Sesi bukan milik akun uji.'
    txt(signed_in,p['name'].strip().upper())
    txt(signed_in,'Level '+str(p['level']))
    character_id = p.get('character_id')
    if character_id is None:
        character = p.get('selected_character')
        if isinstance(character, dict):
            character_id = character.get('id')

    assert character_id in (1, 2), 'ID karakter tidak tersedia dalam respons profil'
    assert int(signed_in.get_player_pref_key('SelectedCharacterID', PlayerPrefKeyType.Int)) == character_id
    fill=signed_in.wait_for_object(By.PATH,'//XPBackground/Fill',timeout=20)
    ratio=fill.get_component_property('UnityEngine.RectTransform','anchorMax','UnityEngine.CoreModule')['x']
    xp_for_next = p.get('xp_for_next', 500)
    xp_progress = p.get('xp_progress')
    if xp_progress is None:
        xp_progress = p['xp'] % xp_for_next

    expected_ratio = xp_progress / xp_for_next
    assert abs(float(ratio) - expected_ratio) < .02, (
        f'XP UI={ratio}, expected={expected_ratio}'
    )

    print(f'ST-11 | Nama: {p["name"]}')
    print(f'ST-11 | Level: {p["level"]}')
    print(f'ST-11 | Character ID: {character_id}')
    print(f'ST-11 | XP: {xp_progress}/{xp_for_next}')
    print('ST-11 | Informasi pemain sesuai data backend.')
    capture('ST-11')

def test_ST_13_location(signed_in):
    first = next(r for r in api('/locations')[1]
                 if r['level_order'] == 1)

    detail = api(f"/locations/{first['id']}/detail")[1]

    location(signed_in)

    wait(signed_in, 'LocationDetail')
    wait(signed_in, 'LocationBoardHeader')
    txt(signed_in, detail['description'].strip())
    wait(signed_in, 'FactCard')
    txt(signed_in, 'FAKTA MENARIK')

    matched_fact = None

    for _ in range(25):
        response = api(f"/locations/{first['id']}/fact")[1]
        fact = response.get('fact') or {}
        content = fact.get('fact', '').strip()

        if content and signed_in.find_objects(By.TEXT, content):
            matched_fact = content
            break

        time.sleep(0.5)

    assert matched_fact, 'Fakta budaya tidak cocok dengan data backend.'

    print(f'ST-13 | Lokasi: {detail["name"]}')
    print('ST-13 | Halaman detail berhasil dibuka.')
    print('ST-13 | Deskripsi sesuai data backend.')
    print('ST-13 | Fakta budaya: ' + matched_fact)
    print('ST-13 | Validasi informasi lokasi berhasil.')

    capture('ST-13')


def test_ST_14_quiz_count(signed_in):
    quiz(signed_in)
    txt(signed_in,'SOAL 1 / 10')
    for x in 'ABCD': wait(signed_in,'Opt_'+x)
    capture('ST-14')

def test_ST_15_options(signed_in):
    bank = quiz_bank(False)
    quiz(signed_in)

    current = wait_until(lambda: next(
        (i for i in range(1, 11)
         if signed_in.find_objects(By.TEXT, f'SOAL {i} / 10')),
        None
    ))

    print(f'ST-15 | Soal aktif: {current}/10')

    for letter in 'ABCD':
        wait(signed_in, 'Opt_' + letter)

    assert not signed_in.find_objects(By.NAME, 'Opt_E')

    displayed = [
        o.get_text()
        for o in signed_in.find_objects(By.NAME, 'OptionText')
    ]

    assert len(displayed) == 4
    assert len(set(displayed)) == 4

    matches = [
        (q, a) for q, a in bank.items()
        if signed_in.find_objects(By.TEXT, q)
    ]

    assert len(matches) == 1, 'Soal tidak ditemukan dalam bank referensi.'

    question, answer = matches[0]
    assert displayed.count(answer) == 1

    print('ST-15 | Pertanyaan: ' + question)
    print('ST-15 | Empat opsi jawaban tersedia.')
    print('ST-15 | Jawaban yang dipilih: ' + answer)

    txt(signed_in, answer).tap()
    txt(signed_in, 'BENAR!', timeout=12)

    print('ST-15 | Feedback BENAR! berhasil ditampilkan.')
    capture('ST-15')


def test_ST_16_quiz_result(signed_in):
    play(signed_in,'ST-16',6)

def first_ids():
    rows = api('/locations')[1]
    first = next(r for r in rows if r['level_order'] == 1)
    second = next(r for r in rows if r['level_order'] == 2)

    print(f'Lokasi pertama: {first["name"]}, ID={first["id"]}')
    print(f'Lokasi berikutnya: {second["name"]}, ID={second["id"]}')

    return first['id'], second['id']


def test_ST_17_pass(signed_in):
    one,two=first_ids()
    before=progress(signed_in)
    if before.get(one,{}).get('is_completed'): pytest.skip('Gunakan akun belum lulus lokasi pertama.')
    play(signed_in,'ST-17',6)
    txt(signed_in,'LUAR BIASA!')
    wait_until(lambda: progress(signed_in).get(one,{}).get('is_completed'))
    assert progress(signed_in)[two]['is_unlocked']

def test_ST_18_fail(signed_in):
    one,two=first_ids()
    before=progress(signed_in)
    if before.get(one,{}).get('is_completed') or before.get(two,{}).get('is_unlocked'):
        pytest.skip('Gunakan akun baru yang lokasi keduanya terkunci.')
    play(signed_in,'ST-18',5)
    txt(signed_in,'BELUM LULUS')
    assert not progress(signed_in).get(one,{}).get('is_completed',False)
    assert not progress(signed_in).get(two,{}).get('is_unlocked',False)

def test_ST_19_replay():
    with running_game() as driver:
        reach_welcome(driver)
        login(driver)

        one, _ = first_ids()

        if not progress(driver).get(one, {}).get('is_completed'):
            print('ST-19 | Persiapan: menyelesaikan lokasi pertama.')
            play(driver, 'ST-19-setup', 10)

            wait_until(lambda:
                progress(driver).get(one, {}).get('is_completed'))

        before = profile(driver)

        print('ST-19 | XP awal:', before['xp'])
        print('ST-19 | Bintang awal:', before['stars'])

    with running_game() as driver:
        reach_welcome(driver)
        login(driver)

        assert progress(driver).get(one, {}).get('is_completed')

        print('ST-19 | Memulai replay IT Del.')
        play(driver, 'ST-19', 10)

        time.sleep(3)
        after = profile(driver)

        print('ST-19 | XP setelah replay:', after['xp'])
        print('ST-19 | Bintang setelah replay:', after['stars'])

        assert after['xp'] == before['xp'], 'XP diberikan kembali.'
        assert after['stars'] == before['stars'], 'Bintang diberikan kembali.'
        assert progress(driver).get(one, {}).get('is_completed')

        print('ST-19 | Replay berhasil tanpa reward tambahan.')
        capture('ST-19')


def test_ST_20_categories(signed_in):
    cats=api('/trivia/categories')[1]
    assert len(cats)==5
    menu(signed_in,'Trivia Budaya','TriviaMenu')
    ids=set()
    for page in range(2):
        wait_until(lambda: any(signed_in.find_objects(By.NAME,'CategoryCard_'+str(c['id'])) for c in cats))
        for c in cats:
            if signed_in.find_objects(By.NAME,'CategoryCard_'+str(c['id'])): ids.add(c['id'])
        capture(f'ST-20-page-{page+1}')
        if page==0:
            wait(signed_in,'NextPageButton').tap()
            time.sleep(1)
    assert ids=={c['id'] for c in cats}

def test_ST_21_trivia_count(signed_in):
    quiz(signed_in,True)
    txt(signed_in,'SOAL 1 / 10')
    for x in 'ABCD': wait(signed_in,'Option_'+x)
    capture('ST-21')

def test_ST_22_trivia_feedback(signed_in):
    bank = quiz_bank(True)
    quiz(signed_in, True)

    current = wait_until(lambda: next(
        (i for i in range(1, 11)
         if signed_in.find_objects(By.TEXT, f'SOAL {i} / 10')),
        None
    ))

    print(f'ST-22 | Soal aktif: {current}/10')

    for letter in 'ABCD':
        wait(signed_in, 'Option_' + letter)

    assert not signed_in.find_objects(By.NAME, 'Option_E')

    displayed = [
        o.get_text()
        for o in signed_in.find_objects(By.NAME, 'OptionText')
    ]

    assert len(displayed) == 4
    assert len(set(displayed)) == 4

    matches = [
        (q, a) for q, a in bank.items()
        if signed_in.find_objects(By.TEXT, q)
    ]

    assert len(matches) == 1, 'Soal tidak ditemukan dalam bank referensi.'

    question, answer = matches[0]
    assert displayed.count(answer) == 1

    print('ST-22 | Pertanyaan: ' + question)
    print('ST-22 | Empat opsi jawaban tersedia.')
    print('ST-22 | Jawaban yang dipilih: ' + answer)

    txt(signed_in, answer).tap()
    txt(signed_in, 'BENAR!', timeout=12)

    print('ST-22 | Feedback BENAR! berhasil ditampilkan.')
    capture('ST-22')


def test_ST_23_trivia_result(signed_in):
    play(signed_in,'ST-23',8,True)

def test_ST_24_trivia_replay(signed_in):
    play(signed_in,'ST-24-awal',5,True)
    time.sleep(2)
    before=profile(signed_in)
    # Relaunch through the actual app with an existing session.
    with running_game() as second:
        wait(second,'MainMenu')
        play(second,'ST-24-ulang',10,True)
        time.sleep(2)
        after=profile(second)
        assert after['xp']==before['xp']
        assert after['stars']>=before['stars']

def test_ST_25_create_room(signed_in):
    writable()
    menu(signed_in,'Battle Quiz','BattleMenu')
    wait(signed_in,'BtnCreateRoom').tap()
    wait(signed_in,'BattleWaiting')
    box=signed_in.wait_for_object(By.PATH,'//CodeBox/Text_UI',timeout=20)
    code=box.get_text()
    assert re.fullmatch(r'[A-Z0-9]{4,12}',code), 'Kode room tidak valid.'
    capture('ST-25')
    wait(signed_in,'BtnCancel').tap()

def test_ST_34_reward(signed_in):
    before=profile(signed_in)
    play(signed_in,'ST-34',10,True)
    after=wait_until(lambda: (p if (p:=profile(signed_in))['xp']>before['xp'] else None))
    assert after['xp']-before['xp']==100

def test_ST_35_level(signed_in):
    before = profile(signed_in)

    assert before['xp'] == 400
    assert before['level'] == 1

    print('ST-35 | XP awal: 400')
    print('ST-35 | Level awal: 1')

    play(signed_in, 'ST-35', 10, True)

    after = wait_until(
        lambda: (p if (p := profile(signed_in))['level'] > before['level'] else None)
    )

    assert after['xp'] == 500
    assert after['level'] == 2
    assert after['xp'] - before['xp'] == 100

    print('ST-35 | XP akhir: 500')
    print('ST-35 | Level akhir: 2')
    print('ST-35 | Kenaikan level berhasil.')


def test_ST_36_title(signed_in):
    writable()
    pid, token = identity(signed_in)
    bank = quiz_bank(False)

    before = profile(signed_in)
    assert before['level'] < 5
    assert before['title_name'] == 'Wisatawan'

    print('ST-36 | XP awal:', before['xp'])
    print('ST-36 | Title awal:', before['title_name'])

    locations = sorted(
        [x for x in api('/locations')[1]
         if 1 <= x['level_order'] <= 10 and x['is_active']],
        key=lambda x: x['level_order']
    )

    for loc in locations:
        current = profile(signed_in)
        if current['level'] >= 5:
            break

        lid = loc['id']
        if progress(signed_in).get(lid, {}).get('is_completed'):
            continue

        quiz_data = api(f'/locations/{lid}/quiz', token)[1]
        session = quiz_data['session_id']

        assert len(quiz_data['questions']) == 10

        for q in quiz_data['questions']:
            answer = bank[q['question']]
            options = [
                o for o in q['options']
                if o['option_text'] == answer
            ]
            assert len(options) == 1

            result = api('/locations/answer', token, {
                'session_id': session,
                'location_id': lid,
                'question_id': q['id'],
                'selected_option_id': options[0]['id']
            })[1]

            assert result['is_correct'] is True
            time.sleep(2)

        api('/locations/submit', token, {
            'session_id': session,
            'location_id': lid
        })

        current = profile(signed_in)
        print('ST-36 | Lokasi:', loc['name'])
        print('ST-36 | Total XP:', current['xp'])
        print('ST-36 | Level:', current['level'])
        print('ST-36 | Title:', current['title_name'])

    after = profile(signed_in)

    assert after['xp'] >= 2000
    assert after['level'] == 5
    assert after['title_name'] == 'Penjelajah Toba'

    with running_game() as driver:
        reach_welcome(driver)
        login(driver)
        menu(driver, 'Profil', 'ProfileScreen')
        txt(driver, 'Penjelajah Toba')

    print('ST-36 | Title baru tampil pada halaman Profil.')
    print('ST-36 | Perubahan title berhasil divalidasi.')


def test_ST_37_character_change(signed_in):
    writable()
    p=profile(signed_in)
    if p['level']!=5: pytest.skip('Siapkan akun Level 5.')
    menu(signed_in,'Profil','ProfileScreen')
    wait(signed_in,'BtnGantiKarakter').tap()
    wait(signed_in,'CharSelect')
    capture('ST-37')

def test_ST_38_profile(signed_in):
    p = profile(signed_in)
    menu(signed_in, 'Profil', 'ProfileScreen')

    xp_progress = p.get('xp_progress', p['xp'] % 500)
    xp_for_next = p.get('xp_for_next', 500)

    txt(signed_in, p['name'].upper())
    txt(signed_in, '@' + p['username'])
    txt(signed_in, p['title_name'])
    txt(signed_in, 'Level ' + str(p['level']))
    txt(signed_in, f"{xp_progress} / {xp_for_next} XP")

    print('ST-38 | Nama:', p['name'])
    print('ST-38 | Username:', p['username'])
    print('ST-38 | Title:', p['title_name'])
    print('ST-38 | Level:', p['level'])
    print('ST-38 | Total XP:', p['xp'])

    character_id = p.get('character_id')
    if character_id is None:
        character_id = p['selected_character']['id']

    actual_character = int(signed_in.get_player_pref_key(
        'SelectedCharacterID', PlayerPrefKeyType.Int
    ))

    assert actual_character == character_id
    print('ST-38 | Character ID:', actual_character)

    star_text = '<color=#D6A84B><sprite name="star" tint=1></color> ' + str(p['stars'])
    txt(signed_in, star_text)
    print('ST-38 | Bintang:', p['stars'])

    stats = {
        'Lokasi': p.get('location_done', p.get('completed_locations')),
        'Achievement': p['achievement_count'],
        'Kartu': p['gallery_count']
    }

    for label, expected in stats.items():
        objects = signed_in.find_objects(
            By.PATH, '//StatsCard/Stat_' + label + '/Text_UI'
        )

        assert len(objects) == 2, f'Komponen statistik {label} tidak lengkap.'

        values = [obj.get_text() for obj in objects]

        assert label in values
        assert str(expected) in values

        print(f'ST-38 | {label}: {expected} - PASS')

    fill = wait(signed_in, 'XPFill')
    anchor = fill.get_component_property(
        'UnityEngine.RectTransform', 'anchorMax', 'UnityEngine.CoreModule'
    )

    expected_ratio = xp_progress / xp_for_next

    assert abs(float(anchor['x']) - expected_ratio) < 0.02

    print('ST-38 | Progress bar XP sesuai data backend.')
    print('ST-38 | Seluruh informasi profil sesuai data backend.')


def test_ST_39_gallery(signed_in):
    writable()
    pid, token = identity(signed_in)
    one, _ = first_ids()

    before = gallery(signed_in)
    assert not progress(signed_in).get(one, {}).get('is_completed')

    print('ST-39 | Jumlah kartu awal:', owned(before))

    bank = quiz_bank(False)
    quiz_data = api(f'/locations/{one}/quiz', token)[1]
    session = quiz_data['session_id']

    assert len(quiz_data['questions']) == 10

    for index, q in enumerate(quiz_data['questions'], 1):
        answer = bank[q['question']]
        options = [
            o for o in q['options']
            if o['option_text'] == answer
        ]

        assert len(options) == 1

        result = api('/locations/answer', token, {
            'session_id': session,
            'location_id': one,
            'question_id': q['id'],
            'selected_option_id': options[0]['id']
        })[1]

        print(f'ST-39 | Soal {index}/10 diproses.')
        time.sleep(1.5)

    result = api('/locations/submit', token, {
        'session_id': session,
        'location_id': one
    })[1]

    print('ST-39 | Jawaban benar:', result['correct_count'])
    assert result['correct_count'] >= 6

    assert progress(signed_in).get(one, {}).get('is_completed')

    after = wait_until(
        lambda: (g if owned(g := gallery(signed_in)) >= owned(before) + 2 else None)
    )

    assert owned(after) == owned(before) + 2

    print('ST-39 | Jumlah kartu akhir:', owned(after))
    print('ST-39 | Dua kartu Gallery berhasil terbuka.')


def test_ST_42_leaderboard(signed_in):
    rows=api('/leaderboard')[1]
    assert rows and [r['rank'] for r in rows]==list(range(1,len(rows)+1))
    menu(signed_in,'Leaderboard','LeaderboardScreen')
    txt(signed_in,rows[0]['name'])
    capture('ST-42')

def test_ST_43_active_challenge(signed_in):
    writable()
    data=get(signed_in,'/challenge/active')
    if not data['has_challenge'] or data['is_completed']: pytest.skip('Publikasikan satu challenge aktif dan belum selesai.')
    wait(signed_in,'FloatingChallengeBtn')
    capture('ST-43')

def test_ST_44_start_challenge(signed_in):
    writable()
    data=get(signed_in,'/challenge/active')
    if not data['has_challenge'] or data['is_completed']: pytest.skip('Siapkan challenge aktif.')
    assert data['challenge']['session_id']==data['session']['session_id']
    wait(signed_in,'FloatingChallengeBtn').tap()
    wait(signed_in,CHALLENGE_SCREENS[data['challenge']['game_type']])
    capture('ST-44')

CHALLENGE_SCREENS={'MATCHING':'ChallengeMatching','GUESS_IMAGE':'ChallengeGuessImage','WORD_ARRANGE':'ChallengeWordArrange','MEMORY_CARD':'ChallengeMemoryCard','ORDER':'ChallengeOrder','CATEGORIZE':'ChallengeCategorize'}

@pytest.mark.parametrize('case,mode',[(45,'MATCHING'),(46,'GUESS_IMAGE'),(47,'WORD_ARRANGE'),(48,'MEMORY_CARD'),(49,'ORDER'),(50,'CATEGORIZE')],ids=[f'ST-{i}' for i in range(45,51)])
def test_challenge_modes(signed_in,case,mode):
    writable()
    data=get(signed_in,'/challenge/active')
    if not data.get('challenge') or data['challenge']['game_type']!=mode or data['is_completed']:
        pytest.skip('Publikasikan challenge '+mode+' dan gunakan akun tanpa sesi lama.')
    actions=fixture().get('challenge_actions',{}).get(mode)
    if not actions and mode not in ('MEMORY_CARD', 'ORDER'): pytest.skip('Isi urutan selector konten challenge uji di data_uji.json.')
    before=profile(signed_in)
    wait(signed_in,'FloatingChallengeBtn').tap()
    wait(signed_in,CHALLENGE_SCREENS[mode])
    if mode == 'MEMORY_CARD':
        remaining = list(range(4))
        pairs = 0

        while remaining:
            first = remaining[0]
            found = False

            for second in remaining[1:]:
                wait(signed_in, f'Card_{first}').tap()
                wait(signed_in, f'Card_{second}').tap()
                time.sleep(1.1)

                if len(remaining) == 2:
                    found = True
                else:
                    found = bool(signed_in.find_objects(
                        By.PATH, f'Card_{first}/Front'
                    )) and bool(signed_in.find_objects(
                        By.PATH, f'Card_{second}/Front'
                    ))

                if found:
                    remaining.remove(first)
                    remaining.remove(second)
                    pairs += 1
                    print(f'ST-48 | Pasangan {pairs}/2 ditemukan.')
                    break

            assert found, 'Pasangan kartu tidak ditemukan.'

        print('ST-48 | Seluruh pasangan berhasil diproses.')

    if mode == 'ORDER':
        expected = ['Sada', 'Dua', 'Tolu']

        def read_order():
            current = []
            for j in range(len(expected)):
                objects = signed_in.find_objects(
                    By.PATH, f'Item_{j}/Text_UI'
                )
                values = [obj.get_text() for obj in objects]
                labels = [v for v in values if v in expected]

                assert len(labels) == 1, f'Item {j}: {values}'
                current.append(labels[0])

            return current

        print(f'ST-49 | Urutan awal: {read_order()}')

        for i, label in enumerate(expected):
            current = read_order()
            pos = current.index(label)

            if pos != i:
                wait(signed_in, f'Item_{pos}').tap()
                wait(signed_in, f'Item_{i}').tap()
                time.sleep(0.5)

            print(f'ST-49 | Posisi {i+1}: {label}')

        assert read_order() == expected
        print('ST-49 | Urutan jawaban sudah benar.')

        wait(signed_in, 'BtnCek').tap()

    for action in ([] if mode in ('MEMORY_CARD', 'ORDER') else actions):
        (txt(signed_in,action['tap_text']) if 'tap_text' in action else wait(signed_in,action['tap'])).tap()
        time.sleep(float(action.get('wait',.4)))
    wait_until(lambda: get(signed_in,'/challenge/active').get('is_completed'))
    after=profile(signed_in)
    assert after['xp']-before['xp']==data['challenge']['reward_xp']
    assert after['stars']-before['stars']==data['challenge']['reward_stars']
    capture(f'ST-{case}')

def test_ST_52_resume(signed_in):
    writable()
    data=get(signed_in,'/challenge/active')
    if not data.get('session'): pytest.skip('Siapkan challenge belum selesai.')
    with running_game() as driver:
        wait(driver,'MainMenu')
        after=get(driver,'/challenge/active')
        assert after['session']['session_id']==data['session']['session_id']
        assert after['session']['expires_at']==data['session']['expires_at']
        wait(driver,'FloatingChallengeBtn').tap()
        wait(driver,CHALLENGE_SCREENS[after['challenge']['game_type']])
        capture('ST-52')

def test_ST_68_persistence(signed_in):
    before=profile(signed_in)
    old=progress(signed_in)
    if not old or not any(x['is_completed'] for x in old.values()): pytest.skip('Gunakan akun dengan lokasi sudah selesai.')
    with running_game() as driver:
        wait(driver,'MainMenu')
        after=profile(driver)
        assert after['xp']==before['xp'] and after['stars']==before['stars']
        assert progress(driver)==old
        menu(driver,'Profil','ProfileScreen')
        txt(driver,'Level '+str(after['level']))
        capture('ST-68')

def api_login(user,pin,device):
    writable()
    return api('/login',data={'username':user,'pin':pin,'device_id':device})[1]

@pytest.fixture
def players():
    a=api_login(*credentials(),'system-test-A')
    b=api_login(required('TOBA_PLAYER2_USER'), required('TOBA_PLAYER2_PIN'),'system-test-B')
    assert a['id']!=b['id']
    return a,b

def post_as(p,path,**params):
    status_code,result=api(path,p['token'],{'player_id':p['id'],**params},allowed=(200,202))
    print(f'{path} HTTP {status_code}', {k:result[k] for k in ('status','room_id','host_score','guest_score','winner_id','is_correct','total_questions','is_bot') if k in result})
    return result

def status(p,room):
    return api('/battle/status/'+room['room_code'],p['token'])[1]

def room_pair(players):
    a,b=players
    room=post_as(a,'/battle/create')
    assert room['status']=='WAITING', 'Siapkan akun tanpa room aktif.'
    joined=post_as(b,'/battle/join',room_code=room['room_code'])
    assert joined['room_id']==room['room_id'] and joined['status']=='PLAYING'
    return room

def test_ST_26_join(players):
    room=room_pair(players)
    assert status(players[0],room)['guest_player_id']==players[1]['id']
    post_as(players[1],'/battle/disconnect',room_id=room['room_id'])

def test_ST_27_matchmake(players):
    a,b=players
    post_as(a,'/battle/matchmake')
    post_as(b,'/battle/matchmake')
    results=[api('/battle/matchmake/check/'+str(p['id']),p['token'])[1] for p in players]
    assert all(r['status']=='MATCHED' and not r['is_bot'] for r in results)
    assert results[0]['room_id']==results[1]['room_id']
    post_as(b,'/battle/disconnect',room_id=results[0]['room_id'])

def test_ST_28_both_questions(players):
    room=room_pair(players)
    a,b=[status(p,room) for p in players]
    assert len(a['questions'])==len(b['questions'])==10
    assert {q['id'] for q in a['questions']}=={q['id'] for q in b['questions']}
    post_as(players[1],'/battle/disconnect',room_id=room['room_id'])

def battle_bank():
    b=fixture().get('battle',{})
    if not b: pytest.skip('Isi bank jawaban Battle pada data_uji.json.')
    return b

def battle_answer(p,room,q,bank,correct):
    answer=bank.get(q['question'])
    assert answer is not None,'Bank soal uji belum lengkap.'
    choices=[o for o in q['options'] if (o['option_text']==answer)==correct]
    assert choices
    return post_as(p,'/battle/answer',room_id=room['room_id'],question_id=q['id'],
                   selected_option_id=choices[0]['id'],answer_time_ms=1000)

def test_ST_29_battle_validation(players):
    bank = battle_bank()
    room = room_pair(players)
    a, b = players

    try:
        qa = status(a, room)['questions'][0]
        qb = status(b, room)['questions'][0]

        assert qa['id'] == qb['id']

        r1 = battle_answer(a, room, qa, bank, True)
        assert r1['is_correct'] is True
        assert r1['host_score'] == 1
        print('ST-29 | Validasi jawaban benar: PASS')

        r2 = battle_answer(b, room, qb, bank, False)
        assert r2['is_correct'] is False
        assert r2['guest_score'] == 0
        print('ST-29 | Validasi jawaban salah: PASS')

        result = status(a, room)
        assert result['host_score'] == 1
        assert result['guest_score'] == 0

        print('ST-29 | Validasi skor: PASS')
        print('ST-29 | Penilaian jawaban backend berhasil.')

    finally:
        post_as(b, '/battle/disconnect', room_id=room['room_id'])


def test_ST_30_battle_sync(players):
    from websocket import create_connection
    from urllib.parse import urlsplit, urlunsplit
    from contextlib import ExitStack

    bank = battle_bank()
    room = room_pair(players)
    a, b = players

    base = urlsplit(required('TOBA_API_URL'))
    scheme = 'wss' if base.scheme == 'https' else 'ws'
    url = urlunsplit((
        scheme,
        base.netloc,
        '/ws/battle/' + room['room_code'],
        '',
        ''
    ))

    def receive(ws, expected):
        deadline = time.monotonic() + 10
        while time.monotonic() < deadline:
            ws.settimeout(max(0.1, deadline - time.monotonic()))
            msg = json.loads(ws.recv())
            if msg.get('type') == 'ERROR':
                pytest.fail(str(msg))
            if msg.get('type') == expected:
                return msg.get('payload', {})
        pytest.fail('Event WebSocket tidak diterima: ' + expected)

    with ExitStack() as stack:

        try:
            wa = create_connection(
                url,
                header=['Authorization: Bearer ' + a['token']],
                timeout=10
            )
            stack.callback(wa.close)
            print('ST-30 | WebSocket pemain pertama terhubung.')

            wb = create_connection(
                url,
                header=['Authorization: Bearer ' + b['token']],
                timeout=10
            )
            stack.callback(wb.close)
            print('ST-30 | WebSocket pemain kedua terhubung.')

            receive(wa, 'START')
            receive(wb, 'START')
            print('ST-30 | Kedua pemain menerima event START.')

            q = status(a, room)['questions'][0]

            started = time.monotonic()
            r = battle_answer(a, room, q, bank, True)
            assert r['is_correct'] is True

            sa = receive(wa, 'SCORE_UPDATE')
            sb = receive(wb, 'SCORE_UPDATE')

            for score in (sa, sb):
                assert score['host_score'] == 1
                assert score['guest_score'] == 0
                assert score['room_code'] == room['room_code']

            elapsed = time.monotonic() - started
            print('ST-30 | Pemain pertama menerima SCORE_UPDATE.')
            print('ST-30 | Pemain kedua menerima SCORE_UPDATE.')
            print('ST-30 | Skor kedua client sinkron: 1 - 0.')
            print(f'ST-30 | Waktu penerimaan: {elapsed:.3f} detik.')
            print('ST-30 | Sinkronisasi realtime berhasil.')

        finally:
            post_as(b, '/battle/disconnect', room_id=room['room_id'])


def test_ST_31_battle_winner(players):
    bank=battle_bank()
    room=room_pair(players)
    for p,correct in zip(players,(True,False)):
        for q in status(p,room)['questions']:
            assert battle_answer(p,room,q,bank,correct)['is_correct']==correct
    post_as(players[0],'/battle/finish',room_id=room['room_id'])
    r=post_as(players[1],'/battle/finish',room_id=room['room_id'])
    assert (r['host_score'],r['guest_score'])==(10,0)
    assert r['status']=='FINISHED' and r['winner_id']==players[0]['id']

def test_ST_32_disconnect(players):
    from websocket import create_connection
    from urllib.parse import urlsplit, urlunsplit
    from contextlib import ExitStack

    a, b = players

    room = room_pair(players)
    post_as(b, '/battle/disconnect', room_id=room['room_id'])

    r = status(a, room)
    assert r['status'] == 'FINISHED'
    assert r['winner_id'] == a['id']
    print('ST-32 | Validasi disconnect melalui API: PASS')

    room = room_pair(players)

    base = urlsplit(required('TOBA_API_URL'))
    url = urlunsplit((
        'wss' if base.scheme == 'https' else 'ws',
        base.netloc,
        '/ws/battle/' + room['room_code'],
        '',
        ''
    ))

    def receive(ws, expected):
        deadline = time.monotonic() + 15
        while time.monotonic() < deadline:
            ws.settimeout(max(0.1, deadline - time.monotonic()))
            msg = json.loads(ws.recv())

            if msg.get('type') == 'ERROR':
                pytest.fail(str(msg))

            if msg.get('type') == expected:
                return msg.get('payload', {})

        pytest.fail('Event tidak diterima: ' + expected)

    with ExitStack() as stack:
        wa = create_connection(
            url,
            header=['Authorization: Bearer ' + a['token']],
            timeout=10
        )
        stack.callback(wa.close)

        wb = create_connection(
            url,
            header=['Authorization: Bearer ' + b['token']],
            timeout=10
        )
        stack.callback(wb.close)

        receive(wa, 'START')
        receive(wb, 'START')
        print('ST-32 | Kedua pemain terhubung melalui WebSocket.')

        wb.shutdown()
        print('ST-32 | Koneksi pemain kedua diputus.')

        event = receive(wa, 'DISCONNECT')

        assert event['player_id'] == b['id']
        assert event['winner_id'] == a['id']

        print('ST-32 | Pemain pertama menerima event DISCONNECT.')

        r = status(a, room)
        assert r['status'] == 'FINISHED'
        assert r['winner_id'] == a['id']

        print('ST-32 | Status pertandingan: FINISHED')
        print('ST-32 | Pemain pertama ditetapkan sebagai pemenang.')
        print('ST-32 | Seluruh validasi disconnect berhasil.')


def test_ST_33_bot():
    bank = battle_bank()
    p = api_login(*credentials(), 'system-test-bot')

    room = post_as(p, '/battle/matchmake')

    if room['status'] == 'SEARCHING':
        print('ST-33 | Menunggu matchmaking Bot selama 32 detik.')
        time.sleep(32)
        room = post_as(p, '/battle/matchmake')

    assert room['status'] == 'MATCHED'
    assert room['is_bot'] is True

    print('ST-33 | Matchmaking Bot berhasil.')
    print('ST-33 | Room ID:', room['room_id'])

    questions = status(p, room)['questions']
    assert len(questions) == 10

    print('ST-33 | Sepuluh soal berhasil diterima.')

    for index, q in enumerate(questions, 1):
        result = battle_answer(p, room, q, bank, True)
        assert result['is_correct'] is True
        print(f'ST-33 | Soal {index}/10 berhasil dijawab.')
        time.sleep(1)

    deadline = time.monotonic() + 120

    while True:
        r = post_as(p, '/battle/finish', room_id=room['room_id'])

        if r['status'] == 'FINISHED':
            break

        assert r['status'] == 'WAITING_OPPONENT'
        assert time.monotonic() < deadline, 'Bot belum menyelesaikan pertandingan.'
        time.sleep(5)

    assert r['host_score'] == 10
    assert 0 <= r['guest_score'] <= 10

    if r['guest_score'] < r['host_score']:
        assert r['winner_id'] == p['id']

    print('ST-33 | Skor pemain:', r['host_score'])
    print('ST-33 | Skor Bot:', r['guest_score'])
    print('ST-33 | Status pertandingan: FINISHED')
    print('ST-33 | Battle melawan Bot berhasil diselesaikan.')


def test_ST_40_achievement(signed_in):
    writable()
    achievement_id = fixture()['achievement_id']
    pid, token = identity(signed_in)
    one, _ = first_ids()

    before = get(signed_in, '/player/{pid}/achievements')['achievements']

    assert achievement_id not in [
        a['achievement_id'] for a in before
    ], 'Achievement sudah diperoleh.'

    print('ST-40 | Achievement awal: belum diperoleh.')

    bank = quiz_bank(False)
    quiz_data = api(f'/locations/{one}/quiz', token)[1]
    session = quiz_data['session_id']

    assert len(quiz_data['questions']) == 10

    answered = {
        a['question_id']: a
        for a in (quiz_data.get('answered_questions') or [])
    }

    print('ST-40 | Soal yang sudah dijawab:', len(answered))

    for index, q in enumerate(quiz_data['questions'], 1):
        if q['id'] in answered:
            print(f'ST-40 | Soal {index}/10 sudah tersimpan.')
            continue

        answer = bank[q['question']]
        options = [
            o for o in q['options']
            if o['option_text'] == answer
        ]
        assert len(options) == 1

        api('/locations/answer', token, {
            'session_id': session,
            'location_id': one,
            'question_id': q['id'],
            'selected_option_id': options[0]['id']
        })

        print(f'ST-40 | Soal {index}/10 diproses.')
        time.sleep(0.2)

    result = api('/locations/submit', token, {
        'session_id': session,
        'location_id': one
    })[1]

    assert result['correct_count'] >= 6
    print('ST-40 | Jawaban benar:', result['correct_count'])

    assert progress(signed_in).get(one, {}).get('is_completed')

    after = get(signed_in, '/player/{pid}/achievements')['achievements']

    unlocked = [
        a for a in after
        if a['achievement_id'] == achievement_id
    ]

    assert len(unlocked) == 1
    assert not unlocked[0]['claimed']

    print('ST-40 | Persyaratan Achievement terpenuhi.')
    print('ST-40 | Achievement ID:', achievement_id)
    print('ST-40 | Achievement berhasil terbuka.')
    print('ST-40 | Reward belum diklaim.')


def test_ST_41_claim(signed_in):
    writable()

    rows = get(signed_in, '/player/{pid}/achievements')['achievements']
    candidates = [r for r in rows if not r['claimed']]

    if not candidates:
        pytest.skip('Tidak ada Achievement yang belum diklaim.')

    entry = candidates[0]
    pid, token = identity(signed_in)
    aid = entry['achievement_id']

    before = profile(signed_in)

    print('ST-41 | Achievement ID:', aid)
    print('ST-41 | XP awal:', before['xp'])
    print('ST-41 | Bintang awal:', before['stars'])

    data = {
        'player_id': pid,
        'achievement_id': aid
    }

    result = api('/player/achievement/claim', token, data)[1]
    after = profile(signed_in)

    assert after['xp'] - before['xp'] == result['reward_xp']
    assert after['stars'] - before['stars'] == result['reward_stars']

    rows = get(signed_in, '/player/{pid}/achievements')['achievements']
    claimed = next(r for r in rows if r['achievement_id'] == aid)

    assert claimed['claimed'] is True

    print('ST-41 | Reward XP:', result['reward_xp'])
    print('ST-41 | Reward bintang:', result['reward_stars'])
    print('ST-41 | Status Achievement: CLAIMED')

    api('/player/achievement/claim', token, data)

    repeat = profile(signed_in)

    assert repeat['xp'] == after['xp']
    assert repeat['stars'] == after['stars']

    print('ST-41 | Klaim pertama berhasil.')
    print('ST-41 | Klaim kedua tidak memberikan reward tambahan.')
    print('ST-41 | Pencegahan klaim ganda berhasil.')


def test_ST_51_challenge_score(signed_in):
    writable()
    data=get(signed_in,'/challenge/active')
    if not data.get('session'): pytest.skip('Siapkan challenge aktif belum selesai.')
    ch=data['challenge']
    answers=fixture().get('challenge_answers',{}).get(ch['game_type'])
    if not answers: pytest.skip('Isi challenge_answers sesuai format pengiriman game pada data_uji.json.')
    before=profile(signed_in)
    _,token=identity(signed_in)
    r=api('/challenge/submit',token,{'session_id':ch['session_id'],'answers_json':json.dumps(answers)})[1]
    assert r['score_percent']==100
    after=profile(signed_in)
    assert after['xp']-before['xp']==r['reward_xp']
    assert after['stars']-before['stars']==r['reward_stars']

def test_ST_70_duplicate_submit(signed_in):
    writable()
    bank=quiz_bank(True)
    _,token=identity(signed_in)
    category=api('/trivia/categories')[1][0]['id']
    q=api(f'/trivia/{category}/quiz',token)[1]
    assert len(q['questions'])==10
    if q.get('answered_questions'): pytest.skip('Selesaikan sesi kuis sebelumnya pada akun uji.')
    for question in q['questions']:
        correct=bank.get(question['question'])
        options=[o for o in question['options'] if o['option_text']==correct]
        assert len(options)==1
        api('/trivia/answer',token,{'category_id':category,'session_id':q['session_id'],'question_id':question['id'],'selected_option_id':options[0]['id']})
    data={'category_id':category,'session_id':q['session_id']}
    api('/trivia/submit',token,data)
    after=profile(signed_in)
    api('/trivia/submit',token,data,allowed=(200,409))
    repeat=profile(signed_in)
    assert (repeat['xp'],repeat['stars'])==(after['xp'],after['stars'])

def test_ST_71_invalid_session(signed_in):
    writable()
    pid,token=identity(signed_in)
    api('/logout',token,{})
    api(f'/profile/{pid}',token,allowed=(401,))
    with running_game() as driver:
        wait(driver,'Welcome')
        capture('ST-71')

@pytest.mark.skipif(is_editor(), reason='Skenario ini memerlukan Android dan ADB; tidak diuji di Unity Editor.')
def test_ST_69_connection(signed_in):
    writable()
    if os.environ.get('TOBA_ALLOW_NETWORK_TOGGLE')!='1': pytest.skip('Aktifkan TOBA_ALLOW_NETWORK_TOGGLE=1 hanya pada perangkat uji Wi-Fi dengan data seluler sudah dimatikan.')
    try:
        adb('shell','svc','wifi','disable')
        wait(signed_in,'OfflineConnectionOverlay')
        capture('ST-69-offline')
    finally:
        adb('shell','svc','wifi','enable')
    wait_until(lambda: not signed_in.find_objects(By.NAME,'OfflineConnectionOverlay'),60)
    capture('ST-69-online')

@pytest.mark.skipif(is_editor(), reason='Skenario ini memerlukan Android dan ADB; tidak diuji di Unity Editor.')
def test_ST_72_devices():
    serial=required('TOBA_ANDROID_SERIAL2')
    name=required('TOBA_ALT_APP_NAME2')
    first=os.environ.get('TOBA_ANDROID_SERIAL')
    assert first and first!=serial
    for s,n in [(first,required('TOBA_ALT_APP_NAME')),(serial,name)]:
        original={k:os.environ[k] for k in ('TOBA_ANDROID_SERIAL','TOBA_ALT_APP_NAME')}
        try:
            os.environ.update(TOBA_ANDROID_SERIAL=s,TOBA_ALT_APP_NAME=n)
            with running_game() as driver:
                reach_welcome(driver)
                login(driver)
                wait(driver,'MainMenu')
                capture('ST-72-'+('A' if s==first else 'B'))
                print('Android SDK:',adb('shell','getprop','ro.build.version.sdk').decode().strip())
        finally:
            os.environ.update(original)

@pytest.mark.skipif(is_editor(), reason='Skenario ini memerlukan Android dan ADB; tidak diuji di Unity Editor.')
def test_ST_73_queue(signed_in):
    writable()
    if os.environ.get('TOBA_ALLOW_NETWORK_TOGGLE')!='1':
        pytest.skip('Gunakan HP uji Wi-Fi dan aktifkan izin network toggle.')
    before=profile(signed_in)
    def queue():
        raw=signed_in.get_player_pref_key('OfflineSubmitQueueV2',PlayerPrefKeyType.String)
        return json.loads(raw).get('items',[]) if raw else []
    if queue(): pytest.skip('Antrean lama harus kosong sebelum tes.')
    try:
        play(signed_in,'ST-73',10,True,leave_after=10,
             after_last=lambda: adb('shell','svc','wifi','disable'))
        wait_until(lambda: any(x['endpoint']=='/trivia/submit' for x in queue()),60)
        capture('ST-73-queued')
    finally:
        adb('shell','svc','wifi','enable')
    wait_until(lambda: not queue(),90)
    after=profile(signed_in)
    assert after['xp']==before['xp']+100
    capture('ST-73-synced')


def test_ST_67_admin_to_game(signed_in):
    writable()
    admin=api('/admin/login',data={'username':required('TOBA_ADMIN_USER'),'password':required('TOBA_ADMIN_PASSWORD')})[1]
    token=admin['token']
    first=sorted(api('/locations')[1],key=lambda a:a['level_order'])[0]
    # Edit the first location name (not random facts); restore exactly after the test.
    loc=next(r for r in api('/admin/locations',token)[1] if r['id']==first['id'])
    fields=('name','description','image','reward_xp','reward_stars','level_order','is_active')
    old={k:loc[k] for k in fields}
    new={**old,'name':old['name']+' UJI'}
    try:
        api('/admin/locations/'+str(loc['id']),token,new,method='PUT')
        location(signed_in)
        txt(signed_in,new['name'].upper())
        capture('ST-67')
    finally:
        api('/admin/locations/'+str(loc['id']),token,old,method='PUT')
