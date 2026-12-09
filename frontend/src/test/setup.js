import '@testing-library/jest-dom/vitest'
import { afterAll, afterEach, beforeAll } from 'vitest'
import { cleanup } from '@testing-library/react'
import { server } from './server.js'

beforeAll(() => server.listen({ onUnhandledRequest: 'error' })) // nepredviđen poziv API-ja = pogreška
afterEach(() => { server.resetHandlers(); cleanup() })           // cleanup ručno, jer globals nije uključen
afterAll(() => server.close())