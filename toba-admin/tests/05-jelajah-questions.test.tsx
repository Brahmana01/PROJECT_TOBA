import React from 'react';
import {it,expect,vi,beforeEach} from 'vitest';
import {render,screen,fireEvent,waitFor} from '@testing-library/react';
import {MemoryRouter} from 'react-router-dom';
const client=vi.hoisted(()=>({get:vi.fn(),post:vi.fn(),interceptors:{request:{use:vi.fn()}}}));
vi.mock('axios',()=>({default:{create:()=>client}}));
import {adminGetLocQuestions} from '../src/services/api';
it('Kontrak API adminGetLocQuestions',async()=>{const response={data:[]};client.get.mockResolvedValue(response);expect(await adminGetLocQuestions(7)).toBe(response);expect(client.get).toHaveBeenCalledWith('/admin/locations/7/questions')});
