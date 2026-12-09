import axios from 'axios';

export function adminError(error: unknown, fallback: string): string {
  if (!axios.isAxiosError(error)) return fallback;
  const message = error.response?.data?.message;
  const status = error.response?.status;
  if (status === 429) return 'Terlalu banyak permintaan. Tunggu sebentar lalu coba kembali. (HTTP 429)';
  if (status === 401) return 'Sesi admin tidak valid. Masuk kembali.';
  if (!error.response) return 'Tidak dapat terhubung ke server. Periksa koneksi dan backend.';
  return (typeof message === 'string' ? message : fallback) + (status ? ` (HTTP ${status})` : '');
}
