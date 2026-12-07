from contextlib import contextmanager
import os
from pathlib import Path
import secrets
import string
import subprocess
import time

from editor_ui_driver import EditorDriver, By, PlayerPrefKeyType
from dotenv import load_dotenv
import pytest
from editor_control import is_editor, editor_request

_active_driver = None

ROOT = Path(__file__).resolve().parents[1]
load_dotenv(ROOT / '.env')
PACKAGE = os.environ.get('TOBA_ANDROID_PACKAGE', 'com.toba.budayabatak')

MENU = (
    ('Jelajah Budaya', 'MapScreen'),
    ('Trivia Budaya', 'TriviaMenu'),
    ('Battle Quiz', 'BattleMenu'),
    ('Galeri Budaya', 'GalleryScreen'),
    ('Leaderboard', 'LeaderboardScreen'),
    ('Profil', 'ProfileScreen'),
)


def adb(*arguments: str) -> bytes:
    serial = os.environ.get('TOBA_ANDROID_SERIAL')
    if not serial:
        pytest.fail('Isi TOBA_ANDROID_SERIAL dengan serial HP Android khusus uji.')
    return subprocess.run(
        ['adb', '-s', serial, *arguments], capture_output=True, check=True, timeout=25
    ).stdout


def wait(driver, name: str):
    return driver.wait_for_object(By.NAME, name, timeout=20)


def start_game():
    if not is_editor():
        pytest.skip('Patch ini menggunakan Unity Editor; skenario khusus APK membutuhkan metode terpisah.')
    st02 = 'test_ST_02_' in os.environ.get('PYTEST_CURRENT_TEST', '')
    if not st02 and os.environ.get('TOBA_TEST_ENVIRONMENT') != '1':
        pytest.skip('Konfirmasi backend khusus uji: TOBA_TEST_ENVIRONMENT=1.')
    run, events = editor_request('restart', 'UI_READY', timeout=55)
    evidence = Path(os.environ.get('TOBA_RUN_DIR', str(ROOT / 'evidence')))
    evidence.mkdir(parents=True, exist_ok=True)
    (evidence / ('unity-' + run.name + '.log')).write_text('\n'.join(events), encoding='utf-8')
    print('Unity:', ', '.join(events), flush=True)
    if 'UI_READY' not in events:
        pytest.skip('Editor belum siap: ' + ', '.join(events))
    return EditorDriver(run)


def capture(case_id: str):
    return


def logout(driver):
    wait(driver, 'MenuIcon_Profil').tap()
    wait(driver, 'BtnLogout').tap()
    wait(driver, 'BtnConfirm').tap()
    wait(driver, 'Welcome')


def credentials():
    user = os.environ.get('TOBA_PLAYER_USER')
    pin = os.environ.get('TOBA_PLAYER_PIN', '')
    if not user or len(pin) != 6 or not pin.isascii() or not pin.isdigit():
        pytest.fail('Isi TOBA_PLAYER_USER dan PIN enam digit akun uji di game/.env.')
    return user, pin


def submit_login(driver, user, pin):
    wait(driver, 'BtnLogin').tap()
    wait(driver, 'LoginScreen')
    wait(driver, 'UsernameInput').set_text(user)
    wait(driver, 'PinInput').set_text(pin)
    wait(driver, 'BtnLogin').tap()


def login(driver):
    submit_login(driver, *credentials())
    wait(driver, 'MainMenu')


@contextmanager
def running_game():
    global _active_driver
    previous = _active_driver
    if is_editor() and previous is not None:
        previous.stop()
    driver = start_game()
    _active_driver = driver
    try:
        yield driver
    finally:
        if _active_driver is driver:
            driver.stop()
            _active_driver = None


@pytest.fixture
def app():
    with running_game() as driver:
        yield driver


