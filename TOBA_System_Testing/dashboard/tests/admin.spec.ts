import { randomUUID } from 'node:crypto';
import { expect, test, type Page, type TestInfo } from '@playwright/test';

const credentials = {
  username: process.env.TOBA_ADMIN_USER,
  password: process.env.TOBA_ADMIN_PASSWORD,
};
const testLocation = process.env.TOBA_TEST_LOCATION || 'IT Del';
const welcome = 'Selamat datang, Admin!';

async function login(page: Page) {
  const { username, password } = credentials;
  if (!username || !password) throw new Error('Isi TOBA_ADMIN_USER dan TOBA_ADMIN_PASSWORD di dashboard/.env.');
  await page.goto('/login');
  await page.getByPlaceholder('Username', { exact: true }).fill(username);
  await page.getByPlaceholder('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'LOGIN', exact: true }).click({force:true});
  await expect(page).toHaveURL(/\/dashboard\/?$/);
  await expect(page.getByRole('heading', { name: welcome })).toBeVisible();
}

async function screenshot(page: Page, info: TestInfo) {
  // Bukti terminal diambil manual. Tidak menyimpan screenshot otomatis.
}

async function load(page: Page, path: string, title: string) {
  await page.goto(path);
  console.log('Membuka halaman: '+title);
  await expect(page.getByRole('heading', { name: title, exact: true })).toBeVisible();
}

async function openLocation(page: Page) {
  await load(page, '/locations', 'Kelola Lokasi Jelajah');
  const location = page.locator('.wood-panel').filter({
    has: page.getByText(testLocation!, { exact: true }),
  });
  await location.getByTitle('Kelola fakta dan bank soal', { exact: true }).click();
  await expect(location.getByPlaceholder('Tambah fakta baru...')).toBeVisible();
  return location;
}

test('ST-53 Login admin valid membuka dashboard', async ({ page }, info) => {
  await login(page);
  await screenshot(page, info);
});

test('ST-54 Ringkasan dashboard memuat total pemain, Trivia, dan Battle', async ({ page }, info) => {
  const stats = page.waitForResponse(response =>
    new URL(response.url()).pathname === '/api/admin/stats' && response.request().method() === 'GET'
  );
  await login(page);
  const response = await stats;
  expect(response.ok()).toBeTruthy();
  const body = await response.json();
  for (const [label, field] of [
    ['TOTAL PEMAIN', 'total_players'], ['TOTAL TRIVIA', 'total_trivia'], ['TOTAL BATTLE', 'total_battle'],
  ]) {
    expect(typeof body[field]).toBe('number');
    const card = page.locator('.stat-data').filter({ hasText: label });
    await expect(card.locator('h2')).toHaveText(Number(body[field]).toLocaleString('en-US'));
  }
  await screenshot(page, info);
});

test('ST-55B Lokasi uji tampil di daftar lokasi', async ({ page }, info) => {
  if (!testLocation) throw new Error('Isi TOBA_TEST_LOCATION dengan nama lokasi uji yang sudah tersedia.');
  await login(page);
  await load(page, '/locations', 'Kelola Lokasi Jelajah');
  await expect(page.getByText(testLocation, { exact: true })).toBeVisible();
  await screenshot(page, info);
});

test('ST-56A Fakta baru tampil setelah halaman dimuat ulang dan dapat dihapus', async ({ page }, info) => {
  test.skip(process.env.TOBA_ALLOW_WRITES !== '1', 'Aktifkan hanya untuk backend dan lokasi khusus pengujian.');
  if (!testLocation) throw new Error('Isi TOBA_TEST_LOCATION dengan nama lokasi khusus pengujian.');
  await login(page);
  const fact = 'Fakta uji TOBA ' + randomUUID();
  let location = await openLocation(page);
  try {
    const field = location.getByPlaceholder('Tambah fakta baru...');
    await field.fill(fact);
    await field.press('Enter');
    await expect(location.getByText(fact, { exact: true })).toBeVisible();
    await page.reload();
    location = await openLocation(page);
    await expect(location.getByText(fact, { exact: true })).toBeVisible();
    await screenshot(page, info);
  } finally {
    await page.goto('/locations');
    location = await openLocation(page);
    const label = location.getByText(fact, { exact: true });
    if (await label.count()) {
      page.once('dialog', dialog => dialog.accept());
      await label.locator('..').getByTitle('Hapus fakta', { exact: true }).click();
      await expect(label).toHaveCount(0);
      await page.reload();
      location = await openLocation(page);
      await expect(location.getByText(fact, { exact: true })).toHaveCount(0);
    }
  }
});

test('ST-57A Bank soal Jelajah tampil untuk lokasi uji', async ({ page }, info) => {
  if (!testLocation) throw new Error('Isi TOBA_TEST_LOCATION dengan nama lokasi uji.');
  await login(page);
  const location = await openLocation(page);
  await expect(location.getByText('📝 Bank Soal', { exact: true })).toBeVisible();
  await expect(location.getByText(/\d+ aktif \/ \d+ total/)).toBeVisible();
  await screenshot(page, info);
});

test('ST-58A Daftar Trivia memuat lima kategori', async ({ page }, info) => {
  await login(page);
  await load(page, '/trivia', 'Kelola Trivia Budaya');
  const panel = page.locator('.wood-panel').filter({ has: page.getByRole('heading', { name: 'Kategori', exact: true }) });
  await expect(panel.getByTitle('Edit kategori')).toHaveCount(5);
  await screenshot(page, info);
});

for (const list of [
  { id: 'ST-59A', route: '/battle', title: 'Bank Soal Battle Quiz', api: '/api/admin/battle/questions', key: 'question', search: 'Cari soal...' },
  { id: 'ST-60A', route: '/achievements', title: 'Kelola Achievement', api: '/api/admin/achievements', key: 'name' },
  { id: 'ST-62A', route: '/challenges', title: 'Tantangan Mingguan', api: '/api/admin/challenges', key: 'title' },
]) {
  test(list.id + ' Entri tersimpan tampil pada ' + list.title, async ({ page }, info) => {
    await login(page);
    const data = page.waitForResponse(response =>
      new URL(response.url()).pathname === list.api && response.request().method() === 'GET'
    );
    await load(page, list.route, list.title);
    const response = await data;
    expect(response.ok()).toBeTruthy();
    const entries = await response.json();
    if (!Array.isArray(entries) || !entries.length) throw new Error('Siapkan minimal satu entri di lingkungan uji.');
    const entry = entries.find((x:any)=>x.is_active !== false) || entries[0];
    const value = entry[list.key];
    expect(typeof value).toBe('string');
    if (list.search) await page.getByPlaceholder(list.search).fill(value);
    const matchingEntries = page.getByText(value, { exact: true });
    await expect(matchingEntries.first()).toBeVisible();
    await screenshot(page, info);
  });
}

test('ST-63 Data pemain tampil pada tabel Manajemen Pemain', async ({ page }, info) => {
  await login(page);
  const { players } = await adminRequest(page,'GET','/players');
  await load(page, '/players', 'Manajemen Pemain');
  if (!players?.length) throw new Error('Siapkan minimal satu pemain di lingkungan uji.');
  const username = String(players[0].username);
  expect(username).not.toBe('');
  await page.getByPlaceholder('Cari nama atau username...').fill(username);
  await expect(page.getByRole('table').getByText('@' + username, { exact: true })).toBeVisible();
  console.log('ST-63 | Daftar dan pencarian pemain berhasil.');
  await screenshot(page, info);
});

test('ST-64A Ringkasan Statistik Pemain tampil pada dashboard', async ({ page }, info) => {
  await login(page);
  await expect(page.getByRole('heading', { name: 'Statistik Pemain', exact: true })).toBeVisible();
  const panel=page.locator('.wood-panel').filter({has:page.getByRole('heading',{name:'Statistik Pemain',exact:true})});
  for(const [label, selector] of [['Bar','.recharts-bar'],['Pie','.recharts-pie'],['Line','.recharts-area']]) {
    await panel.getByRole('button',{name:label,exact:true}).click();
    await expect(panel.locator(selector).first()).toBeVisible();
    console.log('ST-64 | Grafik '+label+' tampil.');
  }
  await screenshot(page, info);
});

test('ST-65A Aturan inti dikunci dan pengaturan lain dapat diedit', async ({ page }, info) => {
  await login(page);
  await load(page, '/settings', 'Pengaturan Game');
  for (const setting of ['min_correct_to_pass', 'xp_per_level']) {
    const row = page.getByText(setting, { exact: true }).locator('../..');
    await expect(row.getByText('DIKUNCI', { exact: true })).toBeVisible();
    await expect(row.getByRole('spinbutton')).toBeDisabled();
  }
  const editable = page.getByText('battle_time_per_question', { exact: true }).locator('../..');
  await expect(editable.getByRole('spinbutton')).toBeEditable();
  await screenshot(page, info);
});

test('ST-66A Daftar file audio dashboard tampil', async ({ page }, info) => {
  await login(page);
  const data = page.waitForResponse(response =>
    new URL(response.url()).pathname === '/api/admin/music' && response.request().method() === 'GET'
  );
  await load(page, '/music', 'Kelola Musik & Audio');
  const response = await data;
  expect(response.ok()).toBeTruthy();
  const files = (await response.json()) ?? [];
  expect(Array.isArray(files)).toBeTruthy();
  await expect(page.getByRole('heading', { name: 'File Audio (' + files.length + ')' })).toBeVisible();
  if (files.length) {
    await expect(page.getByText(files[0].filename, { exact: true })).toBeVisible();
  } else {
    await expect(page.getByText('Belum ada file audio.', { exact: true })).toBeVisible();
  }
  await screenshot(page, info);
});

// Real admin API write/read/delete round trips. Never run against production.
async function adminRequest(page: Page, method: string, route: string, data?: unknown) {
  const token = await page.evaluate(() => localStorage.getItem('adminToken'));
  if (!token) throw new Error('Sesi admin tidak tersedia.');
  const response = await page.request.fetch('/api/admin' + route, {
    method, headers: { Authorization: 'Bearer ' + token }, ...(data === undefined ? {} : { data: data as any }),
  });
  expect(response.ok(), method + ' ' + route + ' HTTP ' + response.status()).toBeTruthy();
  return response.json();
}
function writes() {
  test.skip(process.env.TOBA_ALLOW_WRITES !== '1', 'Hanya untuk database uji terisolasi.');
}
const options = ['A','B','C','D'].map((option_text,i)=>({ option_text,is_correct:i===0 }));
async function roundTrip(page: Page, info: TestInfo, listRoute:string, itemRoute:string, payload:any, key:string, ui?:()=>Promise<void>) {
  const created = await adminRequest(page,'POST',listRoute,payload);
  expect(created.id).toBeTruthy();
  const path=itemRoute+'/'+created.id;
  try {
    const initial=(await adminRequest(page,'GET',listRoute)).find((x:any)=>x.id===created.id);
    expect(initial[key]).toBe(payload[key]);
    const edited={...payload,[key]:payload[key]+' revisi',is_active:true};
    await adminRequest(page,'PUT',path,edited);
    const changed=(await adminRequest(page,'GET',listRoute)).find((x:any)=>x.id===created.id);
    expect(changed[key]).toBe(edited[key]);
    const evidence=JSON.stringify({id:created.id,initial:initial[key],updated:changed[key]},null,2);
    await info.attach('Hasil create-read-update', {body:evidence,contentType:'application/json'});
    if(ui) { await ui(); await screenshot(page,info); }
  } finally { await adminRequest(page,'DELETE',path); }
  const after=await adminRequest(page,'GET',listRoute);
  expect(after.some((x:any)=>x.id===created.id && x.is_active!==false && !x.deleted_at)).toBeFalsy();
}
test('ST-55C Tambah, ubah dan nonaktifkan lokasi melalui API admin',async({page})=>{
  writes(); await login(page);
  const payload={name:'Lokasi Uji '+randomUUID(),description:'Data uji',image:'',reward_xp:10,reward_stars:1,level_order:0};
  const created=await adminRequest(page,'POST','/locations',payload);
  const path='/locations/'+created.id;
  const original={...payload,level_order:created.level_order};
  try {
    expect(created.id).toBeTruthy();
    const initial=(await adminRequest(page,'GET','/locations')).find((x:any)=>x.id===created.id);
    expect(initial.name).toBe(payload.name);
    const changed={...original,name:payload.name+' revisi',is_active:true};
    await adminRequest(page,'PUT',path,changed);
    await load(page,'/locations','Kelola Lokasi Jelajah');
    await expect(page.getByText(changed.name,{exact:true})).toBeVisible();
    console.log('ST-55 | Tambah dan ubah lokasi berhasil.');
  } finally {
    await adminRequest(page,'PUT',path,{...original,is_active:false});
  }
  const row=(await adminRequest(page,'GET','/locations')).find((x:any)=>x.id===created.id);
  expect(row?.is_active).toBe(false);
  console.log('ST-55 | Lokasi uji dinonaktifkan sesuai kebijakan backend.');
});
test('ST-57B CRUD bank soal Jelajah melalui API admin',async({page},info)=>{
  writes(); await login(page);
  const row=(await adminRequest(page,'GET','/locations')).find((x:any)=>x.name===testLocation);
  if (!row) throw new Error('Isi TOBA_TEST_LOCATION dengan nama lokasi uji.');
  await roundTrip(page,info,'/locations/'+row.id+'/questions','/questions/location',{question:'Soal Uji '+randomUUID(),explanation:'Penjelasan uji',options},'question');
});
test('ST-58B CRUD soal Trivia dan lima kategori tetap',async({page},info)=>{
  writes(); await login(page);
  const cats=await adminRequest(page,'GET','/trivia/categories');
  expect(cats.length).toBe(5);
  const cat=cats[0];
  const original={name:cat.name,description:cat.description,display_order:cat.display_order};
  try {
    await adminRequest(page,'PUT','/trivia/categories/'+cat.id,{...original,name:cat.name+' UJI'});
    expect((await adminRequest(page,'GET','/trivia/categories')).find((x:any)=>x.id===cat.id).name).toBe(cat.name+' UJI');
  } finally { await adminRequest(page,'PUT','/trivia/categories/'+cat.id,original); }

  await roundTrip(page,info,'/trivia/'+cats[0].id+'/questions','/trivia/questions',{question:'Trivia Uji '+randomUUID(),explanation:'Penjelasan uji',options},'question');
  expect((await adminRequest(page,'GET','/trivia/categories')).map((x:any)=>x.id)).toEqual(cats.map((x:any)=>x.id));
});
test('ST-59B CRUD soal Battle melalui API admin',async({page},info)=>{
  writes(); await login(page);
  await roundTrip(page,info,'/battle/questions','/battle/questions',{question:'Battle Uji '+randomUUID(),explanation:'Penjelasan uji',options},'question');
});
test('ST-60B Tambah, edit dan hapus achievement melalui UI',async({page})=>{
  writes(); await login(page);
  await load(page,'/achievements','Kelola Achievement');
  const name='Achievement Uji '+randomUUID();
  const changed=name+' revisi';
  const card=(value:string)=>page.locator('.wood-panel').filter({has:page.getByText(value,{exact:true})});
  try {
    await page.getByRole('button',{name:'Tambah Achievement'}).click();
    await page.getByPlaceholder('Penjelajah Pemula').fill(name);
    await page.getByPlaceholder('Selesaikan 1 lokasi Jelajah Budaya').fill('Data uji sementara');
    await page.getByRole('spinbutton').first().fill('99999');
    await page.getByRole('button',{name:'Simpan',exact:true}).click();
    await expect(card(name)).toBeVisible();
    console.log('ST-60 | Tambah berhasil.');
    await card(name).getByRole('button').first().click();
    await page.getByPlaceholder('Penjelajah Pemula').fill(changed);
    await page.getByRole('button',{name:'Simpan',exact:true}).click();
    await expect(card(changed)).toBeVisible();
    console.log('ST-60 | Edit berhasil.');
    page.once('dialog',d=>d.accept());
    await card(changed).getByRole('button').last().click();
    await expect(card(changed)).toHaveCount(0);
    await page.reload();
    await expect.poll(async()=> (await adminRequest(page,'GET','/achievements')).some((x:any)=>x.name===changed && x.is_active!==false)).toBe(false);
    console.log('ST-60 | Hapus berhasil.');
  } finally {
    const rows=await adminRequest(page,'GET','/achievements');
    for(const row of rows.filter((x:any)=>[name,changed].includes(x.name)&&x.is_active!==false)) await adminRequest(page,'DELETE','/achievements/'+row.id);
  }
});
test('ST-61 Kelola kartu Gallery melalui API admin',async({page},info)=>{
  writes(); await login(page);
  const cards=await adminRequest(page,'GET','/gallery');
  if (!cards.length) throw new Error('Siapkan kartu Gallery uji.');
  const locs=await adminRequest(page,'GET','/locations');
  const id=locs.find((x:any)=>x.name===testLocation)?.id;
  const row=cards.find((x:any)=>x.location_id===id) || cards[0];
  if (!row) throw new Error('Isi TOBA_TEST_LOCATION dengan lokasi khusus uji yang punya kartu.');
  const old={title:row.title,image:row.image,description:row.description};
  try {
    await adminRequest(page,'PUT','/gallery/'+row.id,{...old,title:old.title+' UJI'});
    const edited=(await adminRequest(page,'GET','/gallery')).find((x:any)=>x.id===row.id);
    expect(edited.title).toBe(old.title+' UJI');
    await info.attach('Hasil perubahan judul',{body:edited.title,contentType:'text/plain'});
  } finally { await adminRequest(page,'PUT','/gallery/'+row.id,old); }
  expect((await adminRequest(page,'GET','/gallery')).find((x:any)=>x.id===row.id).title).toBe(old.title);
});
test('ST-62B CRUD challenge melalui API admin',async({page},info)=>{
  writes(); await login(page);
  const previous=(await adminRequest(page,'GET','/challenges')).find((x:any)=>x.is_active);
  const payload={description:'Data uji sementara',game_type:'ORDER',reward_xp:100,reward_stars:3,duration_days:1,
    data_json:JSON.stringify({question:'Susun angka',correct_order:['Sada','Dua','Tolu']})};
  try {
    await roundTrip(page,info,'/challenges','/challenges',{...payload,title:'Challenge Uji '+randomUUID()},'title');
  } finally {
    if(previous && new Date(previous.end_date)>new Date()) {
      await adminRequest(page,'PUT','/challenges/'+previous.id,{title:previous.title,description:previous.description,
        game_type:previous.game_type,reward_xp:previous.reward_xp,reward_stars:previous.reward_stars,data_json:previous.data_json,is_active:true});
    }
  }

});
test('ST-65B Simpan pengaturan melalui UI dan verifikasi backend',async({page})=>{
  writes(); await login(page);
  const key='battle_time_per_question';
  const rows=await adminRequest(page,'GET','/settings');
  const setting=rows.find((x:any)=>x.setting_key===key);
  expect(setting).toBeTruthy();
  const old=String(setting.setting_value), next=old==='15'?'16':'15';
  try {
    await load(page,'/settings','Pengaturan Game');
    const field=page.getByText(key,{exact:true}).locator('../..').locator('input');
    await expect(field).toHaveValue(old);
    await field.fill(next);
    await page.getByRole('button',{name:/^Simpan/}).click();
    await expect.poll(async()=>String((await adminRequest(page,'GET','/settings')).find((x:any)=>x.setting_key===key)?.setting_value)).toBe(next);
    await page.reload();
    await expect(field).toHaveValue(next);
    console.log('ST-65 | Pengaturan tersimpan dan tetap setelah reload.');
  } finally { await adminRequest(page,'PUT','/settings/'+key,{value:old}); }
  expect(String((await adminRequest(page,'GET','/settings')).find((x:any)=>x.setting_key===key)?.setting_value)).toBe(old);
});
test('ST-66B Upload dan hapus audio uji melalui dashboard API',async({page},info)=>{
  writes(); await login(page);
  const buffer=Buffer.alloc(44+8000*2);
  buffer.write('RIFF',0); buffer.writeUInt32LE(buffer.length-8,4); buffer.write('WAVEfmt ',8);
  buffer.writeUInt32LE(16,16); buffer.writeUInt16LE(1,20); buffer.writeUInt16LE(1,22);
  buffer.writeUInt32LE(8000,24); buffer.writeUInt32LE(16000,28); buffer.writeUInt16LE(2,32);
  buffer.writeUInt16LE(16,34); buffer.write('data',36); buffer.writeUInt32LE(buffer.length-44,40);
  for(let i=0;i<8000;i++) buffer.writeInt16LE(Math.round(Math.sin(2*Math.PI*440*i/8000)*1000),44+i*2);
  const token=await page.evaluate(()=>localStorage.getItem('adminToken'));
  const response=await page.request.post('/api/admin/music/upload',{headers:{Authorization:'Bearer '+token},multipart:{music:{name:'toba-test.wav',mimeType:'audio/wav',buffer}}});
  expect(response.ok()).toBeTruthy();
  const uploaded=await response.json();
  try {
    await page.goto('/music');
    await expect(page.getByText(uploaded.filename,{exact:true})).toBeVisible();
    await screenshot(page,info);
  } finally { await adminRequest(page,'DELETE','/music/'+encodeURIComponent(uploaded.filename)); }
  await page.reload();
  await expect(page.getByText(uploaded.filename,{exact:true})).toHaveCount(0);
});
