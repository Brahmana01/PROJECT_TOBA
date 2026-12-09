import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import BattlePage from '../src/pages/BattlePage';

const api = vi.hoisted(() => ({
  adminGetBattleQuestions: vi.fn(),
  adminCreateBattleQuestion: vi.fn(),
  adminUpdateBattleQuestion: vi.fn(),
  adminDeleteBattleQuestion: vi.fn(),
}));
vi.mock('../src/services/api', () => api);

const options = [
  { option_text: 'Horas', is_correct: true },
  { option_text: 'Mauliate', is_correct: false },
  { option_text: 'Bagas', is_correct: false },
  { option_text: 'Aek', is_correct: false },
];
const question = { id: 123, question: 'Pertanyaan uji admin', explanation: 'Penjelasan uji', is_active: true, options };
let rows: typeof question[];
beforeEach(() => {
  vi.clearAllMocks();
  rows = [{ ...question }];
  api.adminGetBattleQuestions.mockImplementation(async () => ({ data: [...rows] }));
  api.adminDeleteBattleQuestion.mockImplementation(async id => {
    rows = rows.map(row => row.id === id ? { ...row, is_active: false } : row);
    return { data: { message: 'Soal dinonaktifkan' } };
  });
  api.adminCreateBattleQuestion.mockImplementation(async payload => {
    const created = { ...payload, id: 124 };
    rows = [...rows, created];
    return { data: created };
  });
  vi.spyOn(window, 'confirm').mockReturnValue(true);
});
afterEach(() => { cleanup(); vi.restoreAllMocks(); });

it('Membuat soal valid dan menampilkan hasil server', async () => {
  render(<BattlePage />);
  await screen.findByText(question.question);
  fireEvent.click(screen.getByRole('button', { name: /Tambah Soal/i }));
  fireEvent.change(screen.getByPlaceholderText('Tulis pertanyaan...'), { target: { value: 'Soal baru uji' } });
  fireEvent.change(screen.getByPlaceholderText('Penjelasan jawaban...'), { target: { value: 'Penjelasan baru' } });
  options.forEach((o, i) => fireEvent.change(screen.getByPlaceholderText('Pilihan ' + String.fromCharCode(65+i)), { target: { value: o.option_text } }));
  fireEvent.click(screen.getByRole('button', { name: 'Simpan' }));
  await screen.findByText('Soal baru uji');
  expect(api.adminCreateBattleQuestion).toHaveBeenCalledWith(expect.objectContaining({ question: 'Soal baru uji', options }));
});

it('Arsip menyembunyikan soal pada daftar aktif dan tetap tersedia di daftar nonaktif', async () => {
  render(<BattlePage />);
  await screen.findByText(question.question);
  fireEvent.click(screen.getByTitle('Arsipkan soal'));
  await waitFor(() => expect(screen.queryByText(question.question)).not.toBeInTheDocument());
  expect(api.adminDeleteBattleQuestion).toHaveBeenCalledWith(123);
  fireEvent.click(screen.getByLabelText('Tampilkan nonaktif'));
  await screen.findByText(question.question);
  expect(screen.getByText('Nonaktif')).toBeInTheDocument();
});

it('Gagal mengarsipkan tidak menyembunyikan data ataupun memberi pesan sukses', async () => {
  api.adminDeleteBattleQuestion.mockRejectedValueOnce(new Error('gagal'));
  render(<BattlePage />);
  await screen.findByText(question.question);
  fireEvent.click(screen.getByTitle('Arsipkan soal'));
  await screen.findByRole('alert');
  expect(screen.getByText(question.question)).toBeInTheDocument();
  expect(screen.queryByRole('status')).not.toBeInTheDocument();
});
