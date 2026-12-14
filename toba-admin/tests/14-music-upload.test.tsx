import React from 'react';
import {it,expect,vi,beforeEach} from 'vitest';
import {render,screen,fireEvent,waitFor} from '@testing-library/react';
import {MemoryRouter} from 'react-router-dom';
import '@testing-library/jest-dom/vitest';

vi.mock('../src/services/api',()=>({adminLogin:vi.fn().mockResolvedValue({data:[]}),getAdminStats:vi.fn().mockResolvedValue({data:{}}),getAllPlayers:vi.fn().mockResolvedValue({data:{players:[]}}),adminGetLocations:vi.fn().mockResolvedValue({data:[]}),adminCreateLocation:vi.fn().mockResolvedValue({data:[]}),adminUpdateLocation:vi.fn().mockResolvedValue({data:[]}),adminDeleteLocation:vi.fn().mockResolvedValue({data:[]}),adminUploadLocationImage:vi.fn().mockResolvedValue({data:[]}),adminGetFacts:vi.fn().mockResolvedValue({data:[]}),adminCreateFact:vi.fn().mockResolvedValue({data:[]}),adminDeleteFact:vi.fn().mockResolvedValue({data:[]}),adminGetLocQuestions:vi.fn().mockResolvedValue({data:[]}),adminCreateLocQuestion:vi.fn().mockResolvedValue({data:[]}),adminUpdateLocQuestion:vi.fn().mockResolvedValue({data:[]}),adminDeleteLocQuestion:vi.fn().mockResolvedValue({data:[]}),adminGetTriviaCategories:vi.fn().mockResolvedValue({data:[]}),adminCreateTriviaCategory:vi.fn().mockResolvedValue({data:[]}),adminUpdateTriviaCategory:vi.fn().mockResolvedValue({data:[]}),adminDeleteTriviaCategory:vi.fn().mockResolvedValue({data:[]}),adminGetTriviaQuestions:vi.fn().mockResolvedValue({data:[]}),adminCreateTriviaQuestion:vi.fn().mockResolvedValue({data:[]}),adminUpdateTriviaQuestion:vi.fn().mockResolvedValue({data:[]}),adminDeleteTriviaQuestion:vi.fn().mockResolvedValue({data:[]}),adminGetBattleQuestions:vi.fn().mockResolvedValue({data:[]}),adminCreateBattleQuestion:vi.fn().mockResolvedValue({data:[]}),adminUpdateBattleQuestion:vi.fn().mockResolvedValue({data:[]}),adminDeleteBattleQuestion:vi.fn().mockResolvedValue({data:[]}),adminGetAchievements:vi.fn().mockResolvedValue({data:[]}),adminCreateAchievement:vi.fn().mockResolvedValue({data:[]}),adminUpdateAchievement:vi.fn().mockResolvedValue({data:[]}),adminDeleteAchievement:vi.fn().mockResolvedValue({data:[]}),adminGetSettings:vi.fn().mockResolvedValue({data:[]}),adminUpdateSetting:vi.fn().mockResolvedValue({data:[]}),adminGetMusic:vi.fn().mockResolvedValue({data:[]}),
getActiveMusic:vi.fn().mockResolvedValue({data:{filename:'',url:''}}),
setActiveMusic:vi.fn().mockResolvedValue({data:{filename:'',url:''}}),
adminUploadMusic:vi.fn().mockResolvedValue({data:[]}),
adminDeleteMusic:vi.fn().mockResolvedValue({data:[]}),
adminGetGallery:vi.fn().mockResolvedValue({data:[]}),
adminCreateGallery:vi.fn().mockResolvedValue({data:[]}),
adminUpdateGallery:vi.fn().mockResolvedValue({data:[]}),
adminDeleteGallery:vi.fn().mockResolvedValue({data:[]}),
getLeaderboard:vi.fn().mockResolvedValue({data:[]}),default:{get:vi.fn().mockResolvedValue({data:[]}),post:vi.fn(),put:vi.fn(),delete:vi.fn()}}));
import * as api from '../src/services/api';
import Page from '../src/pages/MusicPage';
const mount=()=>render(<MemoryRouter><Page/></MemoryRouter>);
it('Menampilkan judul Kelola Musik & Audio',async()=>{mount();expect(await screen.findByRole('heading',{name:'Kelola Musik & Audio'})).toBeInTheDocument()});
it('Meminta data melalui adminGetMusic',async()=>{mount();await waitFor(()=>expect(api.adminGetMusic).toHaveBeenCalled())});
it('Membatasi pilihan ekstensi audio pada input',()=>{const {container}=mount();expect(container.querySelector('input[type=file]')).toHaveAttribute('accept','.mp3,.ogg,.wav')});
