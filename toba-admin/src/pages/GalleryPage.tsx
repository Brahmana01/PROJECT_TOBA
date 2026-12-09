import { useCallback, useEffect, useState } from 'react';
import { Plus, Edit2, Trash2, RefreshCw, Image } from 'lucide-react';
import { adminGetGallery, adminGetLocations, adminCreateGallery, adminUpdateGallery, adminDeleteGallery } from '../services/api';
import { adminError } from '../services/adminFeedback';
import type { GalleryCard, GalleryCardWritePayload, Location } from '../types';
import { styles } from '../styles/shared';

export default function GalleryPage() {
  const [cards, setCards] = useState<GalleryCard[]>([]);
  const [locations, setLocations] = useState<Location[]>([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [editing, setEditing] = useState<number | null>(null);
  const [form, setForm] = useState<GalleryCardWritePayload | null>(null);
  const [selected, setSelected] = useState(0);
  const [formError, setFormError] = useState('');

  const load = useCallback(async () => {
    setLoading(true); setError('');
    try {
      const [a, b] = await Promise.all([adminGetGallery(), adminGetLocations()]);
      setCards(a.data || []); setLocations(b.data || []);
    } catch (err) { setError(adminError(err, 'Gagal memuat Gallery.')); }
    finally { setLoading(false); }
  }, []);
  useEffect(() => { void load(); }, [load]);

  const count = (id: number) => cards.filter(c => c.location_id === id).length;
  const available = locations.filter(l => count(l.id) < 2);
  const begin = (card?: GalleryCard) => {
    setEditing(card?.id ?? null); setFormError('');
    setForm(card ? { location_id: card.location_id, title: card.title, image: card.image, description: card.description }
      : { location_id: available.find(l => l.id === selected)?.id ?? available[0]?.id ?? 0, title: '', image: '', description: '' });
  };
  const save = async () => {
    if (!form || busy) return;
    if (!form.location_id || !form.title.trim() || !form.image.trim()) {
      setFormError('Lokasi, judul, dan nama aset gambar wajib diisi.'); return;
    }
    setBusy(true); setFormError('');
    try {
      const payload = { ...form, title: form.title.trim(), image: form.image.trim(), description: form.description.trim() };
      if (editing === null) await adminCreateGallery(payload);
      else await adminUpdateGallery(editing, payload);
      setForm(null); setNotice('Kartu Gallery berhasil disimpan.');
      await load();
    } catch (err) { setFormError(adminError(err, 'Gagal menyimpan kartu.')); }
    finally { setBusy(false); }
  };
  const remove = async (card: GalleryCard) => {
    if (busy || !window.confirm('Hapus kartu ini? Hanya kartu berlebih yang belum dimiliki pemain dapat dihapus.')) return;
    setBusy(true); setError(''); setNotice('');
    try {
      await adminDeleteGallery(card.id);
      setCards(current => current.filter(c => c.id !== card.id));
      setNotice('Kartu berhasil dihapus.'); await load();
    } catch (err) { setError(adminError(err, 'Gagal menghapus kartu.')); }
    finally { setBusy(false); }
  };
  return <div className="dashboard-container">
    <div className="welcome-header" style={{ minHeight: 80 }}>
      <div className="welcome-profile"><div className="stat-icon-wrap"><Image size={24}/></div><div>
        <h2 style={{ margin: 0 }}>Kelola Gallery</h2><p>{cards.length} kartu tersimpan</p>
      </div></div>
      <div style={{ display: 'flex', gap: 10 }}>
        <button style={styles.btnSecondary} disabled={busy || loading} onClick={() => void load()}><RefreshCw size={14}/> Refresh</button>
        <button style={styles.btnPrimary} disabled={busy || loading || available.length === 0} onClick={() => begin()}><Plus size={14}/> Tambah Kartu</button>
      </div>
    </div>
    <div className="wood-panel">Setiap lokasi memiliki dua kartu. Edit kartu yang sudah ada; hapus hanya kartu berlebih yang belum dimiliki pemain. Nama gambar wajib sesuai aset Unity di Resources/gambar. {available.length === 0 && 'Semua lokasi sudah memiliki minimal dua kartu.'}</div>
    {notice && <div role="status" className="wood-panel">{notice}</div>}
    {error && <div role="alert" style={styles.msgBox}>{error}</div>}
    <div className="wood-panel">
      <label style={styles.field}>Filter lokasi
        <select style={styles.input} value={selected} onChange={e => setSelected(Number(e.target.value))}>
          <option value={0}>Semua lokasi</option>
          {locations.map(l => <option key={l.id} value={l.id}>{l.name} ({count(l.id)}/2)</option>)}
        </select>
      </label>
      {loading ? <p>Memuat...</p> : cards.filter(c => !selected || c.location_id === selected).map(card => <div key={card.id} className="wood-panel" style={{ marginTop: 10, display: 'flex', alignItems: 'center', gap: 12 }}>
        <div style={{ flex: 1 }}><strong>{card.title}</strong><p>{locations.find(l => l.id === card.location_id)?.name ?? 'Lokasi #' + card.location_id}</p><p>{card.description}</p><small>Aset: {card.image}</small></div>
        <button title="Edit kartu" aria-label="Edit kartu" style={styles.btnIcon} disabled={busy} onClick={() => begin(card)}><Edit2 size={16}/></button>
        <button title={count(card.location_id) <= 2 ? 'Dua kartu wajib dipertahankan' : 'Hapus kartu berlebih'} aria-label="Hapus kartu" style={styles.btnIcon} disabled={busy || count(card.location_id) <= 2} onClick={() => void remove(card)}><Trash2 size={16}/></button>
      </div>)}
    </div>
    {form && <div style={styles.overlay}><div role="dialog" aria-label={editing === null ? 'Tambah Kartu' : 'Edit Kartu'} style={styles.modal}>
      <div style={styles.modalHead}><h3>{editing === null ? 'Tambah Kartu' : 'Edit Kartu'}</h3></div>
      <div style={styles.modalBody}>
        {formError && <div role="alert" style={styles.msgBox}>{formError}</div>}
        <label style={styles.field}>Lokasi
          <select style={styles.input} disabled={editing !== null || busy} value={form.location_id} onChange={e => setForm({ ...form, location_id: Number(e.target.value) })}>
            {(editing !== null ? locations : available).map(l => <option key={l.id} value={l.id}>{l.name}</option>)}
          </select>
        </label>
        <label style={styles.field}>Judul<input style={styles.input} value={form.title} onChange={e => setForm({ ...form, title: e.target.value })}/></label>
        <label style={styles.field}>Nama aset gambar<input style={styles.input} value={form.image} onChange={e => setForm({ ...form, image: e.target.value })}/></label>
        <label style={styles.field}>Deskripsi<textarea style={styles.input} value={form.description} onChange={e => setForm({ ...form, description: e.target.value })}/></label>
      </div>
      <div style={styles.modalFoot}><button style={styles.btnSecondary} disabled={busy} onClick={() => setForm(null)}>Batal</button><button style={styles.btnPrimary} disabled={busy} onClick={() => void save()}>{busy ? 'Menyimpan...' : 'Simpan'}</button></div>
    </div></div>}
  </div>;
}
