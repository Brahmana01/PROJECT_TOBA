import axios from 'axios';
import type {
  AchievementWritePayload,
  GalleryCardWritePayload,
  LocationWritePayload,
  QuestionWritePayload,
  TriviaCategoryWritePayload,
} from '../types';

const api = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' }
});

// ── ADMIN AUTH ─────────────────────────────────────────────
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('adminToken');

  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});

export const adminLogin = (data: { username: string; password: string }) =>
  api.post('/admin/login', data);

// ── STATS & PLAYERS ───────────────────────────────────────
export const getAdminStats = () => api.get('/admin/stats');
export const getAllPlayers = () => api.get('/admin/players');
export const updatePlayerPremium = (
  playerId: number,
  isPremium: boolean
) =>
  api.patch(`/admin/players/${playerId}/premium`, {
    is_premium: isPremium
  });

// ── LOKASI ─────────────────────────────────────────────────
export const adminGetLocations = () => api.get('/admin/locations');
export const adminCreateLocation = (data: LocationWritePayload) => api.post('/admin/locations', data);
export const adminUpdateLocation = (id: number, data: LocationWritePayload) => api.put(`/admin/locations/${id}`, data);
export const adminDeleteLocation = (id: number) => api.delete(`/admin/locations/${id}`);

export const adminUploadLocationImage = (file: File) => {
  const fd = new FormData();
  fd.append('image', file);

  return api.post('/admin/locations/upload-image', fd, {
    headers: { 'Content-Type': 'multipart/form-data' }
  });
};

// ── FAKTA BUDAYA ──────────────────────────────────────────
export const adminGetFacts = (locId: number) =>
  api.get(`/admin/locations/${locId}/facts`);

export const adminCreateFact = (locId: number, fact: string) =>
  api.post(`/admin/locations/${locId}/facts`, { fact });

export const adminUpdateFact = (id: number, fact: string) =>
  api.put(`/admin/facts/${id}`, { fact });

export const adminDeleteFact = (id: number) =>
  api.delete(`/admin/facts/${id}`);

// ── SOAL JELAJAH ──────────────────────────────────────────
export const adminGetLocQuestions = (locId: number) =>
  api.get(`/admin/locations/${locId}/questions`);

export const adminCreateLocQuestion = (locId: number, data: QuestionWritePayload) =>
  api.post(`/admin/locations/${locId}/questions`, data);

export const adminUpdateLocQuestion = (id: number, data: QuestionWritePayload) =>
  api.put(`/admin/questions/location/${id}`, data);

export const adminDeleteLocQuestion = (id: number) =>
  api.delete(`/admin/questions/location/${id}`);

// ── TRIVIA KATEGORI ───────────────────────────────────────
export const adminGetTriviaCategories = () =>
  api.get('/admin/trivia/categories');

export const adminCreateTriviaCategory = (data: TriviaCategoryWritePayload) =>
  api.post('/admin/trivia/categories', data);

export const adminUpdateTriviaCategory = (id: number, data: TriviaCategoryWritePayload) =>
  api.put(`/admin/trivia/categories/${id}`, data);

export const adminDeleteTriviaCategory = (id: number) =>
  api.delete(`/admin/trivia/categories/${id}`);

// ── SOAL TRIVIA ───────────────────────────────────────────
export const adminGetTriviaQuestions = (catId: number) =>
  api.get(`/admin/trivia/${catId}/questions`);

export const adminCreateTriviaQuestion = (catId: number, data: QuestionWritePayload) =>
  api.post(`/admin/trivia/${catId}/questions`, data);

export const adminUpdateTriviaQuestion = (id: number, data: QuestionWritePayload) =>
  api.put(`/admin/trivia/questions/${id}`, data);

export const adminDeleteTriviaQuestion = (id: number) =>
  api.delete(`/admin/trivia/questions/${id}`);

// ── SOAL BATTLE ───────────────────────────────────────────
export const adminGetBattleQuestions = () =>
  api.get('/admin/battle/questions');

export const adminCreateBattleQuestion = (data: QuestionWritePayload) =>
  api.post('/admin/battle/questions', data);

export const adminUpdateBattleQuestion = (id: number, data: QuestionWritePayload) =>
  api.put(`/admin/battle/questions/${id}`, data);

export const adminDeleteBattleQuestion = (id: number) =>
  api.delete(`/admin/battle/questions/${id}`);

// ── ACHIEVEMENT ───────────────────────────────────────────
export const adminGetAchievements = () =>
  api.get('/admin/achievements');

export const adminCreateAchievement = (data: AchievementWritePayload) =>
  api.post('/admin/achievements', data);

export const adminUpdateAchievement = (id: number, data: AchievementWritePayload) =>
  api.put(`/admin/achievements/${id}`, data);

export const adminDeleteAchievement = (id: number) =>
  api.delete(`/admin/achievements/${id}`);

// ── SETTINGS ──────────────────────────────────────────────
export const adminGetSettings = () =>
  api.get('/admin/settings');

export const adminUpdateSetting = (key: string, value: string) =>
  api.put(`/admin/settings/${key}`, { value });

// ── MUSIK ─────────────────────────────────────────────────
export const adminGetMusic = () =>
  api.get('/admin/music');

export const adminUploadMusic = (file: File) => {
  const fd = new FormData();
  fd.append('music', file);

  return api.post('/admin/music/upload', fd, {
    headers: { 'Content-Type': 'multipart/form-data' }
  });
};

export const adminDeleteMusic = (filename: string) =>
  api.delete(`/admin/music/${encodeURIComponent(filename)}`);

// ── GALERI ────────────────────────────────────────────────
export const adminGetGallery = () =>
  api.get('/admin/gallery');

export const adminCreateGallery = (data: GalleryCardWritePayload) =>
  api.post('/admin/gallery', data);

export const adminUpdateGallery = (id: number, data: GalleryCardWritePayload) =>
  api.put(`/admin/gallery/${id}`, data);

export const adminDeleteGallery = (id: number) =>
  api.delete(`/admin/gallery/${id}`);

// ── LEADERBOARD ───────────────────────────────────────────
export const getLeaderboard = () =>
  api.get('/leaderboard');

export default api;

// BGM aktif
export const getActiveMusic = () => api.get<{filename: string; url: string}>('/music/active');
export const setActiveMusic = (filename: string) => api.put<{filename: string; url: string}>('/admin/music/active', { filename });

