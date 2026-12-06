import React from 'react';
import {it,expect,vi,beforeEach} from 'vitest';
import {render,screen,fireEvent,waitFor} from '@testing-library/react';
import {MemoryRouter} from 'react-router-dom';
const client=vi.hoisted(()=>({get:vi.fn(),post:vi.fn(),interceptors:{request:{use:vi.fn()}}}));
vi.mock('axios',()=>({default:{create:()=>client}}));
import {adminCreateFact} from '../src/services/api';
it('Kontrak API adminCreateFact',async()=>{const response={data:[]};client.post.mockResolvedValue(response);expect(await adminCreateFact(7, "Fakta")).toBe(response);expect(client.post).toHaveBeenCalledWith('/admin/locations/7/facts',{fact:"Fakta"})});