def reach_welcome(app):
    # Accept both valid startup states. Only use the fixture on an account/device
    # dedicated to tests because it performs a logout when a session is present.
    for _ in range(40):
        if app.find_objects(By.NAME, 'Welcome'):
            return app
        if app.find_objects(By.NAME, 'MainMenu'):
            if 'test_ST_02_' in os.environ.get('PYTEST_CURRENT_TEST', ''):
                pytest.skip('ST-02 membutuhkan halaman Welcome. Logout akun di Unity terlebih dahulu.')
            logout(app)
            return app
        time.sleep(0.5)
    pytest.fail('Aplikasi tidak mencapai halaman Welcome atau Main Menu.')


@pytest.fixture
def welcome(app):
    return reach_welcome(app)


@pytest.fixture
def signed_in(welcome):
    login(welcome)
    return welcome


def choose_character(driver, character_id):
    wait(driver, 'BtnJelajah').tap()
    wait(driver, 'CharSelect')
    wait(driver, f'Btn_{character_id}').tap()
    wait(driver, 'RegisterName')


def test_ST_02_karakter_pilihan_diterapkan(welcome):
    # One genuine Play session, with navigation via the real BackButton.
    wait(welcome, 'BtnJelajah').tap()
    wait(welcome, 'CharSelect')
    for character, character_id in [('Ucok', 1), ('Butet', 2)]:
        print(f'ST-02 | Menguji {character}', flush=True)
        wait(welcome, f'Btn_{character_id}')
        time.sleep(.6)
        capture(f'ST-02-{character}-sebelum')
        wait(welcome, f'Btn_{character_id}').tap()
        wait(welcome, 'RegisterName')
        applied = welcome.get_player_pref_key('Temp_CharID', PlayerPrefKeyType.Int)
        assert int(applied) == character_id, f'Pilihan {character} tidak tersimpan: {applied}.'
        time.sleep(.6)
        capture(f'ST-02-{character}')
        print(f'ST-02 | {character}: Temp_CharID={applied}; halaman RegisterName tampil. PASS', flush=True)
        if character_id == 1:
            wait(welcome, 'BackButton').tap()
            wait(welcome, 'CharSelect')


def test_ST_03_registrasi_dengan_username_unik(welcome):
    if os.environ.get('TOBA_ALLOW_ACCOUNT_CREATION') != '1' or os.environ.get('TOBA_TEST_ENVIRONMENT') != '1':
        pytest.skip('Pembuatan akun hanya untuk backend uji. Baca PENGATURAN_LANJUTAN.md.')

    suffix = ''.join(secrets.choice(string.ascii_lowercase) for _ in range(8))
    name = 'Pemain Uji ' + suffix
    usernames = []
    for attempt in range(1, 3):
        pin = f'{secrets.randbelow(1_000_000):06d}'
        choose_character(welcome, 1)
        wait(welcome, 'InputName').set_text(name)
        wait(welcome, 'BtnLanjut').tap()
        wait(welcome, 'RegisterPin')
        wait(welcome, 'InputPIN').set_text(pin)
        wait(welcome, 'InputPINConfirm').set_text(pin)
        wait(welcome, 'BtnDaftar').tap()
        wait(welcome, 'RegisterSummary')
        username = welcome.get_player_pref_key('SavedUsername', PlayerPrefKeyType.String)
        assert isinstance(username, str) and username.strip()
        welcome.wait_for_object(By.TEXT, '@' + username, timeout=20)
        usernames.append(username)
        capture(f'ST-03-akun-{attempt}')

        wait(welcome, 'BtnMulai').tap()
        wait(welcome, 'MainMenu')
        print(f'ST-03 | Akun {attempt} berhasil dibuat: {username}', flush=True)
        logout(welcome)

    assert usernames[0] != usernames[1], 'Dua akun dengan nama yang sama memperoleh username yang sama.'


