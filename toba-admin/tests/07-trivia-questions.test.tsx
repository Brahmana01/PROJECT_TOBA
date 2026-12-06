import React from 'react';
import {it,expect,vi,beforeEach} from 'vitest';
import {render,screen,fireEvent,waitFor} from '@testing-library/react';
import {MemoryRouter} from 'react-router-dom';
const client=vi.hoisted(()=>({get:vi.fn(),post:vi.fn(),interceptors:{request:{use:vi.fn()}}}));
vi.mock('axios',()=>({default:{create:()=>client}}));
import {adminGetTriviaQuestions} from '../src/services/api';
it('Kontrak API adminGetTriviaQuestions',async()=>{const response={data:[]};client.get.mockResolvedValue(response);expect(await adminGetTriviaQuestions(7)).toBe(response);expect(client.get).toHaveBeenCalledWith('/admin/trivia/7/questions')});
