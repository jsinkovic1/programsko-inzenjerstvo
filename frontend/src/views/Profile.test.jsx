import { describe, expect, test } from 'vitest'
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { http, HttpResponse } from 'msw'
import { server } from '../test/server.js'
import Profile from './Profile.jsx'

describe('Profile', () => {
  test('FE-10: prijavljenom korisniku prikazuje e-poštu i ulogu', async () => {
    // Arrange: /api/auth/me vraća prijavljenog voditelja (poziva ga i Header i Profile)
    server.use(http.get('/api/auth/me', () => HttpResponse.json({ mail: 'ana@example.com', uloga: 'VODITELJ' })))

    // Act
    render(<MemoryRouter><Profile /></MemoryRouter>)

    // Assert: uloga se prikazuje samo na profilu; e-pošta i u zaglavlju i na profilu
    expect(await screen.findByText('VODITELJ')).toBeInTheDocument()
    expect(screen.getAllByText('ana@example.com')).toHaveLength(2)
  })
})