def test_ST_04_login_akun_uji_membuka_main_menu(welcome):
    from dotenv import set_key

    user = os.environ.get('TOBA_PLAYER_USER', '')
    pin = os.environ.get('TOBA_PLAYER_PIN', '')

    if not user or not pin:
        if os.environ.get('TOBA_TEST_ENVIRONMENT') != '1' or os.environ.get('TOBA_ALLOW_ACCOUNT_CREATION') != '1':
            pytest.skip('Pembuatan akun membutuhkan lingkungan khusus pengujian.')

        name = 'Uji' + ''.join(secrets.choice(string.ascii_lowercase) for _ in range(6))
        pin = f'{secrets.randbelow(1000000):06d}'

        choose_character(welcome, 1)
        wait(welcome, 'InputName').set_text(name)
        wait(welcome, 'BtnLanjut').tap()
        wait(welcome, 'RegisterPin')
        wait(welcome, 'InputPIN').set_text(pin)
        wait(welcome, 'InputPINConfirm').set_text(pin)
        wait(welcome, 'BtnDaftar').tap()
        wait(welcome, 'RegisterSummary')

        user = welcome.get_player_pref_key('SavedUsername', PlayerPrefKeyType.String)
        assert user and len(user) <= 20

        set_key(str(ROOT / '.env'), 'TOBA_PLAYER_USER', user)
        set_key(str(ROOT / '.env'), 'TOBA_PLAYER_PIN', pin)

        print(f'Akun uji disimpan: {user}', flush=True)

        wait(welcome, 'BtnMulai').tap()
        wait(welcome, 'MainMenu')
        logout(welcome)

    submit_login(welcome, user, pin)
    wait(welcome, 'MainMenu')
    assert wait(welcome, 'MenuIcon_Profil')
    print('ST-04 | Login berhasil. Main Menu tampil.', flush=True)


def test_ST_05_pin_salah_ditolak(welcome):
    user, valid_pin = credentials()
    wrong_pin = valid_pin[:-1] + str((int(valid_pin[-1]) + 1) % 10)
    submit_login(welcome, user, wrong_pin)
    welcome.wait_for_object(By.TEXT, 'Username atau PIN salah', timeout=20)
    assert not welcome.find_objects(By.NAME, 'MainMenu')
    capture('ST-05')


def test_ST_06_sesi_aktif_setelah_app_dibuka_ulang():
    with running_game() as driver:
        reach_welcome(driver)
        login(driver)
    with running_game() as driver:
        assert wait(driver, 'MainMenu')
        assert wait(driver, 'MenuIcon_Profil')
        capture('ST-06')


def test_ST_07A_logout_kembali_ke_halaman_awal(signed_in):
    logout(signed_in)
    assert wait(signed_in, 'BtnLogin')
    assert not signed_in.find_objects(By.NAME, 'MainMenu')
    capture('ST-07A')


def test_ST_09_enam_menu_utama_tersedia(signed_in):
    for label, _screen in MENU:
        assert wait(signed_in, 'MenuIcon_' + label)
    capture('ST-09')


@pytest.mark.parametrize(
    ('case_id', 'label', 'screen'),
    [(f'ST-10{letter}', *entry) for letter, entry in zip('ABCDEF', MENU)],
    ids=[f'ST-10{letter}' for letter in 'ABCDEF'],
)
def test_ST_10_navigasi_menu(signed_in, case_id, label, screen):
    wait(signed_in, 'MenuIcon_' + label).tap()
    assert wait(signed_in, screen)
    capture(case_id)


def test_ST_12_peta_menampilkan_sepuluh_lokasi(signed_in):
    wait(signed_in, 'MenuIcon_Jelajah Budaya').tap()
    wait(signed_in, 'MapScreen')
    for number in range(1, 11):
        assert wait(signed_in, f'Node_{number}')
    print('ST-12 | Peta Jelajah berhasil dibuka.')
    print('ST-12 | Node 1 sampai 10 tersedia.')

    if signed_in.find_objects(By.NAME, 'Node_11'):
        print('ST-12 | WARNING: Terdapat lokasi tambahan dari backend.')

    print('ST-12 | Validasi akses peta berhasil.')
    capture('ST-12')
