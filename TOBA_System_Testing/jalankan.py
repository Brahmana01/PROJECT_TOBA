"""Runner ST-01 sampai ST-73; tidak menandai SKIP atau parsial sebagai lulus penuh."""
import argparse
import sys
import tempfile

for stream in (sys.stdout, sys.stderr):
    if hasattr(stream, "reconfigure"):
        stream.reconfigure(encoding="utf-8", errors="replace")
from datetime import datetime
import json
import os
from pathlib import Path
import shutil
import subprocess
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parent
CASES={r['id']:r for r in json.loads((ROOT/'kasus.json').read_text(encoding='utf-8-sig'))}

# Override only the remaining scenarios; retain local kasus.json for ST-01–59.
SCOPES={
 60: ("Tambah, ubah, nonaktifkan Achievement melalui UI dan verifikasi hasil.",False),
 61: ("Baca dan ubah Gallery melalui API; tidak ada halaman Gallery pada dashboard.",True),
 62: ("Daftar challenge pada UI, CRUD melalui API dan pemulihan challenge sebelumnya.",False),
 63: ("Validasi daftar pemain dan pencarian username pada UI.",False),
 64: ("Panel statistik serta perpindahan grafik Bar, Pie dan Line; bukan validasi sumber data grafik.",True),
 65: ("Validasi aturan terkunci, edit dan simpan pengaturan melalui UI, serta verifikasi backend.",False),
 66: ("Daftar audio UI, upload dan hapus melalui API; pemutaran belum diperiksa.",True),
 67: ("Perubahan konten melalui API admin dan tampilan lokasi pada Unity.",False),
 68: ("Sesi, XP, bintang, level, progres setelah aplikasi dibuka ulang.",False),
 69: ("Putus dan pulih koneksi Unity; validasi overlay aplikasi.",False),
 70: ("Submit ulang hasil permainan dan pencegahan reward ganda.",False),
 71: ("Token ditolak dan aplikasi kembali ke Welcome.",False),
 72: ("Login dan Main Menu pada dua perangkat Android.",True),
 73: ("Antrean hasil Trivia ketika offline dan sinkronisasi ulang; cache lain belum diuji.",True),
}
for number,(scope,partial) in SCOPES.items():
    CASES[number].update(scope=scope,partial=partial)

def main():
    p=argparse.ArgumentParser(description=__doc__)
    g=p.add_mutually_exclusive_group(required=True)
    g.add_argument('case',nargs='?')
    g.add_argument('--daftar',action='store_true')
    args=p.parse_args()
    if args.daftar:
        for k,r in CASES.items(): print(f"ST-{k:02} | {r['title']} | {r['kind']} | {r['scope']}")
        return 0
    raw=args.case.upper().removeprefix('ST-')
    if not raw.isdecimal() or int(raw) not in CASES: p.error('Gunakan ID ST-01 sampai ST-73.')
    n=int(raw); r=CASES[n]; id=f'ST-{n:02}'
    folder=ROOT/r['kind']
    run=Path(tempfile.gettempdir())/'TOBA_System_Testing'/id/datetime.now().strftime('%Y%m%d-%H%M%S-%f')
    print(f"{id} | {r['title']}\nCakupan: {r['scope']}",flush=True)
    if r['kind']=='game':
        python=folder/'.venv'/('Scripts/python.exe' if os.name=='nt' else 'bin/python')
        if not python.exists(): p.error('Siapkan game/.venv sesuai LANGKAH_MULAI.md.')
        if not (folder/'.env').exists(): p.error('Siapkan game/.env.')
        selector=f'ST_{n:02}' if not 45<=n<=50 else id
        # pytest -k uses substring selection; ST-07 selects both logout checks.
        if n==1:
            select=['tests/test_startup.py']
        elif 45<=n<=50:
            select=['tests/test_more.py::test_challenge_modes['+id+']']
        else:
            select=['-k',selector]
        xml=run/'game.xml'
        cmd=[str(python),'-m','pytest','-s','-rs',*(['-x'] if n==2 else []),*select,'--junitxml='+str(xml)]
    else:
        node=shutil.which('node')
        cli=folder/'node_modules/@playwright/test/cli.js'
        if not node or not cli.exists() or not (folder/'.env').exists(): p.error('Siapkan dashboard/.env dan npm ci sesuai panduan.')
        xml=run/'dashboard.xml'
        cmd=[node,'--env-file=.env',str(cli),'test','--grep',r'\b'+id+r'[A-Z]?(?=\s)']
    run.mkdir(parents=True)
    with (run/'terminal.txt').open('w',encoding='utf-8') as log:
        process=subprocess.Popen(cmd,cwd=folder,env={**os.environ,'TOBA_RUN_DIR':str(run),'PYTHONIOENCODING':'utf-8','FORCE_COLOR':'0'},stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,encoding='utf-8',errors='replace')
        interrupted=False
        try:
            for line in process.stdout:
                print(line,end='',flush=True);log.write(line);log.flush()
            code=process.wait()
        except KeyboardInterrupt:
            interrupted=True
            process.terminate()
            try:
                process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
            code=130
            print('Pengujian dihentikan pengguna. Bukti yang sudah tersedia dipertahankan.')
            log.write('\nPengujian dihentikan pengguna.\n')
    counts={'passed':0,'failed':0,'skipped':0}
    if xml.exists() and not interrupted:
        for case in ET.parse(xml).iter('testcase'):
            if case.find('failure') is not None or case.find('error') is not None: counts['failed']+=1
            elif case.find('skipped') is not None: counts['skipped']+=1
            else: counts['passed']+=1
    if interrupted: status='BELUM DIUJI / DIHENTIKAN'
    elif counts['failed']: status='FAIL (subtes gagal; periksa prasyarat dan assertion)'
    elif code or not counts['passed']: status='BELUM DIUJI / TERBLOKIR'
    elif counts['skipped'] or r['partial']: status='PASS PARSIAL — tidak menyatakan seluruh skenario lulus'
    else: status='PASS pada cakupan skrip'
    result={'id':id,'status':status,'counts':counts,'scope':r['scope'],'exit_code':code}
    (run/'ringkasan.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print(f"\n{id}: {status} | {counts}\nBukti: {run}")
    return code if code else (2 if counts['skipped'] or not counts['passed'] else 0)

if __name__=='__main__': raise SystemExit(main())
