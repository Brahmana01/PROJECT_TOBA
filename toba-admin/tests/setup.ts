import '@testing-library/jest-dom/vitest'
import { afterEach, vi } from 'vitest'
import { cleanup } from '@testing-library/react'
afterEach(()=>{cleanup();localStorage.clear();vi.clearAllMocks()})
vi.stubGlobal('IntersectionObserver',class {observe(){} disconnect(){} unobserve(){}})
vi.stubGlobal('ResizeObserver',class {observe(){} disconnect(){} unobserve(){}})
